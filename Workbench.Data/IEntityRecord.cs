namespace Workbench.Data;

/// <summary>Minimum identity contract for a file-persisted record.</summary>
public interface IEntityRecord
{
	/// <summary>Gets the stable record identifier.</summary>
	string Id { get; }
}
