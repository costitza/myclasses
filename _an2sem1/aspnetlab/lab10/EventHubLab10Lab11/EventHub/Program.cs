using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EventHub.Data;
using EventHub.Models;
using Microsoft.AspNetCore.Mvc; // AutoValidateAntiforgeryTokenAttribute

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

// (VEZI Curs 9 – Roluri. Asocierea dintre roluri și utilizatori)
// AddDefaultIdentity<ApplicationUser> – clasa proprie pentru utilizatori (Models/ApplicationUser.cs);
// AddRoles<IdentityRole>() înregistrează serviciile pentru roluri (RoleManager);
// fără acest apel, User.IsInRole și [Authorize(Roles = ...)] nu găsesc rolurile utilizatorului
builder.Services.AddDefaultIdentity<ApplicationUser>(options => options.SignIn.RequireConfirmedAccount = true)
    .AddRoles<IdentityRole>()
    .AddEntityFrameworkStores<ApplicationDbContext>();

// Protecția împotriva atacurilor CSRF (VEZI Curs 8 – Formularul de adăugare - <form>):
// filtrul global verifică tokenul antiforgery la toate cererile POST, PUT, PATCH și DELETE
// trimise către Controller-e (cererile GET nu sunt verificate).
// Formularele scrise cu Tag Helpers (<form asp-controller="..." asp-action="..." method="post">)
// primesc automat câmpul ascuns __RequestVerificationToken; o cerere fără token valid
// primește răspunsul 400 Bad Request.
builder.Services.AddControllersWithViews(options =>
    options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()));

var app = builder.Build();

// se creează rolurile și utilizatorii inițiali
// (o singură dată, dacă baza de date nu conține roluri; VEZI clasa Models/SeedData.cs)
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    SeedData.Initialize(services);
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseMigrationsEndPoint();
}
else
{
    app.UseExceptionHandler("/Home/Error");
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}

app.UseHttpsRedirection();
app.UseRouting();

app.UseAuthorization();

app.MapStaticAssets();

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}")
    .WithStaticAssets();

app.MapRazorPages()
   .WithStaticAssets();

app.Run();
