// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// EqBand is the graphic equaliser (extremo C-11, AB-12): one 150 px column per band, filled from the centre line to
/// the gain in accent stepping from .15 to .6 toward the handle, a 3 px handle, the gain above (+3) and the frequency
/// under (1K). Drag a column, or tap it, to set its gain. Gains run from −Range to +Range dB.
/// </summary>
public class EqBand : ThemedView
{
    public static readonly BindableProperty FrequenciesProperty = Prop<EqBand, IList<string>?>(nameof(Frequencies), null, structure: true);
    public static readonly BindableProperty GainsProperty = Prop<EqBand, IList<double>?>(nameof(Gains), null, structure: true);
    public static readonly BindableProperty RangeProperty = Prop<EqBand, double>(nameof(Range), 12d);

    /// <summary>The band labels: 60, 250, 1K, 4K, 16K.</summary>
    public IList<string>? Frequencies { get => (IList<string>?)GetValue(FrequenciesProperty); set => SetValue(FrequenciesProperty, value); }
    /// <summary>One gain in dB per band. A mutable list is updated in place as bands move.</summary>
    public IList<double>? Gains { get => (IList<double>?)GetValue(GainsProperty); set => SetValue(GainsProperty, value); }
    public double Range { get => (double)GetValue(RangeProperty); set => SetValue(RangeProperty, value); }

    /// <summary>A band moved: its index and new gain.</summary>
    public event EventHandler<(int Band, double Gain)>? GainChanged;

    readonly Grid _grid = new() { ColumnSpacing = Tokens.Space.S8 };
    readonly List<(Canvas Column, TextBlock Value, TextBlock Label)> _bands = [];
    double[] _gains = [];

    public EqBand()
    {
        Content = _grid;
        Ready();
    }

    protected override void Rebuild()
    {
        _grid.Clear();
        _bands.Clear();
        var labels = Frequencies ?? [];
        _gains = [.. Enumerable.Range(0, labels.Count).Select(i => Gains is { } g && i < g.Count ? g[i] : 0)];
        _grid.ColumnDefinitions = [.. labels.Select(_ => new ColumnDefinition(GridLength.Star))];
        _grid.RowDefinitions = [new(GridLength.Auto), new(new GridLength(Tokens.Measure.EqBand)), new(GridLength.Auto)];
        for (var i = 0; i < labels.Count; i++)
        {
            var band = i;
            var value = new TextBlock(Tokens.Text.ExMeta.Tracked(.04), Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.Center };
            var label = new TextBlock(Tokens.Text.ExLabel, Tokens.Key.InkFaint, labels[i]) { HorizontalOptions = LayoutOptions.Center };
            var column = new Canvas { InputTransparent = false };
            column.Paint = (canvas, rect, p) => Draw(canvas, rect, p, _gains[band]);
            double start = 0;
            var pan = new PanGestureRecognizer();
            pan.PanUpdated += (_, e) =>
            {
                if (!IsEnabled || column.Height <= 0) return;
                if (e.StatusType == GestureStatus.Started) start = _gains[band];
                else if (e.StatusType == GestureStatus.Running) Set(band, start - e.TotalY / column.Height * 2 * Range);
            };
            column.GestureRecognizers.Add(pan);
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, e) =>
            {
                if (!IsEnabled || e.GetPosition(column) is not { } at || column.Height <= 0) return;
                Set(band, (1 - at.Y / column.Height * 2) * Range);
            };
            column.GestureRecognizers.Add(tap);
            SemanticProperties.SetDescription(column, $"{labels[i]} band");
            _grid.Add(value, i, 0);
            _grid.Add(column, i, 1);
            _grid.Add(label, i, 2);
            _bands.Add((column, value, label));
        }
    }

    void Set(int band, double gain)
    {
        gain = Math.Round(Math.Clamp(gain, -Range, Range) * 2) / 2;
        if (gain == _gains[band]) return;
        _gains[band] = gain;
        if (Gains is { IsReadOnly: false } list && band < list.Count) list[band] = gain;
        Restyle();
        GainChanged?.Invoke(this, (band, gain));
    }

    void Draw(ICanvas canvas, RectF rect, Palette p, double gain)
    {
        var centre = rect.Center.Y;
        var x = rect.Center.X;
        var w = Math.Min(rect.Width, 28);
        canvas.FillColor = p.RuleFaint;
        canvas.FillRectangle(x - .5f, rect.Top, 1, rect.Height);
        canvas.FillColor = p.Rule;
        canvas.FillRectangle(x - w / 2, centre - .5f, w, 1);
        var y = centre - (float)(gain / Range) * rect.Height / 2;
        var height = Math.Abs(centre - y);
        // Four flat steps from .15 at the centre to .6 at the handle.
        const int steps = 4;
        for (var s = 0; s < steps; s++)
        {
            var a = .15f + (.6f - .15f) * s / (steps - 1);
            var seg = height / steps;
            var segTop = y < centre ? centre - seg * (s + 1) : centre + seg * s;
            canvas.FillColor = (IsEnabled ? p.Accent : p.InkFaint).WithAlpha(a);
            canvas.FillRectangle(x - w / 2, segTop, w, seg);
        }
        canvas.FillColor = IsEnabled ? p.Accent : p.InkFaint;
        canvas.FillRectangle(x - w / 2, y - 1.5f, w, 3);
    }

    protected override void Restyle()
    {
        for (var i = 0; i < _bands.Count; i++)
        {
            var (column, value, _) = _bands[i];
            var g = _gains[i];
            value.Text = g > 0 ? $"+{g:0.#}" : g.ToString("0.#", System.Globalization.CultureInfo.CurrentCulture);
            value.Ink = g == 0 ? Tokens.Key.InkFaint : Tokens.Key.AccentText;
            column.Invalidate();
            SemanticProperties.SetHint(column, $"{g:0.#} decibels");
        }
    }
}
