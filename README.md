# Gate Register

A web app for the security guards at the gate. It records who enters and leaves the premises, shows who is inside
right now, and keeps a log of emergencies and accidents. It runs on a tablet or PC in English and Bahasa Indonesia.

![Guard screen with counters, the check-in list and recent activity](docs/images/guard-screen.png)

*All names, companies and incidents in the pictures are made-up sample data.*

**Contents:** [What it can do](#what-it-can-do) · [Run with Docker](#run-with-docker) ·
[Open in Visual Studio](#open-and-run-in-visual-studio) · [No authentication](#no-authentication-for-now) ·
[Before going live](#before-going-live)

## What it can do

### Check people in and out

The guard screen lists everyone who is **outside** or **inside**. One tap checks an employee or contractor in or out.

- Search by name, company or badge number, or filter by employees, contractors and visitors.
- Counters show how many people are inside and how many alerts there are.
- A contractor whose pass has expired or is not valid yet cannot be checked in; the button shows the reason.
- Contractors and visitors who stay longer than the overstay limit (10 hours by default) are flagged.
- The screen refreshes every 30 seconds, so check-ins at another gate appear by themselves.

### Register walk-in visitors

Guests, couriers and other visitors without a registration are added with a short form: name, organisation, who they
are visiting, visitor badge and purpose. Saving the form checks them in. Only the last 4 digits of an ID are asked for.

### Evacuation list

One tap shows everyone on the premises, with company or host and the time they came in. Print it and tick people off
at the assembly point.

![Evacuation list with a tick box for each person](docs/images/evacuation-list.png)

### Emergencies and accidents

Record what happened, where, how serious it was, who was involved, what was done and who was informed. Each incident
gets its own number, a follow-up log and a PDF report. The form shows the Indonesian emergency numbers. While a high or critical
incident is open, a red bar stays visible on every page.

![List of incidents with type, severity and status](docs/images/incidents.png)

<details>
<summary>Show the incident form</summary>

![Incident form with emergency numbers, type, severity and description](docs/images/incident.png)

</details>

### PDF reports

Download all visits and incidents for a day, week, month or year. The report has a summary, the total time on the
premises per person, every visit and every incident. Visits can be limited to employees, contractors or visitors.

![Report page with a choice of day, week, month or year](docs/images/reports.png)

### Registrations

Manage the employees and contractors who come in regularly: company, department, badge number, internal contact
person, validity dates and a note for the guards. People can be blocked without losing their visit history. Many
people can be added or updated at once by importing a CSV file.

![Registered employees and contractors with their pass status](docs/images/registrations.png)

### Two languages and a built-in manual

Switch between English and Bahasa Indonesia with one tap. The **Help** page contains the full user manual in both
languages, also as a PDF.

<details>
<summary>Show the guard screen in Bahasa Indonesia</summary>

![Guard screen in Bahasa Indonesia](docs/images/guard-screen-id.png)

</details>

## Technology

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

## Run with Docker

You only need [Docker Desktop](https://www.docker.com/products/docker-desktop/) (Windows or macOS; on Windows use
Linux containers) or Docker Engine with the Compose plugin (Linux), and Git. You do not need Visual Studio or .NET.

**1. Download the code**

```
git clone https://github.com/RobertLalenoh/GateRegister.git
cd GateRegister
```

**2. Build and start the app** (the first build downloads the .NET images and takes a few minutes)

```
docker compose up -d --build
```

**3. Open http://localhost:8080**

The database starts empty. Add employees and contractors under **Registrations**, or import a CSV file under **Settings**.

> **Security:** the app has no login. By default, other computers on your network can open it too. To allow only
> your own computer, change the port in `docker-compose.yml` to `"127.0.0.1:8080:8080"`. Never expose it directly
> to the internet.

### Everyday commands

Run these in the folder that contains `docker-compose.yml`:

| Task | Command |
|---|---|
| See if it is running | `docker compose ps` |
| Follow the log | `docker compose logs -f` |
| Stop (keeps the data) | `docker compose down` |
| Start again | `docker compose up -d` |
| Update to the latest code | `git pull`, then `docker compose up -d --build` |
| Stop and **delete all data** | `docker compose down -v` |

### Settings in docker-compose.yml

| Setting | Meaning |
|---|---|
| `ports: "8080:8080"` | The first number is the port on your computer. If 8080 is in use, choose another, e.g. `"8090:8080"`, and open http://localhost:8090 |
| `Site__PostName` | Guard post name, recorded with every check-in, check-out and incident |
| `Site__TimeZone` | Time zone, e.g. `Asia/Jakarta` |
| `ASPNETCORE_ENVIRONMENT` | `Production` starts empty. `Development` fills an empty database with made-up sample data (for a demo only) |

Run `docker compose up -d` after changing a setting.

### Data and backups

The SQLite database, the saved settings and the data-protection keys are in the `gateregister-data` volume, at
`/app/data` in the container. They survive restarts and updates. To copy the database to the current folder:

```
docker compose stop
docker compose cp gateregister:/app/data/gateregister.db .
docker compose start
```

For real use, put a reverse proxy with **HTTPS** in front of the container (IIS with ARR, nginx, Traefik).

## Using .NET 10 LTS instead

.NET 11 is supported for two years, .NET 10 (LTS) until November 2028. To use the LTS line, set
`<TargetFramework>` to `net10.0`, the `Microsoft.*` package versions to the latest `10.0.x`, and the
Docker images in the `Dockerfile` to `10.0`.

## Structure

```
GateRegister.sln            Visual Studio solution
docker-compose.yml          Docker run configuration
docs/images/                Pictures used in this README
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
- **HTTPS** and **backups** of the SQLite file (see "Run with Docker" above).
