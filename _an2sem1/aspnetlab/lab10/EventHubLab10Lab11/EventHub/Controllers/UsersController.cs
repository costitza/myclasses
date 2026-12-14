using EventHub.Data;
using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

// EXERCIȚIUL 2: administrarea utilizatorilor – doar pentru rolul Admin
// (activarea sau revocarea drepturilor, editarea și ștergerea utilizatorilor)
[Authorize(Roles = "Admin")]
public class UsersController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public UsersController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager
        )
    {
        db = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    public async Task<IActionResult> Index()
    {
        ViewBag.UsersList = await db.Users
                                    .OrderBy(u => u.UserName)
                                    .ToListAsync();

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.Alert = TempData["messageType"];
        }

        return View();
    }

    public async Task<IActionResult> Show(string id)
    {
        ApplicationUser? user = await db.Users.FindAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        ViewBag.Roles = await _userManager.GetRolesAsync(user);

        ViewBag.UserCurent = _userManager.GetUserId(User);

        return View(user);
    }

    public async Task<IActionResult> Edit(string id)
    {
        ApplicationUser? user = await db.Users.FindAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        user.AllRoles = await GetAllRolesAsync();

        // lista cu numele rolurilor utilizatorului
        var roleNames = await _userManager.GetRolesAsync(user);

        // se caută id-ul rolului curent, ca să fie selectat în dropdown
        // id-ul rolului curent este null dacă utilizatorul nu are niciun rol
        // (FirstOrDefaultAsync nu aruncă excepție când lista este goală)
        ViewBag.UserRole = await _roleManager.Roles
                                             .Where(r => r.Name != null && roleNames.Contains(r.Name))
                                             .Select(r => r.Id)
                                             .FirstOrDefaultAsync();

        return View(user);
    }

    // newData reprezintă datele trimise din formular
    // newRole reprezintă id-ul rolului ales în dropdown
    [HttpPost]
    public async Task<IActionResult> Edit(string id, ApplicationUser newData, [FromForm] string? newRole)
    {
        ApplicationUser? user = await db.Users.FindAsync(id);

        if (user is null)
        {
            return NotFound();
        }

        // rolul ales trebuie să existe
        // altfel utilizatorul nu este scos din rolurile actuale

        IdentityRole? role = string.IsNullOrEmpty(newRole) ? null : await _roleManager.FindByIdAsync(newRole);

        if (role?.Name is null)
        {
            ModelState.AddModelError("newRole", "Selectați un rol");
        }

        // dacă există erori de validare

        if (!ModelState.IsValid)
        {
            // id-ul se păstrează pentru formular
            newData.Id = id;
            // se reîncarcă lista de roluri pentru dropdown
            newData.AllRoles = await GetAllRolesAsync();
            // rămâne selectat rolul ales de utilizator
            ViewBag.UserRole = newRole;
            // se afișează din nou formularul, cu mesajele de eroare
            return View(newData);
        }

        user.UserName = newData.UserName;
        user.Email = newData.Email;
        user.FirstName = newData.FirstName;
        user.LastName = newData.LastName;
        user.PhoneNumber = newData.PhoneNumber;

        // se salvează utilizatorul prin UserManager: UpdateAsync actualizează și
        // NormalizedUserName, NormalizedEmail (folosite la autentificare) și verifică
        // dacă numele de utilizator este valid și nefolosit de alt cont

        IdentityResult result = await _userManager.UpdateAsync(user);

        if (!result.Succeeded)
        {
            // de exemplu: numele de utilizator este deja folosit sau este gol
            // fiecare eroare primită de la Identity se afișează în formular

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            // se reafișează formularul, ca mai sus
            newData.Id = id;
            newData.AllRoles = await GetAllRolesAsync();
            ViewBag.UserRole = newRole;
            return View(newData);
        }

        // utilizatorul este scos din rolurile anterioare și adăugat în rolul nou
        var currentRoles = await _userManager.GetRolesAsync(user);
        await _userManager.RemoveFromRolesAsync(user, currentRoles);
        await _userManager.AddToRoleAsync(user, role!.Name!);

        TempData["message"] = "Utilizatorul a fost modificat";
        TempData["messageType"] = "alert-success";
        return RedirectToAction("Index");
    }

    [HttpPost]
    public async Task<IActionResult> Delete(string id)
    {
        var user = await db.Users
                           .Include(u => u.Events)
                           .Include(u => u.Reviews)
                           .Include(u => u.Agendas)
                           .FirstOrDefaultAsync(u => u.Id == id);

        if (user is null)
        {
            return NotFound();
        }

        // un administrator nu își poate șterge propriul cont din această pagină
        if (user.Id == _userManager.GetUserId(User))
        {
            TempData["message"] = "Nu vă puteți șterge propriul cont";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        // se șterg recenziile, agendele și evenimentele utilizatorului
        db.Reviews.RemoveRange(user.Reviews);
        db.Agendas.RemoveRange(user.Agendas);
        db.Events.RemoveRange(user.Events);

        db.Users.Remove(user);

        await db.SaveChangesAsync();

        TempData["message"] = "Utilizatorul a fost șters";
        TempData["messageType"] = "alert-success";
        return RedirectToAction("Index");
    }

    [NonAction]
    public async Task<IEnumerable<SelectListItem>> GetAllRolesAsync()
    {
        return await _roleManager.Roles
                                 .OrderBy(r => r.Name)
                                 .Select(r => new SelectListItem
                                 {
                                     Value = r.Id,
                                     Text = r.Name
                                 })
                                 .ToListAsync();
    }
}
