# Prompt: Complete XML Documentation Pass

You are maintaining the Mouthbreather Studio++ repository at `c:\Projects\master`.

## Goal

Add thoughtful, accurate XML documentation to the entire C# codebase. Every meaningful type and member must be understandable to a human reading IntelliSense or the generated XML documentation files.

Document every publicly visible:

- Namespace and assembly marker where useful.
- Class, abstract class, sealed class, record, record struct, struct, interface, enum, and delegate.
- Constructor, including positional record constructors when the compiler reports them.
- Public and protected method, property, field, event, indexer, operator, and constant.
- Generic type parameter and method type parameter.
- Explicit interface member when its behavior is not obvious from the interface documentation.
- Internal type or member when it is a meaningful cross-file or domain concept rather than a trivial implementation detail.

Do not stop after documenting only the files that already contain comments. Use compiler diagnostics and a source inventory to find the missing surface.

## Repository context

The active projects are:

- `Workbench.Core`: shared host-neutral contracts and models, including COVEN, Object Model Lab, artifact graphs, plugin contracts, resource probes, and UML graph models.
- `Workbench.Data`: explicit JSON file-backed data access layer (DAL), repositories, and records.
- `Workbench.Build`: generated C# project writing, build orchestration, logs, plans, and artifact outputs.
- `Workbench.Plugins`: explicit plugin scan, assembly load, validation, dependency resolution, and rack mounting.
- `Workbench.Bounce`: bounced audio files, WAV metadata, audio pattern analysis, Reason project evidence, and CSV reports.
- `Workbench.BasicModules`: concrete basic reverb module example.
- `KyleAI.Core`: provider-neutral artificial intelligence (AI) request, response, task, and client contracts.
- `KyleAI.OpenAI`: OpenAI provider integration using the contracts from `KyleAI.Core`.
- `MouthbreatherStudio.Wpf`: transitional Windows Presentation Foundation (WPF) application and workspace code; document it accurately without treating it as the future architecture unless the source proves that.

The repository-wide human guide is `docs/repository-documentation.xml`. Update it only when the source architecture, vocabulary, or workflow descriptions need correction. Do not duplicate the entire API there; source XML comments are the API authority.

## Documentation quality rules

- Describe what a type or member actually does, not what its name suggests.
- Explain ownership, lifecycle, mutation, nullability, ordering, case sensitivity, cancellation, persistence, file effects, and failure behavior when those details are observable from the implementation.
- Use `<see cref="..." />` and `<paramref name="..." />` links where they improve navigation.
- Use `<value>` for non-obvious property semantics.
- Use `<returns>` for every non-void method and explain important result states.
- Use `<param>` for every parameter, including cancellation tokens and generic type parameters.
- Use `<exception>` only for exceptions the implementation can actually throw or deliberately propagates.
- Use `<remarks>` for architectural context, invariants, provisional behavior, or important constraints.
- Add short `<example>` blocks only where a realistic call sequence materially helps a human.
- Keep wording verbose enough to teach the concept, but avoid repeating the member name as empty narration.
- Expand acronyms at first meaningful use: Object Model Lab (OML), Unified Modeling Language (UML), Dynamic-Link Library (DLL), Windows Presentation Foundation (WPF), JavaScript Object Notation (JSON), comma-separated values (CSV), Waveform Audio File Format (WAV), application programming interface (API), data access layer (DAL), and artificial intelligence (AI).
- Treat COVEN as a repository-specific proper name because the source does not define an official expansion. Do not invent one.
- Preserve the repository's ASCII-first convention unless a source term genuinely requires another character set.
- Do not add documentation that claims guarantees the code does not enforce.
- Do not use blanket `NoWarn` suppression to hide missing documentation warnings.

## Execution plan

1. Read `README.md`, `ARCHITECTURE.md`, `docs/repository-documentation.xml`, and the project files before editing.
2. Inventory all C# files and all type/member declarations. Identify existing comments that are vague, inaccurate, or missing.
3. Work project by project, starting with `Workbench.Core`, then the persistence/build/plugin/audio libraries, then AI projects and WPF code.
4. Add comments in small coherent batches. Preserve code formatting, APIs, behavior, and unrelated user changes.
5. Ensure every generated-project source template in `Workbench.Build` also emits valid XML comments for the public APIs it creates.
6. Keep documentation close to the declaration it explains. Do not create a second source-of-truth API catalog.
7. Enable or preserve `<GenerateDocumentationFile>true</GenerateDocumentationFile>` for every SDK-style project through `Directory.Build.props` or an equivalent repository-level setting.
8. After each project or coherent batch, build the narrowest relevant project and repair malformed XML or incorrect `cref` references immediately.
9. At the end, build the full solution:

```powershell
dotnet build .\MouthbreatherStudioPlusPlus.slnx
```

10. Treat `CS1591` as a completeness signal. The final result must have zero missing XML-comment warnings for the documented API surface. If the repository intentionally exposes generated or framework-required members that cannot be documented, record the precise exception and reason in the prompt result instead of suppressing the warning broadly.
11. Validate that `docs/repository-documentation.xml` remains well-formed and that each project emits a correctly named XML file beside its assembly.
12. Run `git diff --check` and report unrelated pre-existing changes without reverting them.

## Required final report

Report:

- Projects and source areas documented.
- Any intentionally undocumented implementation-only members and why.
- Acronyms and domain terms clarified.
- XML documentation output locations.
- Build and warning results.
- Tests or checks run.
- Any remaining gaps, with exact file paths and symbols.

Do not claim the repository is fully documented while `CS1591` warnings or known public members remain unexplained.
