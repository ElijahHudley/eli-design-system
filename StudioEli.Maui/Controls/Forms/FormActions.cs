// Depends on: nothing beyond the foundation.
using System.Collections.ObjectModel;

namespace StudioEli;

/// <summary>
/// FormActions is the action row at the end of a form (shared/07). The first action is the primary. From 720 wide
/// the row sits at the trailing edge with the primary last (rightmost); on phones the actions stack full width,
/// primary first.
/// </summary>
public class FormActions : ThemedView
{
    /// <summary>The actions, primary first. Usually Buttons.</summary>
    public ObservableCollection<View> Actions { get; } = [];

    readonly Grid _grid = new();
    bool? _wide;

    public FormActions()
    {
        Actions.CollectionChanged += (_, _) => Layout(force: true);
        SizeChanged += (_, _) => Layout(force: false);
        Content = _grid;
        Ready();
    }

    bool IsWide => (Window?.Width ?? Width) >= Tokens.Bp.Compact;

    void Layout(bool force)
    {
        var wide = IsWide;
        if (!force && _wide == wide) return;
        _wide = wide;
        _grid.Clear();
        _grid.RowDefinitions.Clear();
        _grid.ColumnDefinitions.Clear();
        _grid.ColumnSpacing = _grid.RowSpacing = Tokens.Space.S12;

        if (wide)
        {
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            // Trailing alignment: secondary actions first, the primary at the end.
            var ordered = Actions.Skip(1).Concat(Actions.Take(1)).ToList();
            for (var i = 0; i < ordered.Count; i++)
            {
                _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
                ordered[i].HorizontalOptions = LayoutOptions.Fill;
                _grid.Add(ordered[i], i + 1, 0);
            }
        }
        else
        {
            for (var i = 0; i < Actions.Count; i++)
            {
                _grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
                Actions[i].HorizontalOptions = LayoutOptions.Fill;
                _grid.Add(Actions[i], 0, i);
            }
        }
    }

    protected override void Restyle() { }
}
