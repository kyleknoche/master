namespace Workbench.Data;

public sealed class JsonRepository<T> : IRepository<T>
	where T : IEntityRecord
{
	private readonly JsonFileStore store;
	private readonly string fileName;

	public JsonRepository(JsonFileStore store, string fileName)
	{
		this.store = store;
		this.fileName = fileName;
	}

	public async Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default)
	{
		return await store.LoadListAsync<T>(fileName, cancellationToken);
	}

	public async Task<T?> GetByIdAsync(string id, CancellationToken cancellationToken = default)
	{
		var items = await GetAllAsync(cancellationToken);
		return items.FirstOrDefault(item => string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase));
	}

	public async Task SaveAsync(T item, CancellationToken cancellationToken = default)
	{
		var items = (await GetAllAsync(cancellationToken)).ToList();
		var existingIndex = items.FindIndex(existing => string.Equals(existing.Id, item.Id, StringComparison.OrdinalIgnoreCase));

		if (existingIndex >= 0)
		{
			items[existingIndex] = item;
		}
		else
		{
			items.Add(item);
		}

		await store.SaveListAsync(fileName, items.OrderBy(existing => existing.Id, StringComparer.OrdinalIgnoreCase).ToList(), cancellationToken);
	}

	public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
	{
		var items = (await GetAllAsync(cancellationToken))
			.Where(item => !string.Equals(item.Id, id, StringComparison.OrdinalIgnoreCase))
			.OrderBy(item => item.Id, StringComparer.OrdinalIgnoreCase)
			.ToList();

		await store.SaveListAsync(fileName, items, cancellationToken);
	}
}
