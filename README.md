# Gate Register

ASP.NET Core MVC application for the security guards: who enters and leaves the premises,
walk-in visitors, emergencies and accidents, PDF reports (visits and incidents per day, week, month
or year), Registrations for employees and contractors, and Settings. English and Bahasa Indonesia.

| | |
|---|---|
| .NET / ASP.NET Core MVC | 11.0 (STS). For the LTS line use .NET 10, see below. |
| Database | SQLite through Entity Framework Core 11 |
| Login | None for now: every screen is open (see "No authentication" below) |
| Front end | Bootstrap 5.3.9 (restored automatically by LibMan on build) |
| PDF | QuestPDF (server-side) |
| Hosting | IIS / Kestrel, or Docker (Linux container) |

## Open and run in Visual Studio

1. Open **GateRegister.sln** (a Visual Studio version with .NET 11 support and the ASP.NET and web development workload).
2. Build (Ctrl+Shift+B). NuGet packages and Bootstrap are restored automatically.
3. Choose the launch profile in the toolbar next to the green Start button and press **F5**:
   - **https**: runs on your PC with the database in `GateRegister\App_Data\gateregister.db`.
   - **Container (Dockerfile)**: runs in Docker Desktop (Linux containers).
4. In Development the app fills an empty database with sample data (9 people, a year of visits, 3 incidents).

### Database migrations (Package Manager Console)

The first run creates the tables directly. Before going to production, switch to migrations once:
**Tools > NuGet Package Manager > Package Manager Console**, then:
```
Add-Migration Initial
Update-Database
```
From then on, after changing a model class: `Add-Migration <Name>`; the app applies new migrations
at start-up. Delete `App_Data\gateregister.db` first if it was created without migrations.
If you created migrations with an earlier version (SQL Server, or with accounts), delete the `Migrations` folder first.

## No authentication (for now)

There is no login: anyone who can reach the app can use every screen, including Registrations and Settings.
Check-ins, check-outs and incidents are recorded with the guard post name (`Site:PostName`) instead
of a guard's name. Only run it on the internal network until authentication is added again.
The anti-forgery check on all forms stays active.

## Settings

**Settings** in the top bar: the overstay limit in hours (default 10, from `Site:OverstayHours` in
`appsettings.json`). Contractors and visitors inside longer than that are flagged on the guard screen.
Saved values are stored in `settings.json` next to the database (`App_Data`, or `/app/data` in Docker).

**Import employees and contractors (CSV)**, also on the Settings page: download the template
(`/Settings/ImportTemplate`), fill it in Excel, save as CSV and upload. Every row is checked first with the
same rules as the Registrations form; if any row has an error, nothing is imported and the errors are listed
with their line numbers. Existing people are updated (contractors matched by badge no., employees by full name
and company). See `Services/PeopleImportService.cs`.

## Help and user manual

**Help** in the top bar shows the user manual in the chosen language (EN/ID), with **Download PDF**.
The text is in `GateRegister/Help/manual-en.md` and `manual-id.md`, built into the app as embedded resources.
They are copies of the "Eagle's Nest Gate Register – User manual" document: to update the manual, export each
tab of that document as Markdown and replace the two files. See `Services/ManualService.cs` for the supported
Markdown (headings, paragraphs, lists, checklists, tables, **bold**).

## Docker

The `Dockerfile` (in the project folder) builds a Linux image; `docker-compose.yml` (in the solution
folder) runs it with a volume for the database.

```
# in the solution folder
docker compose up -d --build
```
Then open http://localhost:8080. The SQLite database and the data-protection keys are stored in the `gateregister-data` volume at `/app/data`.

For real use, put a reverse proxy with **HTTPS** in front of the container (IIS with ARR, nginx,
Traefik).

**Backups:** copy `gateregister.db` from the volume (or `App_Data`) regularly, e.g.
`docker cp <container>:/app/data/gateregister.db .`, ideally while the app is stopped.

## Using .NET 10 LTS instead

.NET 11 is supported for two years, .NET 10 (LTS) until November 2028. To use the LTS line, set
`<TargetFramework>` to `net10.0`, the `Microsoft.*` package versions to the latest `10.0.x`, and the
Docker images in the `Dockerfile` to `10.0`.

## Structure

```
GateRegister.sln            Visual Studio solution
docker-compose.yml          Docker run configuration
GateRegister/
  Controllers/   Home (guard screen), Visitors, People (Registrations), Incidents, Reports, Settings, Culture (EN/ID)
  Data/          AppDbContext, SeedData (sample data)
  Models/        Person, Visit, Incident, enums
  Services/      GateService, ReportPdfService, SiteClock (Asia/Jakarta), ReportRange, SettingsStore
  ViewModels/    Form and screen models with validation
  Help/          User manual in English and Bahasa Indonesia (Markdown)
  Views/         Razor views; Shared/_Layout has the Rijkshuisstijl header
  Resources/     SharedResource.id.resx: Indonesian translations
  wwwroot/       site.css, site.js
  Dockerfile
```

## Before going live

- **Authentication**: add a login before the app is used outside a closed network.

- **Logo**: `wwwroot/img/eagles-nest.png` (shown in `Views/Shared/_Layout.cshtml`); favicon `wwwroot/img/favicon.png`.
- **QuestPDF licence**: check whether the Community licence applies to your organisation.
- **Privacy (UU PDP)**: agree a retention period for visits and incidents, and who may read incident reports.
- **HTTPS** and **backups** of the SQLite file (see Docker above).
