// Depends on: nothing beyond the foundation.
using System.Globalization;

namespace StudioEli;

public enum ScopeKind
{
    /// <summary>Data: one list of bins per channel (1 luma, or 3 red, green, blue).</summary>
    Histogram,
    /// <summary>Data: one list per image column of luma levels 0 to 1.</summary>
    Waveform,
    /// <summary>Data: one [u, v] pair per sample, each −0.5 to 0.5.</summary>
    Vectorscope,
    /// <summary>Data: waveform columns for red, then green, then blue, in three equal runs.</summary>
    Parade,
}

/// <summary>
/// ScopeBox draws a colour scope for a frame (T24, D03): histogram, waveform, vectorscope or RGB parade on stage with a
/// faint graticule and a tracked kind label. Luma traces are ink-muted; channel traces use status-error, status-live
/// and accent-signal for red, green and blue at low alpha so overlaps read. It is an image with a text alternative:
/// Summary, or for histograms a generated clipping line ("Histogram, shadows clipped 0.0 %, highlights clipped 1.2 %").
/// </summary>
public class ScopeBox : ThemedView
{
    public static readonly BindableProperty KindProperty = Prop<ScopeBox, ScopeKind>(nameof(Kind), ScopeKind.Histogram);
    public static readonly BindableProperty DataProperty = Prop<ScopeBox, IList<IList<double>>?>(nameof(Data), null);
    public static readonly BindableProperty SummaryProperty = Prop<ScopeBox, string?>(nameof(Summary), null);

    public ScopeKind Kind { get => (ScopeKind)GetValue(KindProperty); set => SetValue(KindProperty, value); }
    /// <summary>Shape depends on Kind; see ScopeKind.</summary>
    public IList<IList<double>>? Data { get => (IList<IList<double>>?)GetValue(DataProperty); set => SetValue(DataProperty, value); }
    /// <summary>The text alternative. Generated for histograms when left empty.</summary>
    public string? Summary { get => (string?)GetValue(SummaryProperty); set => SetValue(SummaryProperty, value); }

    readonly Canvas _plot = new();
    readonly TextBlock _kind = new(Tokens.Text.ExLabel, Tokens.Key.InkFaint) { Margin = Tokens.Space.S6, HorizontalOptions = LayoutOptions.Start, VerticalOptions = LayoutOptions.Start };

    public ScopeBox()
    {
        HeightRequest = 120;
        _plot.Paint = Draw;
        AutomationProperties.SetIsInAccessibleTree(_kind, false);
        Content = new Panel { FillInk = Tokens.Key.Stage, Content = new Grid { Children = { _plot, _kind } } };
        AutomationProperties.SetIsInAccessibleTree(this, true);
        Ready();
    }

    static Color Channel(Palette p, int i, int count) => count < 3 ? p.InkMuted : i switch
    {
        0 => p.StatusError,
        1 => p.StatusLive,
        2 => p.AccentSignal,
        _ => p.InkMuted,
    };

    void Draw(ICanvas canvas, RectF rect, Palette p)
    {
        var data = Data ?? [];
        var r = rect.Inflate(-6, -6);
        canvas.StrokeSize = 1;
        canvas.StrokeColor = p.RuleFaint;
        if (Kind == ScopeKind.Vectorscope)
        {
            var size = Math.Min(r.Width, r.Height);
            var box = new RectF(r.Center.X - size / 2, r.Center.Y - size / 2, size, size);
            canvas.DrawEllipse(box);
            canvas.DrawLine(box.Center.X, box.Top, box.Center.X, box.Bottom);
            canvas.DrawLine(box.Left, box.Center.Y, box.Right, box.Center.Y);
            canvas.FillColor = p.InkMuted.WithAlpha(.5f);
            foreach (var pair in data)
            {
                if (pair.Count < 2) continue;
                var x = box.Center.X + (float)Math.Clamp(pair[0], -.5, .5) * size;
                var y = box.Center.Y - (float)Math.Clamp(pair[1], -.5, .5) * size;
                canvas.FillRectangle(x - .5f, y - .5f, 1.5f, 1.5f);
            }
            return;
        }
        for (var q = 1; q < 4; q++) canvas.DrawLine(r.Left, r.Top + r.Height * q / 4, r.Right, r.Top + r.Height * q / 4);

        if (Kind == ScopeKind.Histogram)
        {
            for (var c = 0; c < data.Count; c++)
            {
                var bins = data[c];
                if (bins.Count == 0) continue;
                var max = Math.Max(1e-9, bins.Max());
                var w = r.Width / bins.Count;
                canvas.FillColor = Channel(p, c, data.Count).WithAlpha(data.Count < 3 ? .8f : .45f);
                for (var i = 0; i < bins.Count; i++)
                {
                    var h = (float)(bins[i] / max) * r.Height;
                    canvas.FillRectangle(r.Left + i * w, r.Bottom - h, Math.Max(1, w), h);
                }
            }
            return;
        }

        // Waveform and parade: dots per column at each level.
        var runs = Kind == ScopeKind.Parade ? 3 : 1;
        var per = Math.Max(1, data.Count / runs);
        var runWidth = (r.Width - (runs - 1) * 4) / runs;
        for (var run = 0; run < runs; run++)
        {
            canvas.FillColor = (runs == 1 ? p.InkMuted : Channel(p, run, 3)).WithAlpha(.35f);
            var left = r.Left + run * (runWidth + 4);
            for (var col = 0; col < per && run * per + col < data.Count; col++)
            {
                var x = left + runWidth * col / per;
                foreach (var level in data[run * per + col])
                    canvas.FillRectangle(x, r.Bottom - (float)Math.Clamp(level, 0, 1) * r.Height, 1, 1);
            }
        }
    }

    protected override void Restyle()
    {
        _kind.Text = Kind switch { ScopeKind.Histogram => "Histogram", ScopeKind.Waveform => "Waveform", ScopeKind.Vectorscope => "Vectorscope", _ => "Parade" };
        _plot.Invalidate();
        SemanticProperties.SetDescription(this, Summary ?? Generated());
    }

    string Generated()
    {
        if (Kind != ScopeKind.Histogram || Data is not { Count: > 0 } data || data[0].Count == 0) return _kind.Text ?? "";
        var bins = data[0];
        var total = Math.Max(1e-9, bins.Sum());
        var c = CultureInfo.CurrentCulture;
        return $"Histogram, shadows clipped {(bins[0] / total * 100).ToString("0.0", c)} %, highlights clipped {(bins[^1] / total * 100).ToString("0.0", c)} %";
    }
}
