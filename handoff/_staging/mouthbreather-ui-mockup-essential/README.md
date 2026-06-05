# MyDotNetWorkbench

MyDotNetWorkbench is a Phase 1 host shell for an organic, extendable .NET desktop workbench.

## Projects

- **Workbench.Core**
  - Shared host contracts and foundational model placeholders.
  - `Plugins/` contains the `IMBSPlugin` contract and DLL loader.
  - `SystemResources/` contains reusable local resource investigation contracts, snapshots, and Windows probes.
- **Workbench.Navigation**
  - Typed navigation object model and static navigation provider.
  - Navigation is hardcoded C# objects (no JSON).
- **KyleAI.Core**
  - Phase 2 placeholder AI models only.
  - No API keys, no HTTP calls, no provider SDK integration in Phase 1.
- **Workbench.Wpf**
  - WPF host shell application with header, grouped navigation, module host, inspector, and console log.
  - Hosts the Resource Investigator view without owning the probe logic.

## Build

```powershell
dotnet build .\MyDotNetWorkbench.sln
```

## Run

```powershell
dotnet run --project .\Workbench.Wpf\Workbench.Wpf.csproj
```

## Phase 1 Behavior

- The app opens with a styled host shell.
- Left panel renders grouped navigation from `Workbench.Navigation`.
- Selecting any navigation item updates:
  - Center module host title/description/content.
  - Right inspector metadata.
  - Bottom console/event log.
- `AI Object Lab` explicitly reports Phase 2 status for live AI behavior.
- `Resource Investigator` captures live Windows RAM totals and usage from the System navigation group.

## Architecture Note

- **Workbench.Wpf** is the visual host shell and interaction surface.
- **Workbench.Navigation** is the typed navigation source that defines groups, items, and routes.
- **Workbench.Core** is the shared contracts/model layer for host-facing concepts.
- Resource investigation belongs in **Workbench.Core/SystemResources** until a dedicated plugin adapter exists. A future plugin project should reference the shared investigator instead of moving probe logic into WPF.
- Plugin DLL discovery is handled by `Workbench.Core/Plugins/MBSPluginLoader.cs`; plugin classes implement `IMBSPlugin`.
- **KyleAI.Core** is intentionally present but inactive in Phase 1, reserved for future AI integration.
