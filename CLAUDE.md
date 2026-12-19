# Project Instructions (EventViewer.Brokers.DARabbitMQ)

EventViewer broker for the Danieli Automation middleware over RabbitMQ. The repository was created from the broker
template: it builds, but every transport-specific part is still a `TODO` stub.

## Read first

1. `Docs/Progettazione-Funzionalita.md` — **what** the broker must do (functional design and decisions). It was agreed
   with the user: do not change a decision marked as taken without asking. Some template elements it removes
   (load-messages popup, decoders, manual subscription) are still in the code.
2. `Add New Broker Library_X.md` — the broker contract, deployment layout and checklist (`X` is `DARabbitMQ` here).
3. `Material/Docs/Dispatcher/` — analysis of the transport and of the message header. It comes from a **different**
   Danieli project: its message codes and structures do not apply; the `.h` files in `Material/Samples/` do.

`Material/` also holds the client DLLs (`Material/DA.CI/`). Never reference them from there: copy them to
`Assemblies/Brokers/DARabbitMQ/`. The folder may not be committed: if it is missing, ask the user.

Development planning (order of the steps, tasks) is up to the implementation session. The design asks to check the
loading of the `DA.CI` assemblies inside the application first. A RabbitMQ server and a Danieli application sending
messages are available during development: verify against them as the work proceeds.

## Framework conventions

The rules in `.claude/rules/` are the authoritative conventions of the WPF_Core / MVVM architecture. Before planning or
editing, find the topic in `.claude/rules/00-rule-routing.md` and read the matching rule. `MUST` / `MUST NOT` take
precedence over `SHOULD`. Reuse the existing framework abstractions before creating new ones.

The rules are a **copy** of the ones in `EventViewer.Master`, generated from
`EventViewer.App/.github/copilot-instructions.md`: do not edit them here, copy them again when they change there. The
paths they quote (`EventViewer.App/...`, `docs/claude-rules-sync-report.md`) are relative to `EventViewer.Master`,
normally cloned next to this repository. Names map as follows:

| Rules | This repository |
| --- | --- |
| `LIB_Library` | `EventViewer.Library` (referenced, not part of this repository); constants of the broker in `DARabbitMQ.Common` |
| Feature modules | `Library_DARabbitMQ` (no UI), `EventViewer.Views.DARabbitMQ` (views module) |
| `DbManagers/` | `EventViewer.Views.DARabbitMQ/DARabbitMQDbManager.cs` |
| `ViewNames.cs` / `Cnst.cs` | `DARabbitMQ.Common/Constants/` |
| `ModuleDependencies` | `EventViewer.Views.DARabbitMQ/ModuleDependencies.cs` |

`Library_DARabbitMQ` and `EventViewer.Views.DARabbitMQ` do not reference each other: shared types go in
`DARabbitMQ.Common`.

## Build and references

- .NET Framework 4.8, C# 7.3, legacy project format: add every new file to the `.csproj` (`Compile` / `Page` with
  `DependentUpon`). One type per file.
- Build `EventViewer.Brokers.DARabbitMQ.sln` with MSBuild. A **Debug** build deploys to
  `Documents\EventViewer\Brokers_Debug\DARabbitMQ\`. Do not use `$(SolutionDir)` in project files.
- `EventViewer.Contract` and `EventViewer.Library` come from `EventViewer.Contract.props` / `EventViewer.Library.props`:
  DLLs in `Assemblies/EventViewer/` standalone, project references inside `EventViewer.Master`. This repository is not
  yet a submodule of the Master.
- Close the running `EventViewer*.exe` instances before building.

## Host application for testing

The broker is only loaded by EventViewer, which lives in the sibling repository `EventViewer.Master` (same parent folder
as this repository). Do not copy the application into this repository.

- Debug build: `<parent>\EventViewer.Master\EventViewer.App\ModulesAssemblies\Debug\EventViewer.exe`. Resolve `<parent>`
  from the **main checkout** (`git rev-parse --git-common-dir`), because task worktrees live elsewhere.
- If it is missing or stale, build `EventViewer.Master\EventViewer.Master.sln` (Debug) with MSBuild. Do not edit the
  Master or its submodules: report problems to the user.
- The application finds the broker in `Documents\EventViewer\Brokers_Debug\DARabbitMQ\` (see Build above).
- The application stores its data in `Documents\EventViewer\` (shared with the user's real data): create a dedicated test
  area for DARabbitMQ and do not modify other areas.
- Only one EventViewer instance should run while building; close the ones you started.

## Working agreement

- The user commits: do not commit or push unless asked. Exception: when the user invokes the `development-orchestrator`
  skill, its Git workflow applies (commits, pushes, pull requests on the orchestrator branch and the task branches).
- Commit messages are one short line, without Co-Authored-By.
- The code is written in English; the design document and the conversation with the user are in Italian.
