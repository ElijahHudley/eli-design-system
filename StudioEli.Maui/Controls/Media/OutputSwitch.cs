// Depends on: Controls/Kit.cs, Controls/Navigation.cs (Segmented).
namespace StudioEli;

/// <summary>
/// OutputSwitch picks where sound goes (extremo C-03): a Segmented of outputs (PHONE · SPEAKER · STUDIO) and, while a
/// linked output is active, two drawn arrowheads and LINK in accent-text with a square beacon that is on 500 ms of every
/// 1.3 s. The word carries the state; the beacon is still under reduced motion.
/// </summary>
public class OutputSwitch : ThemedView
{
    public static readonly BindableProperty OutputsProperty = Prop<OutputSwitch, IList<string>?>(nameof(Outputs), null);
    public static readonly BindableProperty SelectedIndexProperty = Prop<OutputSwitch, int>(nameof(SelectedIndex), 0, BindingMode.TwoWay);
    public static readonly BindableProperty IsLinkedProperty = Prop<OutputSwitch, bool>(nameof(IsLinked), false,
        changed: (o, _, n) => o._loop.IsWanted = n);
    public static readonly BindableProperty LinkTextProperty = Prop<OutputSwitch, string>(nameof(LinkText), "Link");

    public IList<string>? Outputs { get => (IList<string>?)GetValue(OutputsProperty); set => SetValue(OutputsProperty, value); }
    public int SelectedIndex { get => (int)GetValue(SelectedIndexProperty); set => SetValue(SelectedIndexProperty, value); }
    /// <summary>The selected output is a linked device: shows the LINK beacon.</summary>
    public bool IsLinked { get => (bool)GetValue(IsLinkedProperty); set => SetValue(IsLinkedProperty, value); }
    public string LinkText { get => (string)GetValue(LinkTextProperty); set => SetValue(LinkTextProperty, value); }

    public event EventHandler<int>? OutputChanged;

    readonly Segmented _segments = new() { Density = Density.Compact };
    readonly TextBlock _link = new(Tokens.Text.ExLabel, Tokens.Key.AccentText) { VerticalOptions = LayoutOptions.Center };
    readonly Box _beacon = DisplayParts.Square(Tokens.Key.Accent, 6);
    readonly HorizontalStackLayout _linkRow;
    readonly AmbientLoop _loop;

    public OutputSwitch()
    {
        _segments.SelectionChanged += (_, i) =>
        {
            SelectedIndex = i;
            OutputChanged?.Invoke(this, i);
        };
        var arrows = new HorizontalStackLayout { Spacing = 1, VerticalOptions = LayoutOptions.Center, Children = { new TriangleMark(6) { Ink = Tokens.Key.AccentText }, new TriangleMark(6) { Ink = Tokens.Key.AccentText } } };
        _linkRow = new HorizontalStackLayout { Spacing = Tokens.Space.S6, VerticalOptions = LayoutOptions.Center, Children = { arrows, _link, _beacon } };
        _loop = new AmbientLoop(this, "se-beacon", s =>
        {
            var on = s * 1000 % Tokens.Loop.BeaconCycle < Tokens.Loop.BeaconOn;
            _beacon.Opacity = on ? 1 : .2;
        });
        var grid = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], ColumnSpacing = Tokens.Space.S12 };
        grid.Add(_segments, 0);
        grid.Add(_linkRow, 1);
        Content = grid;
        Ready();
    }

    protected override void Restyle()
    {
        if (!ReferenceEquals(_segments.Items, Outputs)) _segments.Items = Outputs;
        if (_segments.SelectedIndex != SelectedIndex) _segments.SelectedIndex = SelectedIndex;
        _link.Text = LinkText;
        _linkRow.IsVisible = IsLinked;
        if (!_loop.IsRunning) _beacon.Opacity = 1;
        SemanticProperties.SetDescription(_linkRow, IsLinked ? $"{LinkText} active" : "");
    }
}
