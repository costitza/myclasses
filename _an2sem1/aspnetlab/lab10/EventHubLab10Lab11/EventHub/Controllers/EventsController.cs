using EventHub.Data;
using EventHub.Models;
using Ganss.Xss; // HtmlSanitizer (EXERCIȚIUL 4)
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // SelectListItem (lista pentru dropdown)
using Microsoft.EntityFrameworkCore; // Include(), ToListAsync(), FirstOrDefaultAsync() etc.

namespace EventHub.Controllers;

// [Authorize] la nivel de Controller – doar utilizatorii autentificați au acces
// la acțiunile acestui Controller; un vizitator neautentificat este redirecționat către Login
[Authorize]
public class EventsController : Controller
{
    private readonly ApplicationDbContext db;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly RoleManager<IdentityRole> _roleManager;

    // managerul de utilizatori și managerul de roluri
    // se primesc prin constructor (Dependency Injection), ca și contextul bazei de date
    public EventsController(
        ApplicationDbContext context,
        UserManager<ApplicationUser> userManager,
        RoleManager<IdentityRole> roleManager
        )
    {
        db = context;
        _userManager = userManager;
        _roleManager = roleManager;
    }

    // Se afișează lista tuturor evenimentelor, împreună cu categoria
    // din care fac parte și cu organizatorul, în ordinea în care au loc
    // toate rolurile au acces la listă
    // HttpGet implicit
    [Authorize(Roles = "User,Organizer,Admin")]
    public async Task<IActionResult> Index()
    {
        // Include încarcă organizatorul și categoria în aceeași interogare
        // fără Include, accesarea lor în View pentru fiecare
        // eveniment ar produce problema N+1 (VEZI Curs 6 – Lazy Loading)
        IQueryable<Event> events = db.Events
                                     .Include(e => e.Category)
                                     .Include(e => e.User) // organizatorul
                                     .OrderBy(e => e.Date)
                                     .ThenBy(e => e.Id);

        // mesajul scris de New, Edit sau Delete în TempData;
        // messageType – clasa alertei: alert-success sau alert-danger
        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.Alert = TempData["messageType"];
        }

        // EXERCIȚIUL 5: MOTOR DE CĂUTARE (VEZI Curs 10 – Funcționalitatea de căutare)

        // textul căutat este valoarea parametrului search din URL:
        // /Events/Index?search=valoare
        // dacă parametrul lipsește, se obține un șir gol;
        // se elimină spațiile libere
        var search = HttpContext.Request.Query["search"].ToString().Trim();

        if (search != "")
        {
            // Căutare în eveniment (Title și Description)
            List<int> eventIds = await db.Events
                                         .Where(ev => ev.Title.Contains(search)
                                                   || ev.Description.Contains(search))
                                         .Select(ev => ev.Id)
                                         .ToListAsync();

            // Căutare în recenzii (Content)
            List<int> eventIdsOfReviewsWithSearchString = await db.Reviews
                                         .Where(r => r.Content.Contains(search))
                                         .Select(r => r.EventId)
                                         .ToListAsync();

            // Se formează o singură listă formată din toate id-urile
            // selectate anterior
            List<int> mergedIds = eventIds.Union(eventIdsOfReviewsWithSearchString)
                                          .ToList();

            // Lista evenimentelor care conțin cuvântul căutat
            // fie în eveniment -> Title și Description
            // fie în recenzii -> Content
            events = db.Events.Where(ev => mergedIds.Contains(ev.Id))
                              .Include(e => e.Category)
                              .Include(e => e.User)
                              .OrderBy(e => e.Date)
                              .ThenBy(e => e.Id);
        }

        ViewBag.SearchString = search;

        // EXERCIȚIUL 3: AFIȘARE PAGINATĂ (VEZI Curs 10 – Afișarea paginată)

        // Alegem să afișăm 3 evenimente pe pagină
        int _perPage = 3;

        // Fiind un număr variabil de evenimente, verificăm de fiecare dată
        // utilizând metoda CountAsync()
        int totalItems = await events.CountAsync();

        // Preluăm numărul ultimei pagini
        int lastPage = (int)Math.Ceiling((double)totalItems / _perPage);

        // Se preia pagina curentă din View-ul asociat
        // Numărul paginii este valoarea parametrului page din ruta
        // /Events/Index?page=valoare
        // Dacă parametrul lipsește sau nu este un număr valid,
        // se afișează prima pagină
        if (!int.TryParse(HttpContext.Request.Query["page"], out int currentPage)
            || currentPage < 1)
        {
            currentPage = 1;
        }

        // o pagină mai mare decât ultima afișează ultima pagină
        if (lastPage > 0 && currentPage > lastPage)
        {
            currentPage = lastPage;
        }

        // Pentru prima pagină offsetul o să fie zero
        // Pentru pagina 2 o să fie 3
        // Așadar offsetul este egal cu numărul de evenimente care au fost
        // deja afișate pe paginile anterioare
        var offset = (currentPage - 1) * _perPage;

        // Se preiau evenimentele corespunzătoare pentru fiecare pagină
        // la care ne aflăm, în funcție de offset; ordonarea (Date, apoi Id)
        // este unică, deci fiecare eveniment apare pe o singură pagină
        var paginatedEvents = await events.Skip(offset)
                                          .Take(_perPage)
                                          .ToListAsync();

        ViewBag.lastPage = lastPage;
        ViewBag.CurrentPage = currentPage;

        // Trimitem evenimentele cu ajutorul unui ViewBag către View
        ViewBag.Events = paginatedEvents;

        // URL-ul linkurilor de paginare păstrează și textul căutat
        // Uri.EscapeDataString codifică textul pentru URL
        // (de exemplu, spațiu -> %20, & -> %26)
        if (search != "")
        {
            ViewBag.PaginationBaseUrl = "/Events/Index/?search="
                                        + Uri.EscapeDataString(search) + "&page";
        }
        else
        {
            ViewBag.PaginationBaseUrl = "/Events/Index/?page";
        }

        return View();
    }

    // Se afișează un singur eveniment în funcție de id-ul său,
    // împreună cu categoria, organizatorul și recenziile lui (cu autorii recenziilor)
    // toate rolurile au acces la pagina evenimentului
    // HttpGet implicit
    [Authorize(Roles = "User,Organizer,Admin")]
    public async Task<IActionResult> Show(int id)
    {
        Event? ev = await db.Events
                            .Include(e => e.Category)
                            .Include(e => e.User) // organizatorul
                            .Include(e => e.Reviews)
                                .ThenInclude(r => r.User) // autorii recenziilor
                            .Where(e => e.Id == id)
                            .FirstOrDefaultAsync();

        if (ev is null)
        {
            return NotFound();
        }

        SetAccessRights();

        // EXERCIȚIUL 1: agendele utilizatorului curent, pentru dropdown-ul în care se alege agenda
        ViewBag.UserAgendas = await db.Agendas
                                      .Where(a => a.UserId == _userManager.GetUserId(User))
                                      .OrderBy(a => a.Name)
                                      .ToListAsync();

        if (TempData.ContainsKey("message"))
        {
            ViewBag.Message = TempData["message"];
            ViewBag.Alert = TempData["messageType"];
        }

        return View(ev);
    }

    // Adăugarea unei recenzii asociate unui eveniment (formularul din View-ul Show)
    // [FromForm] – recenzia se completează doar din datele formularului
    // orice utilizator autentificat poate adăuga o recenzie
    // autorul este utilizatorul autentificat (UserId nu se preia din formular)
    [HttpPost]
    [Authorize(Roles = "User,Organizer,Admin")]
    public async Task<IActionResult> Show([FromForm] Review rev)
    {
        rev.Date = DateTime.Now;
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
                                .Include(e => e.Reviews)
                                    .ThenInclude(r => r.User)
                                .Where(e => e.Id == rev.EventId)
                                .FirstOrDefaultAsync();

            if (ev is null)
            {
                return NotFound();
            }

            SetAccessRights();

            // agendele utilizatorului curent, pentru dropdown-ul în care se alege agenda
            ViewBag.UserAgendas = await db.Agendas
                                          .Where(a => a.UserId == _userManager.GetUserId(User))
                                          .OrderBy(a => a.Name)
                                          .ToListAsync();

            return View(ev);
        }
    }

    // EXERCIȚIUL 1: adăugarea unui eveniment într-o agendă a utilizatorului curent
    // [FromForm] – EventId și AgendaId se preiau din formularul din View-ul Show
    [HttpPost]
    [Authorize(Roles = "User,Organizer,Admin")]
    public async Task<IActionResult> AddToAgenda([FromForm] EventAgenda eventAgenda)
    {
        // evenimentul trebuie să existe
        if (!await db.Events.AnyAsync(e => e.Id == eventAgenda.EventId))
        {
            return NotFound();
        }

        // agenda trebuie să existe și să aparțină utilizatorului curent
        // (id-ul agendei vine din formular, deci poate fi modificat de oricine)
        bool isOwnAgenda = await db.Agendas
                                   .AnyAsync(a => a.Id == eventAgenda.AgendaId
                                               && a.UserId == _userManager.GetUserId(User));

        if (ModelState.IsValid && isOwnAgenda)
        {
            // se verifică dacă evenimentul se află deja în agendă
            if (await db.EventAgendas.AnyAsync(ea => ea.EventId == eventAgenda.EventId
                                                  && ea.AgendaId == eventAgenda.AgendaId))
            {
                TempData["message"] = "Acest eveniment este deja adăugat în agendă";
                TempData["messageType"] = "alert-danger";
            }
            else
            {
                // data și ora la care evenimentul a fost adăugat în agendă
                eventAgenda.AddedDate = DateTime.Now;

                // se adaugă asocierea dintre eveniment și agendă
                db.EventAgendas.Add(eventAgenda);
                await db.SaveChangesAsync();

                TempData["message"] = "Evenimentul a fost adăugat în agenda selectată";
                TempData["messageType"] = "alert-success";
            }
        }
        else
        {
            TempData["message"] = "Nu s-a putut adăuga evenimentul în agendă";
            TempData["messageType"] = "alert-danger";
        }

        // se revine la pagina evenimentului
        return RedirectToAction("Show", new { id = eventAgenda.EventId });
    }

    // Se afișează formularul în care se completează datele unui eveniment
    // doar utilizatorii cu rolul Organizer sau Admin pot adăuga evenimente
    // HttpGet implicit
    [Authorize(Roles = "Organizer,Admin")]
    public async Task<IActionResult> New()
    {
        Event ev = new Event();

        ev.Categ = await GetAllCategories();

        return View(ev);
    }

    // Se adaugă evenimentul în baza de date
    [HttpPost]
    [Authorize(Roles = "Organizer,Admin")]
    public async Task<IActionResult> New(Event ev)
    {
        // organizatorul este utilizatorul autentificat;
        // id-ul se preia din contul curent, niciodată din formular
        ev.UserId = _userManager.GetUserId(User);

        // EXERCIȚIUL 4: descrierea vine din editorul Summernote, deci conține cod HTML.
        // Înainte de salvare, se păstrează doar elementele HTML sigure:
        // <script>, atributele de tip onclick/onerror, linkurile javascript:
        // etc. se elimină (VEZI Curs 10 – Prevenire XSS)

        var sanitizer = new HtmlSanitizer();
        ev.Description = sanitizer.Sanitize(ev.Description);

        // dacă descrierea conținea doar cod periculos, după sanitizare rămâne goală
        if (string.IsNullOrWhiteSpace(ev.Description))
        {
            ModelState.AddModelError(nameof(Event.Description),
                                     "Descrierea evenimentului este obligatorie");
        }

        if (ModelState.IsValid)
        {
            db.Events.Add(ev);
            await db.SaveChangesAsync();
            TempData["message"] = "Evenimentul a fost adăugat";
            TempData["messageType"] = "alert-success";
            return RedirectToAction("Index");
        }
        else
        {
            ev.Categ = await GetAllCategories();
            return View(ev);
        }
    }

    // Se afișează formularul de editare, completat cu datele evenimentului
    // organizatorii pot edita doar evenimentele proprii, Admin – orice eveniment
    // HttpGet implicit
    [Authorize(Roles = "Organizer,Admin")]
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

    // Se salvează evenimentul modificat
    // aceeași verificare ca la HttpGet: cererea POST poate fi trimisă și fără formular
    [HttpPost]
    [Authorize(Roles = "Organizer,Admin")]
    public async Task<IActionResult> Edit(int id, Event requestEvent)
    {
        Event? ev = await db.Events.FindAsync(id);

        if (ev is null)
        {
            return NotFound();
        }

        if (ev.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
        {
            TempData["message"] = "Nu aveți dreptul să faceți modificări asupra unui eveniment care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        // EXERCIȚIUL 4: descrierea primită din editor se sanitizează înainte de salvare

        var sanitizer = new HtmlSanitizer();

        requestEvent.Description = sanitizer.Sanitize(requestEvent.Description);

        if (string.IsNullOrWhiteSpace(requestEvent.Description))
        {
            ModelState.AddModelError(nameof(Event.Description),
                                     "Descrierea evenimentului este obligatorie");
        }

        if (ModelState.IsValid)
        {
            // se copiază doar câmpurile care au voie să fie modificate din formular
            // (organizatorul, UserId, rămâne neschimbat)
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

    // Se șterge un eveniment din baza de date (recenziile lui se șterg în cascadă)
    // organizatorii pot șterge doar evenimentele proprii, Admin – orice eveniment
    [HttpPost]
    [Authorize(Roles = "Organizer,Admin")]
    public async Task<IActionResult> Delete(int id)
    {
        Event? ev = await db.Events.FindAsync(id);

        if (ev is null)
        {
            return NotFound();
        }

        if (ev.UserId != _userManager.GetUserId(User) && !User.IsInRole("Admin"))
        {
            TempData["message"] = "Nu aveți dreptul să ștergeți un eveniment care nu vă aparține";
            TempData["messageType"] = "alert-danger";
            return RedirectToAction("Index");
        }

        db.Events.Remove(ev);
        await db.SaveChangesAsync();
        TempData["message"] = "Evenimentul a fost șters";
        TempData["messageType"] = "alert-success";
        return RedirectToAction("Index");
    }

    // condițiile de afișare a butoanelor de editare și ștergere din View-ul Show
    // (organizatorul vede butoanele doar la evenimentele proprii, Admin – la toate;
    // la recenzii: autorul recenziei și Admin)
    private void SetAccessRights()
    {
        ViewBag.AfisareButoane = false;

        if (User.IsInRole("Organizer"))
        {
            ViewBag.AfisareButoane = true;
        }

        ViewBag.UserCurent = _userManager.GetUserId(User);

        ViewBag.EsteAdmin = User.IsInRole("Admin");
    }


    // Metodă ajutătoare: lista categoriilor pentru dropdown-ul din formularele New și Edit
    // [NonAction] – metoda nu este o acțiune, deci nu poate fi apelată din browser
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
