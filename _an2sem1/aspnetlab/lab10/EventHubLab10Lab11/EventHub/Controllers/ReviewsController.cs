using EventHub.Data;
using EventHub.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace EventHub.Controllers;

// recenziile se editează și se șterg doar de autorul lor sau de Admin
// (adăugarea se face în EventsController, acțiunea Show cu POST)
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;

    public ReviewsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
    {
        db = context;
        _userManager = userManager;
    }

    // Ștergerea unei recenzii
    [HttpPost]
    [Authorize(Roles = "User,Organizer,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        Review? rev = await db.Reviews.FindAsync(id);

        if (rev is null)
        {
            return NotFound();
        }

        if (rev.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
        {
            db.Reviews.Remove(rev);
            await db.SaveChangesAsync();
            return Redirect("/Events/Show/" + rev.EventId);
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să ștergeți recenzia";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Events/Show/" + rev.EventId);
        }
    }

    // Se editează o recenzie existentă; recenzia se trimite ca Model
    [Authorize(Roles = "User,Organizer,Admin")]
    public async Task<IActionResult> Edit(int id)
    {
        Review? rev = await db.Reviews.FindAsync(id);

        if (rev is null)
        {
            return NotFound();
        }

        if (rev.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
        {
            return View(rev);
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să editați recenzia";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Events/Show/" + rev.EventId);
        }
    }

    // aceeași verificare ca la HttpGet: cererea POST poate fi trimisă și fără formular
    [HttpPost]
    [Authorize(Roles = "User,Organizer,Admin")]
    public async Task<IActionResult> Edit(int id, Review requestReview)
    {
        Review? rev = await db.Reviews.FindAsync(id);

        if (rev is null)
        {
            return NotFound();
        }

        if (rev.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
        {
            TempData["message"] = "Nu aveți dreptul să editați recenzia";
            TempData["messageType"] = "alert-danger";
            return Redirect("/Events/Show/" + rev.EventId);
        }

        if (ModelState.IsValid)
        {
            rev.Content = requestReview.Content;
            await db.SaveChangesAsync();
            return Redirect("/Events/Show/" + rev.EventId);
        }
        else
        {
            // id-ul recenziei și id-ul evenimentului sunt necesare în formular și în butonul Înapoi
            requestReview.Id = id;
            requestReview.EventId = rev.EventId;
            return View(requestReview);
        }
    }
}
