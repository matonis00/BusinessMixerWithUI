# CLAUDE.md

Avalonia (.NET 10) desktop wizard that seats business-mixer participants at tables across rounds by using OR-Tools CP-SAT; the UI is in Polish.
User-facing docs, the input format and the solver strategies are in [README.md](README.md). This file doesn't repeat them.

## Commands

```bash
dotnet restore BusinessMixerUI.sln
dotnet build BusinessMixerUI.sln                # Debug; includes Avalonia.Diagnostics
dotnet build BusinessMixerUI.sln -c Release
dotnet run --project BusinessMixerUI            # opens the GUI window (blocks until it is closed)
dotnet publish BusinessMixerUI/BusinessMixerUI.csproj -p:PublishProfile=win-x64 -p:Version=0.1.0-local -o publish/win-x64   # same as release CI
```

- **There are no tests, no linter, no formatter and no CI.** Don't claim tests passed; the verification step is `dotnet build`.
- A clean build currently prints existing warnings: CS8603 in `MixerSolution.cs` / `MixerConfiguration.cs` and NU1903 for the transitive `Tmds.DBus.Protocol`. Don't treat them as regressions, and don't add new ones.

## Architecture

- Single project: `BusinessMixerUI/`. MVVM with CommunityToolkit.Mvvm.
- `Program.cs` → `App.OnFrameworkInitializationCompleted` → `MainWindow` (DataContext `MainWindowViewModel`).
- `MainWindowViewModel.CurrentViewModel` is the current wizard step. `Views/MainWindow.axaml` maps each VM type to its View through **explicit `DataTemplate`s**. `ViewLocator` (registered in `App.axaml`) is only a fallback.
- `NavigationService` (in `ViewModels/`) creates a **new** VM on every navigation and holds the shared wizard state: `Configuration` (`MixerConfiguration`) and `Solution` (`MixerSolution`). VMs keep no state between steps unless they write it there.
- Wizard flow: `Start` → `SetupInput` (loads Excel into `Configuration`) → `SetupMixer` (writes TableSize/NumberOfRounds/AutoForbidSameCompany) → `ForbiddenPairs` → `NeededPairs` → `Mixing` (solve on `Task.Run`, then export).
- Domain logic lives in `Models/`:
  - `ExcelConfigurationLoader`: Excel ⇄ `MixerConfiguration` (ClosedXML).
  - `MixerConfiguration`: participants, `ForbiddenPairs` / `NeededPairs` as `HashSet<(int,int)>` normalized to `(min,max)`, JSON via `*PairsList` shadow properties.
  - `AdaptiveMixerSolver` → tries the strategies from `RelaxationLevel.CreateRelaxationHierarchy` in order → `BusinessMixerSolver` builds and solves a CP-SAT model (bool var per participant×round×table).
  - `MixerSolution.Arrangement` is `List<round<List<table<List<participantId>>>>>`.
  - `ExcelSolutionExporter` / `WordSolutionExporter`: `ExportAll(baseFileName)` writes `_admin`, `_stoliki` and `_rundy` files.
  - `SolutionValidator` / `ValidationResult`: an independent checker. **It isn't wired into the UI.**

## Where to add things

- **New wizard step**: follow these steps.
  1. Add `ViewModels/<Name>ViewModel.cs` (a `partial` class deriving from `ViewModelBase`, taking `NavigationService` in its constructor).
  2. Add `Views/<Name>View.axaml(.cs)` with `x:DataType` set to the VM.
  3. Add a `DataTemplate` in `Views/MainWindow.axaml`.
  4. Add `NavigateTo<Name>()` in `NavigationService`.
  5. Update the Back/Next commands of the neighbouring VMs.
- **New solver strategy**: add a `SolverStrategy` entry in `Models/RelaxationLevel.cs`. The attempt count is capped by `maxAttempts` in `MixingViewModel.Mix` (currently 4).
- **New constraint**: add it in `BusinessMixerSolver.Solve` next to the numbered `// Constraint N` blocks. If the constraint needs data, add that data to `MixerConfiguration`.
- **New export format**: add an exporter class in `Models/` with the same `(config, solution)` constructor and an `ExportAll` method, and add a `[RelayCommand]` in `MixingViewModel` modelled on `ExportToExcel`.

## Code conventions (as used in the repo)

- File-scoped namespaces. `Models/*` uses namespace **`BusinessMixerUI`** (not `.Models`). ViewModels use `BusinessMixerUI.ViewModels`, and Views use `BusinessMixerUI.Views`.
- `Nullable` is enabled. `ImplicitUsings` is **not** enabled, so write explicit `using`s.
- MVVM: `[ObservableProperty]` on private `_camelCase` fields, `[RelayCommand]` on private methods (`Next`, `Back`, `Quit`, …), `partial void On<Prop>Changed` to raise dependent computed properties via `OnPropertyChanged(nameof(...))`.
- Compiled bindings are on by default (`AvaloniaUseCompiledBindingsByDefault`). Every view needs `x:DataType`.
- User-facing strings, exception messages and most comments are **Polish**. Identifiers are English. Keep that split.
- Logging uses `Console.WriteLine` / `Debug.WriteLine`. VMs catch exceptions and show them in status properties (`StatusMessage`, `ExportStatus`); there are no dialogs.
- Long work runs in `Task.Run` from async relay commands, and file pickers come from `desktop.MainWindow.StorageProvider`.

## Gotchas

- Participant `Id`s **must be 0..N-1** because they are used directly as indices into the solver's variables. The Excel loader assigns them sequentially; any other source must do the same.
- The `BusinessMixerSolver` constructor calls `GenerateForbiddenPairsFromCompanies()`, which mutates the shared config. Same-company pairs that the user removed in the UI come back at solve time when `AutoForbidSameCompany` is true.
- `ForbiddenPairsViewModel.RemoveRule` removes `(Id1, Id2)` exactly as displayed. Config pairs are stored normalized `(min,max)`, so the order matters.
- `SetupInputViewModel.LoadData` loads with hard-coded `tableSize=10, rounds=3`. `SetupMixerViewModel.Next` overwrites both values later.
- The model size grows about P²·R·T, and `Mix` can run 4 × 300 s. Test with small participant files.
- `Assets\**` is embedded as `AvaloniaResource`, so everything placed in `Assets/` ends up in the binary.
- `Avalonia.Diagnostics` is excluded from non-Debug builds (a condition in the csproj). Keep that condition.
- Don't edit `bin/` or `obj/`; they are generated.

## Working rules

- Run `dotnet build BusinessMixerUI.sln` after changes, and make sure no new errors or warnings appear.
- You can't drive the GUI from here. For UI changes, build the app and ask the user to check it manually.
- Don't commit or push unless asked. The repo has no commits yet, so there is no established message style. Use short, imperative English subjects.
- Don't add packages, analyzers or formatter configs without asking.

## CI & releases

- `.github/workflows/ci.yml` runs restore and a Release build on push and PR to `master`. Placeholders for `dotnet test` and `dotnet format` are commented in it.
- `.github/workflows/release.yml` runs on a `v*` tag or `workflow_dispatch` (with a `version` input).
  - Jobs: `version` → `build` (a matrix; currently only `win-x64` on `windows-latest`) → `release`, which writes `SHA256SUMS.txt` and runs `gh release create --generate-notes`. Only the `release` job has `contents: write`.
  - Versioning: tag `v1.2.3` → `-p:Version=1.2.3`, and a `-` suffix makes it a pre-release. The csproj default is `0.0.0-dev`.
- Publish settings (self-contained, single-file, `IncludeNativeLibrariesForSelfExtract`) live in `BusinessMixerUI/Properties/PublishProfiles/win-x64.pubxml`, not in the csproj. Putting `SelfContained` in the csproj would break RID-less `dotnet build` (NETSDK1031).
- To add a platform: add the RID to `<RuntimeIdentifiers>` in the csproj, add a `<rid>.pubxml`, and add a matrix entry (use `archive: tar.gz` for Linux/macOS, built on a native runner).
- Actions are pinned to commit SHAs with `# vX.Y.Z` comments. Keep that format when you bump them.
- Rider's Avalonia previewer can lock `bin/Release`. If that happens, build with `-o <scratch dir>` rather than killing the previewer.
