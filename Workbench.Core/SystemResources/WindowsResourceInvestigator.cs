namespace Workbench.Core.SystemResources;

/// <summary>
/// Default Windows resource investigator for local machine diagnostics.
/// </summary>
public sealed class WindowsResourceInvestigator : IResourceInvestigator
{
	private readonly IReadOnlyList<IResourceProbe> probes;

	/// <summary>
	/// Initializes a new instance of the <see cref="WindowsResourceInvestigator"/> class.
	/// </summary>
	public WindowsResourceInvestigator()
		: this([new WindowsMemoryProbe()])
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="WindowsResourceInvestigator"/> class.
	/// </summary>
	/// <param name="probes">Resource probes to run.</param>
	public WindowsResourceInvestigator(IReadOnlyList<IResourceProbe> probes)
	{
		this.probes = probes;
	}

	/// <inheritdoc />
	public async ValueTask<ResourceSnapshot> CaptureAsync(CancellationToken cancellationToken = default)
	{
		var results = new List<ResourceProbeResult>(probes.Count);

		foreach (var probe in probes)
		{
			results.Add(await probe.CaptureAsync(cancellationToken));
		}

		var memory = results.FirstOrDefault(result => result.Memory is not null)?.Memory ?? MemorySnapshot.Empty;
		return new ResourceSnapshot(DateTimeOffset.Now, memory, results);
	}
}
