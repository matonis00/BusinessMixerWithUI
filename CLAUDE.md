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
dotnet test BusinessMixerUI.sln                 # all tests (~1 s)
dotnet test BusinessMixerUI.sln --filter "FullyQualifiedName~MixerConfigurationTests"               # one class
dotnet test BusinessMixerUI.sln --filter "FullyQualifiedName~ForbiddenPairsViewModelTests.RemoveRule"  # one test
dotnet format BusinessMixerUI.sln --verify-no-changes   # CI check; drop --verify-no-changes to fix
```

- A clean build has **0 warnings**. Nullable warnings are errors (`WarningsAsErrors=nullable` in both csproj files).
- Tests: `BusinessMixerUI.Tests/` (xUnit 2), with `Models/` and `ViewModels/` folders, `<Type>Tests` classes and `Method_Scenario_Expected` names. Helpers are in `TestData.cs`: `TempFile.Excel(...)` builds small .xlsx files and `TestConfigs.Create(...)` builds configs. VMs are tested without Avalonia through `TestNavigation.WithConfiguration(...)`.
- Solver tests use tiny instances (9 people, tables of 3, 2 rounds) and check the result with `SolutionValidator`. Keep new solver tests that small.
- For bug fixes, write a failing test first.
- `.editorconfig` enforces whitespace only. Style rules are suggestions, and imports aren't sorted. Don't add `dotnet_sort_system_directives_first`: it makes `dotnet format` reorder all usings.

## Architecture

- App project: `BusinessMixerUI/`, tests: `BusinessMixerUI.Tests/`. MVVM with CommunityToolkit.Mvvm.
- `Program.cs` → `App.OnFrameworkInitializationCompleted` → `MainWindow` (DataContext `MainWindowViewModel`).
- `MainWindowViewModel.CurrentViewModel` is the current wizard step. `Views/MainWindow.axaml` maps each VM type to its View through **explicit `DataTemplate`s**. `ViewLocator` (registered in `App.axaml`) is only a fallback.
- `NavigationService` (in `ViewModels/`) creates a **new** VM on every navigation and holds the shared wizard state: `Configuration` (`MixerConfiguration`) and `Solution` (`MixerSolution`). VMs keep no state between steps unless they write it there.
- Wizard flow: `Start` → `SetupInput` (loads Excel into `Configuration`) → `SetupMixer` (writes TableSize/NumberOfRounds/AutoForbidSameCompany, and generates or removes same-company forbidden pairs) → `ForbiddenPairs` → `NeededPairs` → `Mixing` (solve on `Task.Run`, can be cancelled, then export).
- Domain logic lives in `Models/`:
  - `ExcelConfigurationLoader`: Excel ⇄ `MixerConfiguration` (ClosedXML).
  - `MixerConfiguration`: participants, `ForbiddenPairs` / `NeededPairs` as `HashSet<(int,int)>` normalized to `(min,max)`, JSON via `*PairsList` shadow properties. Always change pairs through `Add…`/`Remove…Pair`, never on the sets directly. They normalize with `NormalizePair` and ignore `(a,a)`.
  - `AdaptiveMixerSolver` → tries the strategies from `RelaxationLevel.CreateRelaxationHierarchy` in order → `BusinessMixerSolver` builds and solves a CP-SAT model (bool var per participant×round×table). Both take a `CancellationToken`. Cancellation throws `OperationCanceledException`, which calls `CpSolver.StopSearch`, and the partial result is discarded.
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
- Logging uses `Console.WriteLine` / `Debug.WriteLine`. VMs catch exceptions and show them to the user through status properties (`StatusMessage`, `ExportStatus`, `SetupInputViewModel.ErrorMessage`), rendered as coloured banners in the view. There are no dialogs.
- To cancel an async command, use `[RelayCommand(IncludeCancelCommand = true)]` with a `CancellationToken` parameter, and bind the button to the generated `<Name>CancelCommand` (as `MixCancelCommand` does).
- Long work runs in `Task.Run` from async relay commands, and file pickers come from `desktop.MainWindow.StorageProvider`.

## Gotchas

- Participant `Id`s **must be 0..N-1** because they are used directly as indices into the solver's variables. The Excel loader assigns them sequentially; any other source must do the same.
- Same-company forbidden pairs are generated in **one place only**: `SetupMixerViewModel.Next`. The solver, the ForbiddenPairs screen and `SolutionValidator` must use `Configuration.ForbiddenPairs` as given. Don't add another `GenerateForbiddenPairsFromCompanies()` call, or pairs the user removed will come back.
- `PairDisplay` keeps the order in which the pair was clicked, so remove pairs through `RemoveForbiddenPair`/`RemoveNeededPair`, which normalize the order.
- `SetupInputViewModel.LoadData` loads with hard-coded `tableSize=10, rounds=3`. `SetupMixerViewModel.Next` overwrites both values later.
- The model size grows about P²·R·T, and `Mix` can run 4 × 300 s. Test with small participant files.
- `Assets\**` is embedded as `AvaloniaResource`, so everything placed in `Assets/` ends up in the binary.
- `Avalonia.Diagnostics` is excluded from non-Debug builds (a condition in the csproj). Keep that condition.
- Don't edit `bin/` or `obj/`; they are generated.

## Working rules

- After changes, run `dotnet build`, `dotnet test` and `dotnet format --verify-no-changes`. All three must pass with 0 warnings, as in CI.
- You can't drive the GUI from here. For UI changes, build the app and ask the user to check it manually.
- Don't commit or push unless asked. Commit messages in the history are short English phrases without prefixes (for example `Github Actions Workflow`). Keep formatting-only changes in separate commits.
- Don't add packages, analyzers or formatter configs without asking.

## CI & releases

- `.github/workflows/ci.yml` runs on push and PR to `master`: restore, Release build, `dotnet test`, then `dotnet format --verify-no-changes`.
- `.github/workflows/release.yml` runs on a `v*` tag or `workflow_dispatch` (with a `version` input).
  - Jobs: `version` → `build` (a matrix; currently only `win-x64` on `windows-latest`) → `release`, which writes `SHA256SUMS.txt` and runs `gh release create --generate-notes`. Only the `release` job has `contents: write`.
  - Versioning: tag `v1.2.3` → `-p:Version=1.2.3`, and a `-` suffix makes it a pre-release. The csproj default is `0.0.0-dev`.
- Publish settings (self-contained, single-file, `IncludeNativeLibrariesForSelfExtract`) live in `BusinessMixerUI/Properties/PublishProfiles/win-x64.pubxml`, not in the csproj. Putting `SelfContained` in the csproj would break RID-less `dotnet build` (NETSDK1031).
- To add a platform: add the RID to `<RuntimeIdentifiers>` in the csproj, add a `<rid>.pubxml`, and add a matrix entry (use `archive: tar.gz` for Linux/macOS, built on a native runner).
- Actions are pinned to commit SHAs with `# vX.Y.Z` comments. Keep that format when you bump them.
- Rider's Avalonia previewer can lock `bin/Release`. If that happens, build with `-o <scratch dir>` rather than killing the previewer.
