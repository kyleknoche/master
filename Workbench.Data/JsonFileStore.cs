using System.Text.Json;

namespace Workbench.Data;

public sealed class JsonFileStore
{
	private readonly JsonSerializerOptions serializerOptions;

	public JsonFileStore(string storageRoot)
	{
		StorageRoot = storageRoot;
		serializerOptions = new JsonSerializerOptions
		{
			WriteIndented = true,
			PropertyNameCaseInsensitive = true,
		};
	}

	public string StorageRoot { get; }

	public static JsonFileStore CreateDefault()
	{
		var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
		return new JsonFileStore(Path.Combine(localAppData, "MouthbreatherStudio"));
	}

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

	public string GetFilePath(string fileName)
	{
		return Path.Combine(StorageRoot, fileName);
	}
}
