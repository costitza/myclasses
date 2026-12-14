using System.Diagnostics;
using EventHub.Data;
using EventHub.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace EventHub.Controllers;

public class HomeController : Controller
{
    private readonly ApplicationDbContext db;

    public HomeController(ApplicationDbContext context)
    {
        db = context;
    }

    // EXERCIȚIUL 10: pagina principală – utilizatorii autentificați sunt redirecționați către lista
    // de evenimente; vizitatorii neautentificați văd cele mai apropiate 3 evenimente
    public async Task<IActionResult> Index()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            return RedirectToAction("Index", "Events");
        }

        // evenimentele care urmează (de astăzi încolo), în ordinea datei
        var events = db.Events
                       .Where(ev => ev.Date >= DateTime.Today)
                       .OrderBy(ev => ev.Date)
                       .ThenBy(ev => ev.Id);

        // primul eveniment; FirstOrDefaultAsync întoarce null dacă nu există
        // evenimente (First() ar arunca o excepție pe o bază de date goală)
        ViewBag.FirstEvent = await events.FirstOrDefaultAsync();

        // următoarele două evenimente (primul nu se mai afișează încă o dată)
        ViewBag.Events = await events.Skip(1).Take(2).ToListAsync();

        return View();
    }

    public IActionResult Privacy()
    {
        return View();
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
