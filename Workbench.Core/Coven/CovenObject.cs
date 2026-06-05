using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace Workbench.Core.Coven;

/// <summary>
/// COVEN Generation 1: observable identity, metadata, and state.
/// </summary>
public abstract class CovenObject : INotifyPropertyChanged
{
	private string displayName;
	private string description;
	private CovenObjectState state;
	private bool isEnabled = true;
	private DateTimeOffset updatedAt = DateTimeOffset.Now;

	/// <summary>
	/// Initializes a new instance of the <see cref="CovenObject"/> class.
	/// </summary>
	/// <param name="id">Stable object id.</param>
	/// <param name="displayName">Display name for host surfaces.</param>
	/// <param name="description">Short object description.</param>
	/// <param name="generation">COVEN model generation.</param>
	protected CovenObject(string id, string displayName, string description, CovenGeneration generation)
	{
		Id = id;
		this.displayName = displayName;
		this.description = description;
		Generation = generation;
		state = CovenObjectState.Dormant;
	}

	/// <summary>
	/// Notifies listeners when a property value changes.
	/// </summary>
	public event PropertyChangedEventHandler? PropertyChanged;

	/// <summary>
	/// Gets the stable object id.
	/// </summary>
	public string Id { get; }

	/// <summary>
	/// Gets the COVEN model generation.
	/// </summary>
	public CovenGeneration Generation { get; }

	/// <summary>
	/// Gets or sets display name for host surfaces.
	/// </summary>
	public string DisplayName
	{
		get => displayName;
		set
		{
			var previous = displayName;
			if (SetProperty(ref displayName, value))
			{
				OnDisplayNameChanged(previous, value);
			}
		}
	}

	/// <summary>
	/// Gets or sets short object description.
	/// </summary>
	public string Description
	{
		get => description;
		set => SetProperty(ref description, value);
	}

	/// <summary>
	/// Gets or sets runtime state.
	/// </summary>
	public CovenObjectState State
	{
		get => state;
		set
		{
			var previous = state;
			if (SetProperty(ref state, value))
			{
				OnPropertyChanged(nameof(StateText));
				OnPropertyChanged(nameof(HasProblem));
				OnStateChanged(previous, value);
			}
		}
	}

	/// <summary>
	/// Gets state text for compact binding surfaces.
	/// </summary>
	public string StateText => State.ToString();

	/// <summary>
	/// Gets or sets a value indicating whether the object is enabled.
	/// </summary>
	public bool IsEnabled
	{
		get => isEnabled;
		set
		{
			var previous = isEnabled;
			if (SetProperty(ref isEnabled, value))
			{
				OnEnabledChanged(previous, value);
			}
		}
	}

	/// <summary>
	/// Gets the last time this object was updated.
	/// </summary>
	public DateTimeOffset UpdatedAt => updatedAt;

	/// <summary>
	/// Gets arbitrary metadata for host surfaces.
	/// </summary>
	public Dictionary<string, string> Metadata { get; } = [];

	/// <summary>
	/// Gets a value indicating whether the object is warning or faulted.
	/// </summary>
	public bool HasProblem => State is CovenObjectState.Warning or CovenObjectState.Faulted;

	/// <summary>
	/// Marks this object as updated.
	/// </summary>
	public void Touch()
	{
		updatedAt = DateTimeOffset.Now;
		OnPropertyChanged(nameof(UpdatedAt));
	}

	/// <summary>
	/// Sets a property and raises change notification.
	/// </summary>
	/// <typeparam name="T">Value type.</typeparam>
	/// <param name="storage">Backing field.</param>
	/// <param name="value">New value.</param>
	/// <param name="propertyName">Property name.</param>
	/// <returns>True when the value changed.</returns>
	protected bool SetProperty<T>(ref T storage, T value, [CallerMemberName] string? propertyName = null)
	{
		if (EqualityComparer<T>.Default.Equals(storage, value))
		{
			return false;
		}

		storage = value;
		Touch();
		OnPropertyChanged(propertyName);
		return true;
	}

	/// <summary>
	/// Raises property change notification.
	/// </summary>
	/// <param name="propertyName">Property name.</param>
	protected void OnPropertyChanged([CallerMemberName] string? propertyName = null)
	{
		PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
	}

	/// <summary>
	/// Runs when <see cref="DisplayName"/> changes so derived objects can update dependent identity fields.
	/// </summary>
	/// <param name="previousValue">Previous display name.</param>
	/// <param name="newValue">New display name.</param>
	protected abstract void OnDisplayNameChanged(string previousValue, string newValue);

	/// <summary>
	/// Runs when <see cref="State"/> changes so derived objects can update dependent state fields.
	/// </summary>
	/// <param name="previousValue">Previous state.</param>
	/// <param name="newValue">New state.</param>
	protected abstract void OnStateChanged(CovenObjectState previousValue, CovenObjectState newValue);

	/// <summary>
	/// Runs when <see cref="IsEnabled"/> changes so derived objects can update host availability.
	/// </summary>
	/// <param name="previousValue">Previous enabled value.</param>
	/// <param name="newValue">New enabled value.</param>
	protected abstract void OnEnabledChanged(bool previousValue, bool newValue);
}
