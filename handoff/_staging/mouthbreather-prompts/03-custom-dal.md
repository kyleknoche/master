# Prompt: Custom DAL

Build a custom data access layer for Mouthbreather Studio++.

Project: `Workbench.Data`

Goal: persist rack state, build artifacts, settings, plugin scan reports, and artifact graph data with vanilla JSON files.

No ORM. No database initially.
Use clear repository classes and explicit JSON file stores. Avoid generic cleverness that makes persistence hard to reason about.

Storage root:

`%LOCALAPPDATA%/MouthbreatherStudio`

Files:

- `settings.json`
- `rack-state.json`
- `artifact-index.json`
- `plugin-index.json`
- `build-history.json`

Core abstractions:

```csharp
public interface IRepository<T>
{
    Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<T?> GetByIdAsync(string id, CancellationToken cancellationToken = default);
    Task SaveAsync(T item, CancellationToken cancellationToken = default);
    Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
```

Implementation requirements:

- `JsonFileStore`
- `JsonRepository<T>`
- atomic writes: write temp file, then replace target
- clear load errors
- no silent data loss
- verbose, readable serialization code

Deliverables:

- DAL project
- repository abstractions
- JSON file implementation
- simple manual tests or a console-style smoke method if no test project exists yet
