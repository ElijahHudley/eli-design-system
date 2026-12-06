// Depends on: Controls/Display/Avatar.cs, Controls/Inputs/KeyInput.cs
using System.Globalization;

namespace StudioEli;

/// <summary>
/// ThreadRow is one conversation in an inbox list (T22, mobile/M07): square avatar, title, one-line preview, time
/// and an unread count. Unread rows set the title in ink with the count on an accent square. Selected rows take
/// surface with a 2 px accent-text edge, as an active list row.
/// </summary>
public class ThreadRow : Pressable
{
    public static readonly BindableProperty TitleProperty = Prop<ThreadRow, string>(nameof(Title), "");
    public static readonly BindableProperty PreviewProperty = Prop<ThreadRow, string?>(nameof(Preview), null);
    public static readonly BindableProperty TimeProperty = Prop<ThreadRow, string?>(nameof(Time), null);
    public static readonly BindableProperty CountProperty = Prop<ThreadRow, int>(nameof(Count), 0);
    public static readonly BindableProperty InitialsProperty = Prop<ThreadRow, string?>(nameof(Initials), null);
    public static readonly BindableProperty AvatarSourceProperty = Prop<ThreadRow, ImageSource?>(nameof(AvatarSource), null);
    public static readonly BindableProperty IsSelectedProperty = Prop<ThreadRow, bool>(nameof(IsSelected), false);
    public static readonly BindableProperty UnreadDescriptionProperty = Prop<ThreadRow, string>(nameof(UnreadDescription), "{0} unread");

    public string Title { get => (string)GetValue(TitleProperty); set => SetValue(TitleProperty, value); }
    /// <summary>The latest message, one line.</summary>
    public string? Preview { get => (string?)GetValue(PreviewProperty); set => SetValue(PreviewProperty, value); }
    /// <summary>Already formatted: 09:41, MON.</summary>
    public string? Time { get => (string?)GetValue(TimeProperty); set => SetValue(TimeProperty, value); }
    /// <summary>Unread messages. 0 hides the count.</summary>
    public int Count { get => (int)GetValue(CountProperty); set => SetValue(CountProperty, value); }
    public string? Initials { get => (string?)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public ImageSource? AvatarSource { get => (ImageSource?)GetValue(AvatarSourceProperty); set => SetValue(AvatarSourceProperty, value); }
    public bool IsSelected { get => (bool)GetValue(IsSelectedProperty); set => SetValue(IsSelectedProperty, value); }
    /// <summary>Spoken count; {0} is Count.</summary>
    public string UnreadDescription { get => (string)GetValue(UnreadDescriptionProperty); set => SetValue(UnreadDescriptionProperty, value); }

    readonly Avatar _avatar = new() { Size = 36, VerticalOptions = LayoutOptions.Center };
    readonly TextBlock _title = new(Tokens.Text.Value, Tokens.Key.Ink) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _preview = new(Tokens.Text.BodyS, Tokens.Key.InkMuted) { LineBreakMode = LineBreakMode.TailTruncation, MaxLines = 1 };
    readonly TextBlock _time = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { HorizontalOptions = LayoutOptions.End };
    readonly Panel _badge = new() { StrokeThickness = 0, MinimumWidthRequest = 18, HeightRequest = 18, HorizontalOptions = LayoutOptions.End, Padding = new Thickness(Tokens.Space.S4, 0) };
    readonly TextBlock _count = new(Tokens.Text.ExLabel.Tracked(0), Tokens.Key.OnAccent) { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    readonly Box _rule = Box.HRule();
    readonly Box _edge = new(Tokens.Key.AccentText) { WidthRequest = Tokens.Stroke.Indicator, HorizontalOptions = LayoutOptions.Start };
    readonly Grid _surface = new();
    readonly FocusRing _ring = new();

    public ThreadRow()
    {
        _badge.Content = _count;
        AutomationProperties.SetIsInAccessibleTree(_avatar, false);
        var text = new VerticalStackLayout { Spacing = Tokens.Space.S2, VerticalOptions = LayoutOptions.Center, Children = { _title, _preview } };
        var trailing = new VerticalStackLayout { Spacing = Tokens.Space.S6, VerticalOptions = LayoutOptions.Center, Children = { _time, _badge } };
        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S12,
            Padding = new Thickness(Tokens.Space.S16, Tokens.Space.S12),
            MinimumHeightRequest = 64,
        };
        row.Add(_avatar, 0);
        row.Add(text, 1);
        row.Add(trailing, 2);
        var rule = _rule;
        rule.VerticalOptions = LayoutOptions.End;
        _surface.Children.Add(row);
        _surface.Children.Add(_edge);
        _surface.Children.Add(rule);
        _surface.Children.Add(_ring);
        Content = _surface;
        KeyInput.AttachActivation(this, _ring);
        Ready();
    }

    protected override void OnInteraction(bool pressChanged, bool hoverChanged)
    {
        if (pressChanged && IsPressed) Feedback(_surface);
        Refresh();
    }

    protected override void Restyle()
    {
        var p = Palette;
        var unread = Count > 0;
        _avatar.Initials = Initials;
        _avatar.Source = AvatarSource;
        _avatar.Name = Title;
        _avatar.IsVisible = !string.IsNullOrEmpty(Initials) || AvatarSource is not null;

        _title.Text = Title;
        _title.Type = p.IsExtremo ? Tokens.Text.ExRowTitle : Tokens.Text.Value;
        _title.Ink = unread || IsSelected ? Tokens.Key.Ink : Tokens.Key.InkDim;
        _preview.Text = Preview;
        _preview.IsVisible = !string.IsNullOrEmpty(Preview);
        _preview.Type = p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.BodyS;
        _time.Text = Time;
        _time.IsVisible = !string.IsNullOrEmpty(Time);
        _time.Ink = unread ? Tokens.Key.AccentText : Tokens.Key.InkMuted;

        _badge.IsVisible = unread;
        _badge.FillInk = Tokens.Key.Accent;
        _count.Text = Count > 99 ? "99+" : Count.ToString("00", CultureInfo.InvariantCulture);

        _edge.IsVisible = IsSelected;
        _surface.BackgroundColor = IsSelected || IsHovered ? p.Surface : Colors.Transparent;

        var parts = new List<string?> { Title, Time, Preview };
        if (unread) parts.Insert(1, string.Format(CultureInfo.CurrentCulture, UnreadDescription, Count));
        SemanticProperties.SetDescription(this, string.Join(", ", parts.Where(s => !string.IsNullOrEmpty(s))));
    }
}
