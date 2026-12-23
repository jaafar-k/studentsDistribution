# Students Distribution

Exam seating planner for the Lebanese University, Faculty of Technology. Import subjects and students from Excel, distribute each subject into exam rooms, fine-tune the seating, and print attendance sheets and name lists.

Available in English, French and Arabic (RTL), with light, dark and system themes.

![Dashboard](docs/screenshots/01-dashboard.png)

## Features

- **Excel import and export** of subjects and their students, with a preview before anything is saved.
- **Automatic distribution** of one subject, or all subjects at once, across the available rooms.
- **Seating chart** per room: click or drag to swap seats, undo, reset, and one-click alternation of English and French students so neighbours differ. Changes save automatically.
- **Exam date and time** per subject, shown on every printout.
- **Printouts**: seating chart, attendance sheets and an alphabetical name list, with the university header. Sidebar and buttons are hidden when printing.
- **Rooms**: inline editing, bulk add by range, and a warning listing the affected subjects before deleting a room that is in use.
- **Students**: searchable list showing each student's exam room and seat per subject.
- **Localization**: English, French and Arabic, including right-to-left layout.

## Screenshots

### Rooms
Edit capacities inline, add rooms in bulk.

![Rooms](docs/screenshots/02-rooms.png)

### Subjects and exam dates
Distribution status and exam date at a glance.

![Subjects](docs/screenshots/03-subjects.png)

### Distribution per room
Expand a subject to see its rooms and the English/French split, with shortcuts to the printouts.

![Subject distributions](docs/screenshots/04-subject-distributions.png)

### Students
Find a student and see where they sit for each exam.

![Students](docs/screenshots/05-students.png)

### Seating chart
Swap seats by click or drag, alternate languages, undo or reset.

![Seating chart](docs/screenshots/06-seating.png)

### Attendance sheet
One page per room, with the university header and exam date.

![Attendance sheet](docs/screenshots/07-attendance.png)

### Name list
Alphabetical list with room, row and seat, for posting at the door.

![Name list](docs/screenshots/08-name-list.png)

### Dark theme

![Dark theme](docs/screenshots/09-dark-theme.png)

### Arabic (RTL)

![Arabic](docs/screenshots/10-arabic-rtl.png)

## Tech stack

- .NET 10, hosted Blazor WebAssembly (`Server`, `Client`, `Shared`)
- EF Core 10 with SQLite
- Radzen.Blazor, Bootstrap 5, EPPlus 6, Serilog
- xUnit tests in `Tests`

## Getting started

Requires the [.NET 10 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet run --project Server --urls http://localhost:5093
```

Open http://localhost:5093. The database is created and migrated on first start at `%LOCALAPPDATA%\studentsDistribution.db`.

A sample file with 100 students is in `samples/students_100.xlsx`. Use the template link in the import dialog for the expected format.

### Tests

```powershell
dotnet test Tests/StudentsDistribution.Tests.csproj
```

## Project layout

| Folder | Contents |
| --- | --- |
| `Server` | ASP.NET Core API, EF Core context and migrations, services |
| `Client` | Blazor WebAssembly UI, resources (`.resx`) for en/fr/ar |
| `Shared` | View models and seat-layout rules used by both sides |
| `Tests` | Unit tests |
