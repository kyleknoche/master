using System.Text.Json;

namespace Workbench.Data;

/// <summary>Provides indented JSON list persistence below one storage root.</summary>
public sealed class JsonFileStore
{
	private readonly JsonSerializerOptions serializerOptions;

	/// <summary>Initializes a store rooted at a filesystem directory.</summary>
	/// <param name="storageRoot">Directory used for JSON files.</param>
	public JsonFileStore(string storageRoot)
	{
		StorageRoot = storageRoot;
		serializerOptions = new JsonSerializerOptions
		{
			WriteIndented = true,
			PropertyNameCaseInsensitive = true,
		};
	}

	/// <summary>Gets the storage root directory.</summary>
	public string StorageRoot { get; }

	/// <summary>Creates a store under the current user's local application-data directory.</summary>
	/// <returns>A default Mouthbreather Studio store.</returns>
	public static JsonFileStore CreateDefault()
	{
		var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		return new JsonFileStore(Path.Combine(localAppData, "MouthbreatherStudio"));
	}

	/// <summary>Loads a JSON array of records, returning an empty list for a missing file.</summary>
	/// <typeparam name="T">Element type.</typeparam>
	/// <param name="fileName">File name relative to <see cref="StorageRoot" />.</param>
	/// <param name="cancellationToken">Token used to cancel I/O.</param>
	/// <returns>Deserialized records.</returns>
	/// <exception cref="InvalidOperationException">Thrown when JSON or file reading fails.</exception>
	public async Task<IReadOnlyList<T>> LoadListAsync<T>(string fileName, CancellationToken cancellationToken = default)
	{
		var filePath = GetFilePath(fileName);
		if (!File.Exists(filePath))
		{
			return [];
		}

		try
		{
			await using var stream = File.OpenRead(filePath);
			var items = await JsonSerializer.DeserializeAsync<List<T>>(stream, serializerOptions, cancellationToken);
			return items ?? [];
		}
		catch (JsonException ex)
		{
			throw new InvalidOperationException($"Could not read JSON file '{filePath}': {ex.Message}", ex);
		}
		catch (IOException ex)
		{
			throw new InvalidOperationException($"Could not read file '{filePath}': {ex.Message}", ex);
		}
	}

	/// <summary>Serializes a record list and replaces the target file atomically when possible.</summary>
	/// <typeparam name="T">Element type.</typeparam>
	/// <param name="fileName">File name relative to <see cref="StorageRoot" />.</param>
	/// <param name="items">Items to serialize.</param>
	/// <param name="cancellationToken">Token used to cancel I/O.</param>
	public async Task SaveListAsync<T>(string fileName, IReadOnlyList<T> items, CancellationToken cancellationToken = default)
	{
		Directory.CreateDirectory(StorageRoot);
		var filePath = GetFilePath(fileName);
		var tempPath = $"{filePath}.{Guid.NewGuid():N}.tmp";

		try
		{
			await using (var stream = File.Create(tempPath))
			{
				await JsonSerializer.SerializeAsync(stream, items, serializerOptions, cancellationToken);
				await stream.FlushAsync(cancellationToken);
			}

			if (File.Exists(filePath))
			{
				File.Replace(tempPath, filePath, null);
			}
			else
			{
				File.Move(tempPath, filePath);
			}
		}
		catch
		{
			if (File.Exists(tempPath))
			{
				File.Delete(tempPath);
			}

			throw;
		}
	}

	/// <summary>Combines the storage root and a file name.</summary>
	/// <param name="fileName">File name.</param>
	/// <returns>Full file path.</returns>
	public string GetFilePath(string fileName)
	{
		return Path.Combine(StorageRoot, fileName);
	}
}
