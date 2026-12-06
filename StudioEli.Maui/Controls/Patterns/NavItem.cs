// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// One destination in a Sidebar, ModeBar or Drawer: a label, an optional index code (01) or icon, a count badge and
/// one level of children. Records compare by value, so pass the same instance you read back from SelectedItem.
/// </summary>
public sealed record NavItem(string Label, string? Code = null, IconKind? Icon = null, int Count = 0)
{
    /// <summary>Sub-destinations shown under the item while it or one of them is selected.</summary>
    public IList<NavItem>? Children { get; init; }

    /// <summary>The count badge uses the error tone: overdue, failed.</summary>
    public bool IsAlert { get; init; }
}
