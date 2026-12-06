// Depends on: Controls/Media/MediaTrack.cs.
namespace StudioEli;

/// <summary>
/// VolumeRow sets the level (extremo C-03): a VOL label, the 2 px track with its square knob, the level in percent and
/// a BOOST +6DB toggle that turns hot-text (accent-text outside Extremo) when on. Presentational.
/// </summary>
public class VolumeRow : ThemedView
{
    public static readonly BindableProperty VolumeProperty = Prop<VolumeRow, double>(nameof(Volume), .7, BindingMode.TwoWay);
    public static readonly BindableProperty IsBoostedProperty = Prop<VolumeRow, bool>(nameof(IsBoosted), false, BindingMode.TwoWay);
    public static readonly BindableProperty HasBoostProperty = Prop<VolumeRow, bool>(nameof(HasBoost), true);
    public static readonly BindableProperty LabelProperty = Prop<VolumeRow, string>(nameof(Label), "Vol");
    public static readonly BindableProperty BoostTextProperty = Prop<VolumeRow, string>(nameof(BoostText), "Boost +6dB");

    /// <summary>0 to 1.</summary>
    public double Volume { get => (double)GetValue(VolumeProperty); set => SetValue(VolumeProperty, value); }
    public bool IsBoosted { get => (bool)GetValue(IsBoostedProperty); set => SetValue(IsBoostedProperty, value); }
    public bool HasBoost { get => (bool)GetValue(HasBoostProperty); set => SetValue(HasBoostProperty, value); }
    public string Label { get => (string)GetValue(LabelProperty); set => SetValue(LabelProperty, value); }
    public string BoostText { get => (string)GetValue(BoostTextProperty); set => SetValue(BoostTextProperty, value); }

    public event EventHandler<double>? VolumeChanged;
    public event EventHandler<bool>? BoostChanged;

    readonly TextBlock _label = new(Tokens.Text.ExLabel, Tokens.Key.InkFaint) { VerticalOptions = LayoutOptions.Center };
    readonly MediaTrack _track = new();
    readonly TextBlock _value = new(Tokens.Text.ExMeta.Tracked(.04), Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center, WidthRequest = 30, HorizontalTextAlignment = TextAlignment.End };
    readonly TextBlock _boostText = new(Tokens.Text.ExLabel);
    readonly Panel _boostPlate = new() { Padding = new Thickness(Tokens.Space.S6, Tokens.Space.S4) };
    readonly Cell _boost;

    public VolumeRow()
    {
        _track.Moved += (v, _) =>
        {
            Volume = v;
            VolumeChanged?.Invoke(this, v);
        };
        _boostPlate.Content = _boostText;
        _boost = new Cell(_boostPlate) { VerticalOptions = LayoutOptions.Center };
        _boost.Interaction = c => c.Press(_boostPlate);
        _boost.Clicked += (_, _) =>
        {
            IsBoosted = !IsBoosted;
            BoostChanged?.Invoke(this, IsBoosted);
        };
        var grid = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S10,
        };
        grid.Add(_label, 0);
        grid.Add(_track, 1);
        grid.Add(_value, 2);
        grid.Add(_boost, 3);
        AutomationProperties.SetIsInAccessibleTree(_label, false);
        Content = grid;
        Ready();
    }

    protected override void Restyle()
    {
        var p = Palette;
        var on = IsBoosted ? (p.IsExtremo ? Tokens.Key.HotText : Tokens.Key.AccentText) : Tokens.Key.InkMuted;
        _label.Text = Label;
        if (!_track.IsDragging) _track.Value = Volume;
        var percent = (int)Math.Round(Math.Clamp(Volume, 0, 1) * 100);
        _value.Text = percent.ToString(System.Globalization.CultureInfo.CurrentCulture);
        _boostText.Text = BoostText;
        _boostText.Ink = on;
        _boostPlate.StrokeInk = IsBoosted ? on : Tokens.Key.Rule;
        _boost.IsVisible = HasBoost;
        SemanticProperties.SetDescription(_track, "Volume");
        SemanticProperties.SetHint(_track, $"{percent} percent");
        SemanticProperties.SetDescription(_boost, BoostText);
        SemanticProperties.SetHint(_boost, IsBoosted ? "On" : "Off");
    }
}
