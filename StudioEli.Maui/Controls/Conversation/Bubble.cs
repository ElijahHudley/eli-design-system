// Depends on: Controls/Actions.cs (Chip)
using System.Collections.ObjectModel;

namespace StudioEli;

/// <summary>A reaction under a bubble: its mark, how many people chose it, and whether this person did.</summary>
public sealed record Reaction(string Mark, int Count, bool IsMine = false);

/// <summary>
/// Bubble is the message surface (shared/04b): square, no tail. Incoming sits on surface with a 1 px rule; outgoing
/// on elevated, or in Extremo on bg with a 1 px accent-text border. Never an accent fill. Body Mono 13, at most 68
/// characters wide. Reactions sit under it as small chips.
/// </summary>
[ContentProperty(nameof(Child))]
public class Bubble : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<Bubble, string?>(nameof(Text), null);
    public static readonly BindableProperty ChildProperty = Prop<Bubble, View?>(nameof(Child), null, changed: (b, _, n) => b._slot.Content = n);
    public static readonly BindableProperty IsOutgoingProperty = Prop<Bubble, bool>(nameof(IsOutgoing), false);
    public static readonly BindableProperty ReactionsProperty = Prop<Bubble, IList<Reaction>?>(nameof(Reactions), null, structure: true);

    /// <summary>The message text. Ignored when Child is set.</summary>
    public string? Text { get => (string?)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Rich content instead of Text: attachments, a code block, a Trace.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }
    /// <summary>Set by Message from its alignment; set it directly when a Bubble stands alone.</summary>
    public bool IsOutgoing { get => (bool)GetValue(IsOutgoingProperty); set => SetValue(IsOutgoingProperty, value); }
    public IList<Reaction>? Reactions { get => (IList<Reaction>?)GetValue(ReactionsProperty); set => SetValue(ReactionsProperty, value); }

    /// <summary>Raised with the reaction whose chip was pressed.</summary>
    public event EventHandler<Reaction>? ReactionClicked;

    /// <summary>68 characters of Mono 13 (a Mono advance is 0.6 em) plus the padding.</summary>
    public const double MaxMeasure = 13 * .6 * 68 + 2 * Tokens.Space.S14;

    readonly Panel _frame = new();
    readonly TextBlock _text = new TextBlock(Tokens.Text.Body, Tokens.Key.Ink).Wrapping();
    readonly ContentView _slot = new();
    readonly FlexLayout _reactions = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };

    public Bubble()
    {
        _frame.Padding = new Thickness(Tokens.Space.S14, Tokens.Space.S10);
        _frame.Content = new Grid { Children = { _text, _slot } };
        _frame.MaximumWidthRequest = MaxMeasure;
        _reactions.MaximumWidthRequest = MaxMeasure;
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _frame, _reactions } };
        Ready();
    }

    protected override void Rebuild()
    {
        _reactions.Clear();
        foreach (var reaction in Reactions ?? [])
        {
            var r = reaction;
            var chip = new Chip
            {
                Text = r.Mark,
                Count = r.Count,
                IsSelected = r.IsMine,
                Density = Density.Compact,
                Margin = new Thickness(0, 0, Tokens.Space.S6, Tokens.Space.S4),
            };
            chip.Clicked += (_, _) => ReactionClicked?.Invoke(this, r);
            _reactions.Add(chip);
        }
        _reactions.IsVisible = _reactions.Count > 0;
    }

    protected override void Restyle()
    {
        var p = Palette;
        _text.Text = Text;
        _text.IsVisible = Child is null;
        _slot.IsVisible = Child is not null;
        if (IsOutgoing)
        {
            _frame.FillInk = p.IsExtremo ? Tokens.Key.Bg : Tokens.Key.Elevated;
            _frame.StrokeInk = p.IsExtremo ? Tokens.Key.AccentText : Tokens.Key.Rule;
        }
        else
        {
            _frame.FillInk = Tokens.Key.Surface;
            _frame.StrokeInk = Tokens.Key.Rule;
        }
        var align = IsOutgoing ? LayoutOptions.End : LayoutOptions.Start;
        _frame.HorizontalOptions = align;
        _reactions.JustifyContent = IsOutgoing ? Microsoft.Maui.Layouts.FlexJustify.End : Microsoft.Maui.Layouts.FlexJustify.Start;
        _reactions.HorizontalOptions = align;
    }
}
