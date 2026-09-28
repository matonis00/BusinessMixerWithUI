# Business Mixer

Business Mixer is a desktop app for event organizers who run business networking sessions ("business mixers").
It loads a participant list from Excel and uses Google OR-Tools (CP-SAT solver) to plan seating across several rounds. The goal is for every participant to meet as many new people as possible.
The app honours forbidden pairs (for example, people from the same company) and required pairs, and it exports the plan to Excel, Word or JSON.

> The user interface is in Polish.

## Download

1. Go to [**Releases**](https://github.com/matonis00/BusinessMixerWithUI/releases/latest).
2. Download `BusinessMixer-<version>-win-x64.zip`. Windows 10/11 x64 is currently the only supported platform.
3. Unzip the archive and run `BusinessMixerUI.exe`. You don't need to install .NET because the runtime is bundled.

Notes:
- **SmartScreen:** the app isn't code-signed, so Windows may show "Windows protected your PC". Click **More info → Run anyway**.
- **First launch is slower:** the exe unpacks its native libraries (OR-Tools, Skia) to `%TEMP%\.net\BusinessMixerUI` the first time it runs.
- **Checksums:** every release includes a `SHA256SUMS.txt` file. To verify your download, run:
  ```powershell
  Get-FileHash .\BusinessMixer-<version>-win-x64.zip -Algorithm SHA256
  ```
- Versions whose tag contains a suffix (for example `v0.1.0-test`) are marked as **pre-releases**.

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

Build the same self-contained single-file exe that the release workflow produces:

```bash
dotnet publish BusinessMixerUI/BusinessMixerUI.csproj -p:PublishProfile=win-x64 -p:Version=0.1.0-local -o publish/win-x64
```

> If Rider's Avalonia previewer is open, it locks `bin/Release/...`, and `dotnet build -c Release` fails with MSB3021/MSB3027. Close the previewer, or build with `-o <other dir>`.

## Usage

The app is a step-by-step wizard:

1. **Start**: click *Start*.
2. **Input**: pick an Excel file and load the participants.
3. **Mixer setup**: set the table size, the number of rounds and whether to avoid seating people from the same company together.
4. **Forbidden pairs**: review the automatically generated same-company pairs and add your own.
5. **Needed pairs**: add pairs that must meet at least once.
6. **Mixing**: run the solver, review the statistics and preview, then export.

Solving can take a while. Each strategy attempt is limited to 300 s, and there are up to 4 attempts. You can stop it at any time with **Anuluj**; the partial result is discarded.

If the Excel file can't be loaded, the input screen shows the reason, for example a missing column, a file that is open in Excel, or a file that isn't `.xlsx`.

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

Unit tests (xUnit) are in `BusinessMixerUI.Tests/`. They cover the Excel loader, pair handling in `MixerConfiguration`, small solver runs (checked by `SolutionValidator`), cancellation, and the pair and input view models. They need no extra setup and run in about a second.

```bash
dotnet test BusinessMixerUI.sln
dotnet test BusinessMixerUI.sln --filter "FullyQualifiedName~ExcelConfigurationLoaderTests"   # a single class
```

Code style is defined in `.editorconfig`, and whitespace formatting is enforced:

```bash
dotnet format BusinessMixerUI.sln --verify-no-changes   # check (as in CI)
dotnet format BusinessMixerUI.sln                        # fix
```

Nullable warnings are treated as errors.

CI (`.github/workflows/ci.yml`) runs on every push and pull request to `master`: a Release build, the tests, and the format check.

## Releasing a new version

Releases are built by `.github/workflows/release.yml`. The workflow publishes a win-x64 build, zips it, adds `SHA256SUMS.txt`, and creates the GitHub release with auto-generated notes. The version comes from the tag (`v1.2.3` → `1.2.3`).

```bash
git checkout master
git pull
git tag v1.2.3
git push origin v1.2.3
```

You can also start it by hand: **Actions → Release → Run workflow**, then enter the version without the `v` (for example `1.2.3`). The workflow then creates the tag `v1.2.3` on the selected commit.

Tags with a suffix, such as `v1.3.0-rc.1` or `v0.1.0-test`, are published as **pre-releases**.

To delete a test release together with its tag:

```bash
gh release delete v0.1.0-test --cleanup-tag --yes
git tag -d v0.1.0-test
```

## Project structure

```
BusinessMixerUI.sln
global.json                  # .NET SDK pin
.github/workflows/           # ci.yml (build), release.yml (publish + GitHub release)
BusinessMixerUI/
├── BusinessMixerUI.csproj   # net10.0 WinExe, package references, default Version
├── Properties/PublishProfiles/win-x64.pubxml  # self-contained single-file publish settings
├── Program.cs, App.axaml    # entry point, Avalonia app setup (Fluent theme, light)
├── ViewLocator.cs           # fallback VM -> View resolver
├── Assets/                  # icon and logo (embedded as AvaloniaResource)
├── Models/                  # domain logic: config, Excel import, solver, exporters, validator
├── ViewModels/              # MVVM view models + NavigationService (wizard state)
└── Views/                   # Avalonia XAML views (one per wizard step) + MainWindow
BusinessMixerUI.Tests/       # xUnit tests (Models/, ViewModels/, TestData.cs helpers)
```

## Tech stack

- [Avalonia UI](https://avaloniaui.net/) 11.3 (Fluent theme)
- [CommunityToolkit.Mvvm](https://learn.microsoft.com/dotnet/communitytoolkit/mvvm/) 8.2 (source-generated MVVM)
- [Google OR-Tools](https://developers.google.com/optimization) 9.14 (CP-SAT)
- [ClosedXML](https://github.com/ClosedXML/ClosedXML) 0.105 (Excel)
- [DocumentFormat.OpenXml](https://github.com/dotnet/Open-XML-SDK) 3.4 (Word)
