# Prompt: Quick-Build DLL Forge

Build the first version of the COVEN quick-build DLL forge.

Project: `Workbench.Build`

Goal:

Take generated C# source/spec files, write a small buildable project, run `dotnet build`, and produce a traceable DLL artifact.

Core classes:

- `CovenBuildRequest`
- `CovenBuildPlan`
- `CovenBuildResult`
- `GeneratedProjectWriter`
- `DotnetBuildRunner`
- `BuildLogParser`
- `ArtifactOutputManager`

Artifact folder shape:

```text
Artifacts/
  coven/
    {artifact-id}/
      src/
      bin/
      obj/
      manifest.json
      build.log
      prompt.txt
      graph.json
```

Constraints:

- Do not execute arbitrary user scripts.
- Only build generated C# projects.
- Capture stdout/stderr.
- Store build logs.
- Return diagnostics instead of throwing for normal compiler errors.
- Use explicit build plan/result classes so a human can follow every step from prompt to source to DLL.

First milestone:

Generate and build a tiny class library DLL that implements `IMBSPlugin`.
