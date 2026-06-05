namespace Workbench.Data;

public interface IRepository<T>
	where T : IEntityRecord
{
	Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

	Task<T?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

	Task SaveAsync(T item, CancellationToken cancellationToken = default);

	Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
