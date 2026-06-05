using System.Collections.ObjectModel;

namespace Workbench.Core.Coven;

/// <summary>
/// COVEN Generation 2: base host object for navigation, panels, and modules.
/// </summary>
public class CovenHostObject : CovenObject
{
	private string header;
	private string regionKey;
	private string accentKey;
	private int sortOrder;
	private bool isVisible = true;
	private bool isSelected;
	private bool isExpanded = true;

	/// <summary>
	/// Initializes a new instance of the <see cref="CovenHostObject"/> class.
	/// </summary>
	/// <param name="id">Stable object id.</param>
	/// <param name="displayName">Display name for host surfaces.</param>
	/// <param name="description">Short object description.</param>
	/// <param name="regionKey">Host region key.</param>
	public CovenHostObject(string id, string displayName, string description, string regionKey)
		: this(id, displayName, description, regionKey, CovenGeneration.Second)
	{
	}

	/// <summary>
	/// Initializes a new instance of the <see cref="CovenHostObject"/> class.
	/// </summary>
	/// <param name="id">Stable object id.</param>
	/// <param name="displayName">Display name for host surfaces.</param>
	/// <param name="description">Short object description.</param>
	/// <param name="regionKey">Host region key.</param>
	/// <param name="generation">COVEN model generation.</param>
	protected CovenHostObject(string id, string displayName, string description, string regionKey, CovenGeneration generation)
		: base(id, displayName, description, generation)
	{
		header = displayName;
		this.regionKey = regionKey;
		accentKey = "Default";
	}

	/// <summary>
	/// Gets or sets header text for host surfaces.
	/// </summary>
	public string Header
	{
		get => header;
		set => SetProperty(ref header, value);
	}

	/// <summary>
	/// Gets or sets host region key.
	/// </summary>
	public string RegionKey
	{
		get => regionKey;
		set => SetProperty(ref regionKey, value);
	}

	/// <summary>
	/// Gets or sets visual accent key used by host renderers.
	/// </summary>
	public string AccentKey
	{
		get => accentKey;
		set => SetProperty(ref accentKey, value);
	}

	/// <summary>
	/// Gets or sets sort order within a host region.
	/// </summary>
	public int SortOrder
	{
		get => sortOrder;
		set => SetProperty(ref sortOrder, value);
	}

	/// <summary>
	/// Gets or sets a value indicating whether the object is visible.
	/// </summary>
	public bool IsVisible
	{
		get => isVisible;
		set => SetProperty(ref isVisible, value);
	}

	/// <summary>
	/// Gets or sets a value indicating whether the object is selected.
	/// </summary>
	public bool IsSelected
	{
		get => isSelected;
		set => SetProperty(ref isSelected, value);
	}

	/// <summary>
	/// Gets or sets a value indicating whether the object is expanded.
	/// </summary>
	public bool IsExpanded
	{
		get => isExpanded;
		set => SetProperty(ref isExpanded, value);
	}

	/// <summary>
	/// Gets child host objects.
	/// </summary>
	public ObservableCollection<CovenHostObject> Children { get; } = [];

	/// <inheritdoc />
	protected override void OnDisplayNameChanged(string previousValue, string newValue)
	{
		Header = newValue;
	}

	/// <inheritdoc />
	protected override void OnStateChanged(CovenObjectState previousValue, CovenObjectState newValue)
	{
	}

	/// <inheritdoc />
	protected override void OnEnabledChanged(bool previousValue, bool newValue)
	{
		IsVisible = newValue;
	}
}
