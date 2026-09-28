# Business Mixer

Business Mixer is a desktop app for event organizers who run business networking sessions ("business mixers").
It loads a participant list from Excel and uses Google OR-Tools (CP-SAT solver) to plan seating across several rounds. The goal is for every participant to meet as many new people as possible.
The app honours forbidden pairs (for example, people from the same company) and required pairs, and it exports the plan to Excel, Word or JSON.

> The user interface is in Polish.

## Features

- Import participants from an `.xlsx` file.
- Set the table size and the number of rounds. Optionally keep people from the same company apart.
- Add forbidden pairs (people who must never share a table) and required pairs (people who must meet at least once).
- An adaptive solver: if a perfect plan (every pair meets at most once) can't be found, it relaxes the constraints step by step (see [Solver strategies](#solver-strategies)).
- Result statistics: unique meetings, coverage %, repeated meetings, solve time.
- Export:
  - **Excel**: `mixer_solution_admin.xlsx`, `mixer_solution_stoliki.xlsx` (by table), `mixer_solution_rundy.xlsx` (by round)
  - **Word**: the same three views as `.docx`
  - **JSON**: the raw solution (`mixer_solution.json`)

## Prerequisites

| Tool | Version | Notes |
|------|---------|-------|
| .NET SDK | 10.0.x | `global.json` pins `10.0.0` with `rollForward: latestMajor` (tested with 10.0.302) |
| OS | Windows x64 | Avalonia is cross-platform, but the app is only built and tested on Windows |

You don't need anything else. OR-Tools ships its native libraries through NuGet.

## Getting started

```bash
git clone <repo-url>
cd BusinessMixerUI
dotnet restore BusinessMixerUI.sln
dotnet build BusinessMixerUI.sln
dotnet run --project BusinessMixerUI
```

Release build:

```bash
dotnet build BusinessMixerUI.sln -c Release
```

## Usage

The app is a step-by-step wizard:

1. **Start**: click *Start*.
2. **Input**: pick an Excel file and load the participants.
3. **Mixer setup**: set the table size, the number of rounds and whether to avoid seating people from the same company together.
4. **Forbidden pairs**: review the automatically generated same-company pairs and add your own.
5. **Needed pairs**: add pairs that must meet at least once.
6. **Mixing**: run the solver, review the statistics and preview, then export.

Solving can take a while. Each strategy attempt is limited to 300 s, and there are up to 4 attempts.

### Input Excel format

The app reads the first worksheet. Row 1 holds the headers (case-insensitive, any column order), and the data starts in row 2.

| Column | Required | Description |
|--------|----------|-------------|
| `Imię` (or `Imie`) | yes | First name |
| `Nazwisko` | yes | Last name |
| `Firma` | yes (column), value may be empty | Company. Participants from the same company can be kept apart automatically |
| `Stanowisko` | yes (column), value may be empty | Position |

Rows with no first name or no last name are skipped.

### Solver strategies

The strategies are defined in `Models/RelaxationLevel.cs` and are tried in this order:

1. **Ideal**: each pair meets at most once, and every table has `size-1` to `size` people.
2. **Flexible tables**: each pair meets at most once, and every table has `size-2` to `size+2` people.
3. **Up to 2 meetings**: repeated meetings are allowed but minimized.
4. **Up to 3 meetings**: repeated meetings are minimized, and every table has `2` to `size+3` people.

## Configuration

The app has no environment variables and no configuration files. You set everything in the UI.

## Tests, lint, formatting

This repository doesn't have a test project, a linter or a formatter configuration yet.

## Releases

*Planned:* GitHub Releases built by a GitHub Actions workflow (a Windows x64 publish). Until then, build the app locally as described above.

## Project structure

```
BusinessMixerUI.sln
global.json                  # .NET SDK pin
BusinessMixerUI/
├── BusinessMixerUI.csproj   # net10.0 WinExe, package references
├── Program.cs, App.axaml    # entry point, Avalonia app setup (Fluent theme, light)
├── ViewLocator.cs           # fallback VM -> View resolver
├── Assets/                  # icon and logo (embedded as AvaloniaResource)
├── Models/                  # domain logic: config, Excel import, solver, exporters, validator
├── ViewModels/              # MVVM view models + NavigationService (wizard state)
└── Views/                   # Avalonia XAML views (one per wizard step) + MainWindow
```

## Tech stack

- [Avalonia UI](https://avaloniaui.net/) 11.3 (Fluent theme)
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) 8.2 (source-generated MVVM)
- [Google OR-Tools](https://developers.google.com/optimization) 9.14 (CP-SAT)
- [ClosedXML](https://github.com/ClosedXML/ClosedXML) 0.105 (Excel)
- [DocumentFormat.OpenXml](https://github.com/dotnet/Open-XML-SDK) 3.4 (Word)
