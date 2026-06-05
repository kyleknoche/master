using Workbench.Core.Coven;
using Workbench.Core.Plugins;

namespace Workbench.Wpf.Coven;

/// <summary>
/// COVEN Generation 3: WPF project rack device backed by a plugin or hosted module.
/// </summary>
public sealed class WpfCovenRackDevice : CovenHostObject
{
	private int slotNumber;
	private string deviceId;
	private string category;
	private string routeKey;
	private string routeKind;
	private string sourceAssemblyPath;
	private string errorText;
	private string upstreamTrace;
	private string downstreamTrace;
	private string buildArtifactPath;

	/// <summary>
	/// Initializes a new instance of the <see cref="WpfCovenRackDevice"/> class.
	/// </summary>
	/// <param name="id">Stable object id.</param>
	/// <param name="displayName">Display name for host surfaces.</param>
	/// <param name="description">Short object description.</param>
	/// <param name="regionKey">Host region key.</param>
	public WpfCovenRackDevice(string id, string displayName, string description, string regionKey)
		: base(id, displayName, description, regionKey, CovenGeneration.Third)
	{
		deviceId = id;
		category = "Utility";
		routeKey = regionKey;
		routeKind = "Module";
		sourceAssemblyPath = string.Empty;
		errorText = string.Empty;
		upstreamTrace = string.Empty;
		downstreamTrace = string.Empty;
		buildArtifactPath = string.Empty;
	}

	/// <summary>
	/// Gets or sets rack slot number.
	/// </summary>
	public int SlotNumber
	{
		get => slotNumber;
		set => SetProperty(ref slotNumber, value);
	}

	/// <summary>
	/// Gets or sets plugin device id.
	/// </summary>
	public string DeviceId
	{
		get => deviceId;
		set => SetProperty(ref deviceId, value);
	}

	/// <summary>
	/// Gets or sets device category.
	/// </summary>
	public string Category
	{
		get => category;
		set => SetProperty(ref category, value);
	}

	/// <summary>
	/// Gets or sets host route key.
	/// </summary>
	public string RouteKey
	{
		get => routeKey;
		set => SetProperty(ref routeKey, value);
	}

	/// <summary>
	/// Gets or sets host route kind.
	/// </summary>
	public string RouteKind
	{
		get => routeKind;
		set => SetProperty(ref routeKind, value);
	}

	/// <summary>
	/// Gets or sets source assembly path.
	/// </summary>
	public string SourceAssemblyPath
	{
		get => sourceAssemblyPath;
		set => SetProperty(ref sourceAssemblyPath, value);
	}

	/// <summary>
	/// Gets or sets mount error text.
	/// </summary>
	public string ErrorText
	{
		get => errorText;
		set
		{
			if (SetProperty(ref errorText, value))
			{
				State = string.IsNullOrWhiteSpace(value) ? CovenObjectState.Ready : CovenObjectState.Faulted;
			}
		}
	}

	/// <summary>
	/// Gets or sets upstream dependency trace text.
	/// </summary>
	public string UpstreamTrace
	{
		get => upstreamTrace;
		set => SetProperty(ref upstreamTrace, value);
	}

	/// <summary>
	/// Gets or sets downstream dependency trace text.
	/// </summary>
	public string DownstreamTrace
	{
		get => downstreamTrace;
		set => SetProperty(ref downstreamTrace, value);
	}

	/// <summary>
	/// Gets or sets generated build artifact path.
	/// </summary>
	public string BuildArtifactPath
	{
		get => buildArtifactPath;
		set => SetProperty(ref buildArtifactPath, value);
	}

	/// <summary>
	/// Gets a value indicating whether the rack device mounted cleanly.
	/// </summary>
	public bool IsMounted => State != CovenObjectState.Faulted && string.IsNullOrWhiteSpace(ErrorText);

	/// <summary>
	/// Creates a WPF COVEN rack device from a loaded plugin rack slot.
	/// </summary>
	/// <param name="slot">Plugin rack slot.</param>
	/// <returns>WPF COVEN rack device.</returns>
	public static WpfCovenRackDevice FromRackSlot(MBSPluginRackSlot slot)
	{
		var manifest = slot.Plugin?.Manifest;
		var device = new WpfCovenRackDevice(
			slot.DeviceId,
			slot.DisplayName,
			manifest?.Description ?? slot.Error ?? "Plugin device failed to mount.",
			manifest?.RouteKey ?? slot.DeviceId)
		{
			SlotNumber = slot.SlotNumber,
			DeviceId = slot.DeviceId,
			Category = slot.Category,
			RouteKey = manifest?.RouteKey ?? slot.DeviceId,
			RouteKind = manifest?.RouteKind ?? "Faulted",
			SourceAssemblyPath = slot.SourceAssemblyPath,
			ErrorText = slot.Error ?? string.Empty,
			SortOrder = manifest?.RackOrder ?? int.MaxValue,
		};

		device.State = slot.IsMounted ? CovenObjectState.Ready : CovenObjectState.Faulted;
		device.Metadata["SourceAssembly"] = slot.SourceAssemblyPath;
		device.Metadata["RouteKind"] = device.RouteKind;
		return device;
	}

	/// <inheritdoc />
	protected override void OnStateChanged(CovenObjectState previousValue, CovenObjectState newValue)
	{
		base.OnStateChanged(previousValue, newValue);
		OnPropertyChanged(nameof(IsMounted));
	}
}
