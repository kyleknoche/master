# Mouthbreather Studio++ Foundation

This repository contains the Mouthbreather Studio++ WPF application and its supporting libraries.

The active application is MouthbreatherStudio.Wpf, with catalog, music matchmaking, and object model workspaces.

## Projects

- **Workbench.Core**
  - Shared host contracts and foundational model placeholders.
  - `Plugins/` contains the `IMBSPlugin` contract and DLL loader.
  - `SystemResources/` contains reusable local resource investigation contracts, snapshots, and Windows probes.
- **KyleAI.Core**
  - Phase 2 placeholder AI models only.
  - No API keys, no HTTP calls, no provider SDK integration in Phase 1.
- **KyleAI.OpenAI**
  - OpenAI-specific provider integration.
- **Workbench.Data**
  - File-backed repository and JSON store primitives.
- **Workbench.Build**
  - Generated C# project writing and DLL build orchestration.
- **Workbench.Plugins**
  - Explicit plugin scan, load, validation, and mount runtime behavior.
- **Workbench.Bounce**
  - Bounce/audio file scanning, Reason project interrogation, and report/copy helpers.

## Build

```powershell
dotnet build .\MouthbreatherStudioPlusPlus.slnx
```

## UI Status

Launch the current application with `dotnet run --project .\MouthbreatherStudio.Wpf\MouthbreatherStudio.Wpf.csproj`. The unified development branch is `main`.

## Architecture Note

- **Workbench.Core** is the shared contracts/model layer for host-facing concepts.
- Resource investigation belongs in **Workbench.Core/SystemResources** until a dedicated plugin adapter exists.
- Plugin DLL discovery is handled by `Workbench.Core/Plugins/MBSPluginLoader.cs`; plugin classes implement `IMBSPlugin`.
- **KyleAI.Core** is intentionally present but inactive in Phase 1, reserved for future AI integration.

## Documentation

The repository-wide human-oriented XML reference is in
[`docs/repository-documentation.xml`](docs/repository-documentation.xml). Each SDK-style project also
generates an assembly XML documentation file beside its build output through `Directory.Build.props`.
