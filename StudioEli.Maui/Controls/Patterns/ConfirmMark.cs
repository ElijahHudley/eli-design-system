// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// ConfirmMark confirms that something finished (T21, shared/07: success is a Toast or a ConfirmMark, never a green
/// field): a framed accent square whose check draws itself over dur-4, beside a tracked word (SAVED, SENT). Under reduced
/// motion the check appears at once. The word is announced when IsComplete turns on.
/// </summary>
public class ConfirmMark : ThemedView
{
    public static readonly BindableProperty IsCompleteProperty = Prop<ConfirmMark, bool>(nameof(IsComplete), false,
        changed: (m, o, n) => m.Run(o, n));
    public static readonly BindableProperty TextProperty = Prop<ConfirmMark, string?>(nameof(Text), null);
    public static readonly BindableProperty SizeProperty = Prop<ConfirmMark, double>(nameof(Size), 20d);

    public bool IsComplete { get => (bool)GetValue(IsCompleteProperty); set => SetValue(IsCompleteProperty, value); }
    /// <summary>SAVED.</summary>
    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    public double Size { get => (double)GetValue(SizeProperty); set => SetValue(SizeProperty, value); }

    readonly Canvas _mark = new() { VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _text = new(Tokens.Text.Label, Tokens.Key.AccentText) { VerticalOptions = LayoutOptions.Center };
    double _drawn;

    public ConfirmMark()
    {
        _mark.Paint = (canvas, rect, p) =>
        {
            var r = rect.Inflate(-.5f, -.5f);
            canvas.StrokeSize = 1;
            canvas.StrokeColor = IsComplete ? p.Accent : p.Rule;
            canvas.DrawRectangle(r);
            if (_drawn <= 0) return;
            canvas.FillColor = p.Accent;
            canvas.FillRectangle(r.Inflate(-2, -2));
            // The check runs short arm then long arm; the drawn fraction covers both in turn.
            var a = new PointF(r.Left + r.Width * .26f, r.Top + r.Height * .52f);
            var b = new PointF(r.Left + r.Width * .43f, r.Top + r.Height * .69f);
            var c = new PointF(r.Left + r.Width * .76f, r.Top + r.Height * .32f);
            var first = (float)Math.Min(1, _drawn / .35);
            var second = (float)Math.Clamp((_drawn - .35) / .65, 0, 1);
            canvas.StrokeColor = p.OnAccent;
            canvas.StrokeSize = Math.Max(1.5f, r.Width / 10);
            canvas.StrokeLineCap = LineCap.Square;
            canvas.StrokeLineJoin = LineJoin.Miter;
            canvas.DrawLine(a.X, a.Y, a.X + (b.X - a.X) * first, a.Y + (b.Y - a.Y) * first);
            if (second > 0) canvas.DrawLine(b.X, b.Y, b.X + (c.X - b.X) * second, b.Y + (c.Y - b.Y) * second);
        };
        Content = new HorizontalStackLayout { Spacing = Tokens.Space.S8, Children = { _mark, _text } };
        HorizontalOptions = LayoutOptions.Start;
        AutomationProperties.SetIsInAccessibleTree(_mark, false);
        Ready();
    }

    void Run(bool was, bool now)
    {
        if (!now)
        {
            this.AbortAnimation("se-confirm");
            _drawn = 0;
            _mark.Invalidate();
            return;
        }
        if (was) return;
        Motion.Run(this, "se-confirm", 0, 1, Tokens.Dur.D4, Tokens.Ease.Out, v =>
        {
            _drawn = v;
            _mark.Invalidate();
        });
        if (!string.IsNullOrEmpty(Text)) SemanticScreenReader.Announce(Text);
    }

    protected override void Restyle()
    {
        _mark.WidthRequest = _mark.HeightRequest = Size;
        if (IsComplete && !this.AnimationIsRunning("se-confirm")) _drawn = 1;
        _text.Text = Text;
        _text.Ink = IsComplete ? Tokens.Key.AccentText : Tokens.Key.InkMuted;
        _text.IsVisible = !string.IsNullOrEmpty(Text);
        _mark.Invalidate();
        SemanticProperties.SetDescription(this, IsComplete ? Text ?? "Done" : "");
    }
}
