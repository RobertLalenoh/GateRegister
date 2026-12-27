// Program.cs: the start-up of the application.
// It does two things: (1) registers services in the dependency-injection container
// ("builder.Services.Add..."), and (2) builds the request pipeline: the middleware every
// HTTP request passes through ("app.Use..."), in the order written here.
using GateRegister;
using GateRegister.Data;
using GateRegister.Services;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Infrastructure;

// The builder reads appsettings.json, appsettings.{Environment}.json, user secrets (Development),
// environment variables and command-line arguments into builder.Configuration.
var builder = WebApplication.CreateBuilder(args);

// ---------- Database: SQLite ----------
// The connection string points to a file, e.g. "Data Source=App_Data/gateregister.db".
// A relative path is made relative to the project/app folder, and the folder is created if needed.
// In Docker the path is /app/data/gateregister.db on a volume (see Dockerfile / docker-compose.yml).
var sqlite = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("GateRegister") ?? "Data Source=App_Data/gateregister.db");
if (!Path.IsPathRooted(sqlite.DataSource))
    sqlite.DataSource = Path.Combine(builder.Environment.ContentRootPath, sqlite.DataSource);
var dataFolder = Path.GetDirectoryName(sqlite.DataSource)!;
Directory.CreateDirectory(dataFolder);

builder.Services.AddDbContext<AppDbContext>(o => o.UseSqlite(sqlite.ToString()));

// Data protection keys encrypt the anti-forgery tokens and the TempData cookie. Store them next to the
// database, so open forms keep working when the app or container restarts.
builder.Services.AddDataProtection()
    .PersistKeysToFileSystem(new DirectoryInfo(Path.Combine(dataFolder, "keys")))
    .SetApplicationName("GateRegister");

// ---------- MVC + translations ----------
// Translations live in the Resources folder (SharedResource.id.resx).
// AddViewLocalization lets views use IStringLocalizer; AddDataAnnotationsLocalization translates
// [Display] names and [Required] error messages via the same SharedResource file.
// AutoValidateAntiforgeryToken checks the hidden anti-forgery token on every POST (protects
// against cross-site request forgery). The <form> tag helper adds that token automatically.
builder.Services.AddLocalization(o => o.ResourcesPath = "Resources");
builder.Services
    .AddControllersWithViews(o => o.Filters.Add(new AutoValidateAntiforgeryTokenAttribute()))
    .AddViewLocalization()
    .AddDataAnnotationsLocalization(o =>
        o.DataAnnotationLocalizerProvider = (_, factory) => factory.Create(typeof(SharedResource)));

// Our own services. Singleton = one instance for the whole app (the clock has no state per request);
// Scoped = one instance per HTTP request (they use the per-request AppDbContext).
builder.Services.AddSingleton<SiteClock>();
// Editable settings (Settings page), stored in settings.json next to the database.
// The default overstay limit comes from appsettings.json (Site:OverstayHours).
builder.Services.AddSingleton(new SettingsStore(
    Path.Combine(dataFolder, "settings.json"),
    new SiteSettings(OverstayHours: builder.Configuration.GetValue("Site:OverstayHours", 10))));
builder.Services.AddScoped<GateService>();
builder.Services.AddScoped<ReportPdfService>();
builder.Services.AddScoped<PeopleImportService>();   // CSV import on the Settings page
builder.Services.AddSingleton<ManualService>();       // user manual on the Help page (+ PDF)

// QuestPDF requires choosing a licence type before the first PDF is generated.
// Missing glyphs (e.g. a font not installed in the container) fall back instead of throwing.
QuestPDF.Settings.License = LicenseType.Community;
QuestPDF.Settings.CheckIfAllTextGlyphsAreAvailable = false;

// ---------- Request pipeline (order matters) ----------
var app = builder.Build();

// Outside Development: show a friendly error page instead of the exception details,
// and tell browsers to always use HTTPS (HSTS).
if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

// Redirect http:// to https:// (when an HTTPS port is configured), then serve files from wwwroot
// (css, js, Bootstrap) directly. UseStaticFiles comes before authentication, so these need no login.
app.UseHttpsRedirection();
app.UseStaticFiles();

// Pick the language per request: from the culture cookie (set by the EN/ID buttons),
// a ?culture= query string, or the browser's Accept-Language header. Default English.
string[] cultures = ["en", "id"];
app.UseRequestLocalization(new RequestLocalizationOptions()
    .SetDefaultCulture("en")
    .AddSupportedCultures(cultures)
    .AddSupportedUICultures(cultures));

// Routing finds the controller/action for the URL.
// (No authentication for now: every page is open. See README.)
app.UseRouting();

// Conventional routing: /{controller}/{action}/{id}, e.g. /Incidents/Edit/5.
// An empty URL goes to HomeController.Index (the guard screen).
app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

// At start-up: create/upgrade the database, and in Development fill an empty database with sample data.
// With migrations: apply them. Without migrations (quick start): create the tables directly.
using (var scope = app.Services.CreateScope())
{
    var services = scope.ServiceProvider;
    var db = services.GetRequiredService<AppDbContext>();
    if (db.Database.GetMigrations().Any())
        db.Database.Migrate();
    else
        db.Database.EnsureCreated();

    if (app.Environment.IsDevelopment())
        SeedData.Seed(db, services.GetRequiredService<SiteClock>());
}

// Start the web server and keep handling requests until the app is stopped.
app.Run();
