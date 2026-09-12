namespace Workbench.Data;

/// <summary>Asynchronous create, read, update, and delete contract for records.</summary>
/// <typeparam name="T">Record type.</typeparam>
public interface IRepository<T>
	where T : IEntityRecord
{
	/// <summary>Loads all records.</summary>
	/// <param name="cancellationToken">Token used to cancel I/O.</param>
	/// <returns>All stored records.</returns>
	Task<IReadOnlyList<T>> GetAllAsync(CancellationToken cancellationToken = default);

	/// <summary>Finds a record by case-insensitive identifier.</summary>
	/// <param name="id">Identifier to find.</param>
	/// <param name="cancellationToken">Token used to cancel I/O.</param>
	/// <returns>The record, or <see langword="null" /> when absent.</returns>
	Task<T?> GetByIdAsync(string id, CancellationToken cancellationToken = default);

	/// <summary>Replaces an existing identifier or appends a new record.</summary>
	/// <param name="item">Record to store.</param>
	/// <param name="cancellationToken">Token used to cancel I/O.</param>
	Task SaveAsync(T item, CancellationToken cancellationToken = default);

	/// <summary>Deletes a record by identifier.</summary>
	/// <param name="id">Identifier to delete.</param>
	/// <param name="cancellationToken">Token used to cancel I/O.</param>
	Task DeleteAsync(string id, CancellationToken cancellationToken = default);
}
