using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using EventHub.Data;
using EventHub.Models;

namespace EventHub.Controllers;

[Authorize(Roles = "User, Organizer, Admin")]
public class ReviewsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    public ReviewsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager)
    {
        db = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    [HttpGet]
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
            TempData["message"] = "Nu aveți dreptul să editați o recenzie care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Show", "Events", new { id = rev.EventId });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Edit(int id, Review requestReview)
    {
        Review? rev = await db.Reviews.FindAsync(id);
        if (rev is null)
        {
            return NotFound();
        }

        if (rev.UserId == _userManager.GetUserId(User) || User.IsInRole("Admin"))
        {
            if (ModelState.IsValid)
            {
                rev.Content = requestReview.Content;
                await db.SaveChangesAsync();
                return Redirect("/Events/Show/" + rev.EventId);
            }
            else
            {
                return View(requestReview);
            }
        }
        else
        {
            TempData["message"] = "Nu aveți dreptul să editați o recenzie care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Show", "Events", new { id = rev.EventId });
        }
    }

    [HttpPost]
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
            TempData["message"] = "Nu aveți dreptul să ștergeți o recenzie care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Show", "Events", new { id = rev.EventId });
        }
    }
}