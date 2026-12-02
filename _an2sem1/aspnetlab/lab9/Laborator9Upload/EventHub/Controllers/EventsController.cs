using EventHub.Data;
using EventHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; 
using Microsoft.EntityFrameworkCore; 
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Authorization;

namespace EventHub.Controllers;

[Authorize]
public class EventsController : Controller
{
    private readonly ApplicationDbContext db;

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    private readonly IWebHostEnvironment _env;

    public EventsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager,
        IWebHostEnvironment env
        )
    {
        db = context;
        _userManager = userManager;
        _roleManager = roleManager;
        _env = env;
    }

    private void SetAccessRights()
    {
        ViewBag.AfisareButoane = false;

        if (User.IsInRole("Organizer") || User.IsInRole("Admin"))
        {
            ViewBag.AfisareButoane = true;
        }

        ViewBag.UserCurent = _userManager.GetUserId(User);
        ViewBag.EsteAdmin = User.IsInRole("Admin");
    }

    [Authorize(Roles = "User, Organizer, Admin")]
    public async Task<IActionResult> Index()
    {
        var events = await db.Events
                             .Include(e => e.Category)
                             .Include(e => e.User)
                             .OrderBy(e => e.Date)
                             .ToListAsync();

        ViewBag.Events = events;

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.Alert = TempData["messageType"];
        }

        return View();
    }

    [Authorize(Roles = "User, Organizer, Admin")]
    public async Task<IActionResult> Show(int id)
    {
        Event? ev = await db.Events
            .Include(e => e.Category)
            .Include(e => e.User)
            .Include(e => e.Reviews!).ThenInclude(r => r.User)
            .Where(e => e.Id == id)
            .FirstOrDefaultAsync();

        if (ev is null)
        {
            return NotFound();
        }

        SetAccessRights();

        return View(ev);
    }

    [HttpPost]
    [Authorize(Roles = "User, Organizer, Admin")]
    public async Task<IActionResult> Show([FromForm] Review rev)
    {
        rev.Date = DateTime.Now;
        // id-ul utilizatorului care postează recenzia se preia din contul autentificat
        rev.UserId = _userManager.GetUserId(User);

        if (ModelState.IsValid)
        {
            db.Reviews.Add(rev);
            await db.SaveChangesAsync();
            return Redirect("/Events/Show/" + rev.EventId);
        }
        else
        {
            Event? ev = await db.Events
                .Include(e => e.Category)
                .Include(e => e.User)
                .Include(e => e.Reviews!)
                    .ThenInclude(r => r.User)
                .Where(e => e.Id == rev.EventId)
                .FirstOrDefaultAsync();

            if (ev is null)
            {
                return NotFound();
            }

            SetAccessRights();
            return View(ev);
        }
    }

    [Authorize(Roles = "Organizer, Admin")]
    public async Task<IActionResult> New()
    {
        Event ev = new Event();

        ev.Categ = await GetAllCategories();

        return View(ev);
    }

    // POST: Procesează datele trimise de utilizator
    // (VEZI Curs 9 – Stocarea fișierelor în baza de date)
    [HttpPost]
    [Authorize(Roles = "Organizer, Admin")]
    public async Task<IActionResult> New(Event ev, IFormFile? Image)
    {

        ev.UserId = _userManager.GetUserId(User);
        if (Image != null && Image.Length > 0)
        {
            // Verificăm extensia
            var allowedExtensions = new[] { ".jpg", ".jpeg", ".png", ".gif",
                                            ".mp4", ".mov" };

            var fileExtension = Path.GetExtension(Image.FileName).ToLowerInvariant();

            if (!allowedExtensions.Contains(fileExtension))
            {
                ModelState.AddModelError("Image",
                    "Fișierul trebuie să fie o imagine (jpg, jpeg, png, gif) sau un video (mp4, mov).");
                ev.Categ = await GetAllCategories();
                return View(ev);
            }

            // Verificăm dimensiunea fișierului (maximum 10 MB)
            if (Image.Length > 10 * 1024 * 1024)
            {
                ModelState.AddModelError("Image", "Fișierul nu poate depăși 10 MB.");
                ev.Categ = await GetAllCategories();
                return View(ev);
            }

            // Numele fișierului salvat este generat de
            // aplicație (Guid + extensia verificată).
            // Numele trimis de browser (Image.FileName)
            // nu se folosește în cale: ar putea suprascrie
            // un fișier existent sau ar putea conține „../”.
            var fileName = Guid.NewGuid().ToString()
                + fileExtension;

            // Cale stocare
            var storagePath = Path.Combine(_env.WebRootPath, "images", fileName);
            var databaseFileName = "/images/" + fileName;

            // Salvare fișier
            using (var fileStream = new FileStream(storagePath, FileMode.Create))
            {
                await Image.CopyToAsync(fileStream);
            }

            ModelState.Remove(nameof(ev.Image));

            ev.Image = databaseFileName;
        }

        if (TryValidateModel(ev))
        {
            // Adăugare eveniment
            db.Events.Add(ev);
            await db.SaveChangesAsync();
            TempData["message"] = "Evenimentul a fost adăugat";

            // Redirecționare după succes
            return RedirectToAction("Index", "Events");
        }

        ev.Categ = await GetAllCategories();
        return View(ev);
    }

    [HttpGet]
    [Authorize(Roles = "Organizer, Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        Event? ev = await db.Events
            .Include(e => e.Category)
            .FirstOrDefaultAsync(e => e.Id == id);

        if (ev is null)
        {
            return NotFound();
        }

        if (ev.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
        {
            ev.Categ = await GetAllCategories();
            return View(ev);
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să faceți modificări asupra unui eveniment care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }
    }

    [HttpPost]
    [Authorize(Roles = "Organizer, Admin")]
    public async Task<IActionResult> Edit(int id, Event requestEvent)
    {
        Event? ev = await db.Events.FindAsync(id);

        if (ev is null)
        {
            return NotFound();
        }

        if (ev.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
        {
            if (ModelState.IsValid)
            {
                ev.Title = requestEvent.Title;
                ev.Description = requestEvent.Description;
                ev.Date = requestEvent.Date;
                ev.Location = requestEvent.Location;
                ev.CategoryId = requestEvent.CategoryId;

                await db.SaveChangesAsync();
                TempData["message"] = "Evenimentul a fost modificat";
                TempData["messageType"] = "alert-success";
                return RedirectToAction("Index");
            }
            else
            {
                requestEvent.Categ = await GetAllCategories();
                return View(requestEvent);
            }
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să faceți modificări asupra unui eveniment care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }
    }

    [HttpPost]
    [Authorize(Roles = "Organizer, Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        Event? ev = await db.Events.FindAsync(id);

        if (ev is null)
        {
            return NotFound();
        }

        if (ev.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
        {
            db.Events.Remove(ev);
            await db.SaveChangesAsync();
            TempData["message"] = "Evenimentul a fost șters";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să ștergeți un eveniment care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }
    }

    [NonAction]
    public async Task<IEnumerable<SelectListItem>> GetAllCategories()
    {
        var selectList = new List<SelectListItem>();

        var categories = await (from cat in db.Categories
                                orderby cat.CategoryName
                                select cat).ToListAsync();

        foreach (var category in categories)
        {
            selectList.Add(new SelectListItem
            {
                Value = category.Id.ToString(),
                Text = category.CategoryName
            });
        }

        return selectList;
    }
}
