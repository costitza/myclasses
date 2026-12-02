using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EventHub.Data;
using Microsoft.AspNetCore.Mvc; // AutoValidateAntiforgeryTokenAttribute
using EventHub.Models;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
var connectionString = builder.Configuration.GetConnectionString("DefaultConnection") ?? throw new InvalidOperationException("Connection string 'DefaultConnection' not found.");
builder.Services.AddDbContext<ApplicationDbContext>(options =>
    options.UseSqlServer(connectionString));
builder.Services.AddDatabaseDeveloperPageExceptionFilter();

builder.Services.AddDefaultIdentity<ApplicationUser>(options =>
    options.SignIn.RequireConfirmedAccount = true)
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

// Fișierele încărcate de utilizatori în wwwroot/images sunt create în timpul rulării,
// deci nu apar în lista fișierelor statice generată la build, pe care o folosește MapStaticAssets.
// UseStaticFiles servește fișierele direct din wwwroot, inclusiv pe cele adăugate la rulare.
app.UseStaticFiles();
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
