using EventHub.Data;
using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

// EXERCIȚIUL 1: toate rolurile (User, Organizer, Admin) își pot crea propriile agende;
// User și Organizer au acces doar la agendele proprii, Admin la toate agendele
[Authorize(Roles = "User,Organizer,Admin")]
public class AgendasController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;

    public AgendasController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager
        )
    {
        db = context;
        _userManager = userManager;
    }

    // Fiecare utilizator vede agendele pe care le-a creat
    // Utilizatorii cu rolul Admin văd toate agendele existente în platformă
    // HttpGet implicit
    public async Task<IActionResult> Index()
    {
        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.Alert = TempData["messageType"];
        }

        SetAccessRights();

        // Include încarcă și utilizatorul care a creat agenda (afișat pentru Admin)
        // și legăturile cu evenimentele (numărul de evenimente din agendă)
        IQueryable<Agenda> agendas = db.Agendas
                                       .Include(a => a.User)
                                       .Include(a => a.EventAgendas);

        if (!User.IsInRole("Admin"))
        {
            // User și Organizer: doar agendele proprii
            agendas = agendas.Where(a => a.UserId == _userManager.GetUserId(User));
        }

        ViewBag.Agendas = await agendas.OrderBy(a => a.Name).ToListAsync();

        return View();
    }

    // Afișarea tuturor evenimentelor pe care utilizatorul le-a salvat în agenda sa
    // HttpGet implicit
    public async Task<IActionResult> Show(int id)
    {
        // agenda, împreună cu evenimentele ei; pentru fiecare eveniment
        // se încarcă și categoria și organizatorul (ThenInclude)
        Agenda? agenda = await db.Agendas
                                 .Include(a => a.User)
                                 .Include(a => a.EventAgendas)
                                     .ThenInclude(ea => ea.Event)
                                         .ThenInclude(ev => ev!.Category)
                                 .Include(a => a.EventAgendas)
                                     .ThenInclude(ea => ea.Event)
                                         .ThenInclude(ev => ev!.User)
                                 .FirstOrDefaultAsync(a => a.Id == id);

        if (agenda is null)
        {
            return NotFound();
        }

        if (!HasAccess(agenda))
        {
            TempData["message"] = "Nu aveți dreptul să vizualizați o agendă care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        SetAccessRights();

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.Alert = TempData["messageType"];
        }

        return View(agenda);
    }

    // Randarea formularului în care se completează datele unei agende
    // HttpGet implicit
    public IActionResult New()
    {
        return View(new Agenda());
    }

    // Adăugarea agendei în baza de date
    [HttpPost]
    public async Task<IActionResult> New(Agenda agenda)
    {
        // agenda aparține utilizatorului autentificat (id-ul nu se preia din formular)
        agenda.UserId = _userManager.GetUserId(User);

        if (ModelState.IsValid)
        {
            db.Agendas.Add(agenda);
            await db.SaveChangesAsync();

            TempData["message"] = "Agenda a fost adăugată";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");
        }

        return View(agenda);
    }

    // Editarea (redenumirea) unei agende
    // HttpGet implicit
    public async Task<IActionResult> Edit(int id)
    {
        Agenda? agenda = await db.Agendas.FindAsync(id);

        if (agenda is null)
        {
            return NotFound();
        }

        if (!HasAccess(agenda))
        {
            TempData["message"] = "Nu aveți dreptul să modificați o agendă care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        return View(agenda);
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Agenda requestAgenda)
    {
        Agenda? agenda = await db.Agendas.FindAsync(id);

        if (agenda is null)
        {
            return NotFound();
        }

        if (!HasAccess(agenda))
        {
            TempData["message"] = "Nu aveți dreptul să modificați o agendă care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        if (ModelState.IsValid)
        {
            agenda.Name = requestAgenda.Name;
            await db.SaveChangesAsync();

            TempData["message"] = "Agenda a fost modificată";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");
        }

        requestAgenda.Id = id;
        return View(requestAgenda);
    }

    // Ștergerea unei agende; legăturile cu evenimentele (EventAgendas) se șterg
    // în cascadă, iar evenimentele rămân în platformă
    [HttpPost]
    public async Task<IActionResult> Delete(int id)
    {
        Agenda? agenda = await db.Agendas.FindAsync(id);

        if (agenda is null)
        {
            return NotFound();
        }

        if (!HasAccess(agenda))
        {
            TempData["message"] = "Nu aveți dreptul să ștergeți o agendă care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        db.Agendas.Remove(agenda);
        await db.SaveChangesAsync();

        TempData["message"] = "Agenda a fost ștearsă";
        TempData["messageType"] = "alert-success";
        return RedirectToAction("Index");
    }

    // Scoaterea unui eveniment dintr-o agendă (evenimentul rămâne în platformă)
    [HttpPost]
    public async Task<IActionResult> RemoveEvent(int agendaId, int eventId)
    {
        Agenda? agenda = await db.Agendas.FindAsync(agendaId);

        if (agenda is null)
        {
            return NotFound();
        }

        if (!HasAccess(agenda))
        {
            TempData["message"] = "Nu aveți dreptul să modificați o agendă care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        // cheia primară compusă: FindAsync primește valorile în ordinea din HasKey (EventId, AgendaId)
        EventAgenda? eventAgenda = await db.EventAgendas.FindAsync(eventId, agendaId);

        if (eventAgenda is null)
        {
            return NotFound();
        }

        db.EventAgendas.Remove(eventAgenda);
        await db.SaveChangesAsync();

        TempData["message"] = "Evenimentul a fost scos din agendă";
        TempData["messageType"] = "alert-success";
        return RedirectToAction("Show", new { id = agendaId });
    }

    // Agenda poate fi accesată de utilizatorul care a creat-o sau de un Admin
    private bool HasAccess(Agenda agenda)
    {
        return agenda.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin");
    }

    // Condițiile de afișare a informațiilor despre autor (doar pentru Admin)
    private void SetAccessRights()
    {
        ViewBag.EsteAdmin = User.IsInRole("Admin");
    }
}
