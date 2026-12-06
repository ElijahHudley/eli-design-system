// Depends on: Controls/Display/Avatar.cs, Controls/Conversation/Bubble.cs
using System.Collections.ObjectModel;

namespace StudioEli;

public enum MessageAlign
{
    /// <summary>Incoming: avatar and text at the leading edge.</summary>
    Start,
    /// <summary>Outgoing: at the trailing edge.</summary>
    End,
}

/// <summary>
/// Message is one turn (shared/04b): optional square avatar, a header with sender (Label) and time (Meta), the
/// content, and a footer with status and actions (IconButtons). A Bubble inside takes the side from Align.
/// </summary>
[ContentProperty(nameof(Child))]
public class Message : ThemedView
{
    public static readonly BindableProperty SenderProperty = Prop<Message, string?>(nameof(Sender), null);
    public static readonly BindableProperty TimeProperty = Prop<Message, string?>(nameof(Time), null);
    public static readonly BindableProperty AlignProperty = Prop<Message, MessageAlign>(nameof(Align), MessageAlign.Start, structure: true);
    public static readonly BindableProperty InitialsProperty = Prop<Message, string?>(nameof(Initials), null);
    public static readonly BindableProperty AvatarSourceProperty = Prop<Message, ImageSource?>(nameof(AvatarSource), null);
    public static readonly BindableProperty ShowsAvatarProperty = Prop<Message, bool>(nameof(ShowsAvatar), true);
    public static readonly BindableProperty ShowsHeaderProperty = Prop<Message, bool>(nameof(ShowsHeader), true);
    public static readonly BindableProperty StatusProperty = Prop<Message, string?>(nameof(Status), null);
    public static readonly BindableProperty IsFailedProperty = Prop<Message, bool>(nameof(IsFailed), false);
    public static readonly BindableProperty ChildProperty = Prop<Message, View?>(nameof(Child), null, structure: true);

    public string? Sender { get => (string?)GetValue(SenderProperty); set => SetValue(SenderProperty, value); }
    /// <summary>Already formatted: 09:41.</summary>
    public string? Time { get => (string?)GetValue(TimeProperty); set => SetValue(TimeProperty, value); }
    public MessageAlign Align { get => (MessageAlign)GetValue(AlignProperty); set => SetValue(AlignProperty, value); }
    /// <summary>Avatar initials. With neither Initials nor AvatarSource no avatar column is drawn.</summary>
    public string? Initials { get => (string?)GetValue(InitialsProperty); set => SetValue(InitialsProperty, value); }
    public ImageSource? AvatarSource { get => (ImageSource?)GetValue(AvatarSourceProperty); set => SetValue(AvatarSourceProperty, value); }
    /// <summary>False keeps the avatar column empty, as for later turns in a MessageGroup.</summary>
    public bool ShowsAvatar { get => (bool)GetValue(ShowsAvatarProperty); set => SetValue(ShowsAvatarProperty, value); }
    public bool ShowsHeader { get => (bool)GetValue(ShowsHeaderProperty); set => SetValue(ShowsHeaderProperty, value); }
    /// <summary>The footer status: SENT, READ, FAILED.</summary>
    public string? Status { get => (string?)GetValue(StatusProperty); set => SetValue(StatusProperty, value); }
    /// <summary>Shows the status in the error colour.</summary>
    public bool IsFailed { get => (bool)GetValue(IsFailedProperty); set => SetValue(IsFailedProperty, value); }
    /// <summary>Usually a Bubble.</summary>
    public View? Child { get => (View?)GetValue(ChildProperty); set => SetValue(ChildProperty, value); }

    /// <summary>Footer actions, usually small IconButtons.</summary>
    public ObservableCollection<View> Actions { get; } = [];

    /// <summary>The avatar column: 28 square plus the gap.</summary>
    const double AvatarSize = 28;

    readonly Avatar _avatar = new() { Size = AvatarSize, VerticalOptions = LayoutOptions.Start };
    readonly TextBlock _sender = new(Tokens.Text.Label, Tokens.Key.InkDim);
    readonly TextBlock _time = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly HorizontalStackLayout _header;
    readonly TextBlock _status = new(Tokens.Text.Meta, Tokens.Key.InkMuted) { VerticalOptions = LayoutOptions.Center };
    readonly HorizontalStackLayout _actions = new() { Spacing = Tokens.Space.S4 };
    readonly HorizontalStackLayout _footer;
    readonly ContentView _slot = new();
    readonly VerticalStackLayout _body;
    readonly Grid _grid = new() { ColumnSpacing = Tokens.Space.S10 };

    public Message()
    {
        _header = new HorizontalStackLayout { Spacing = Tokens.Space.S8, Children = { _sender, _time } };
        _footer = new HorizontalStackLayout { Spacing = Tokens.Space.S8, Children = { _status, _actions } };
        _body = new VerticalStackLayout { Spacing = Tokens.Space.S6, Children = { _header, _slot, _footer } };
        AutomationProperties.SetIsInAccessibleTree(_avatar, false);
        Actions.CollectionChanged += (_, _) =>
        {
            _actions.Clear();
            foreach (var a in Actions) _actions.Add(a);
            Refresh();
        };
        Content = _grid;
        Ready();
    }

    bool HasAvatar => !string.IsNullOrEmpty(Initials) || AvatarSource is not null;

    protected override void Rebuild()
    {
        _grid.Clear();
        _grid.ColumnDefinitions.Clear();
        _slot.Content = Child;
        if (Child is Bubble bubble) bubble.IsOutgoing = Align == MessageAlign.End;
        var end = Align == MessageAlign.End;
        if (end)
        {
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            _grid.Add(_body, 0);
            _grid.Add(_avatar, 1);
        }
        else
        {
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
            _grid.Add(_avatar, 0);
            _grid.Add(_body, 1);
        }
        var side = end ? LayoutOptions.End : LayoutOptions.Start;
        _header.HorizontalOptions = _footer.HorizontalOptions = _slot.HorizontalOptions = side;
        // Sender then time at the start; time then sender at the end, so the name stays nearest the avatar.
        _header.Clear();
        if (end)
        {
            _header.Add(_time);
            _header.Add(_sender);
        }
        else
        {
            _header.Add(_sender);
            _header.Add(_time);
        }
    }

    protected override void Restyle()
    {
        var p = Palette;
        _avatar.Initials = Initials;
        _avatar.Source = AvatarSource;
        _avatar.Name = Sender;
        _avatar.IsVisible = HasAvatar;
        _avatar.Opacity = ShowsAvatar ? 1 : 0;
        _grid.ColumnSpacing = HasAvatar ? Tokens.Space.S10 : 0;

        _sender.Text = Sender;
        _sender.Type = p.IsExtremo ? Tokens.Text.ExLabel : Tokens.Text.Label;
        _time.Text = Time;
        _time.Type = p.IsExtremo ? Tokens.Text.ExMeta : Tokens.Text.Meta;
        _time.IsVisible = !string.IsNullOrEmpty(Time);
        _header.IsVisible = ShowsHeader && (!string.IsNullOrEmpty(Sender) || !string.IsNullOrEmpty(Time));

        _status.Text = Status;
        _status.Type = p.IsExtremo ? Tokens.Text.ExMeta.Tracked(.12) : Tokens.Text.Meta;
        _status.Ink = IsFailed ? Tokens.Key.StatusErrorText : Tokens.Key.InkMuted;
        _status.IsVisible = !string.IsNullOrEmpty(Status);
        _actions.IsVisible = Actions.Count > 0;
        _footer.IsVisible = _status.IsVisible || _actions.IsVisible;

        // One stop for the turn's words; actions stay separate stops.
        var said = Child is Bubble b ? b.Text : null;
        SemanticProperties.SetDescription(_header, string.Join(", ", new[] { Sender, Time, said }.Where(s => !string.IsNullOrEmpty(s))));
    }
}

/// <summary>MessageGroup stacks consecutive turns from one sender, space-4 apart. Only the first shows the header and avatar.</summary>
public class MessageGroup : ThemedView
{
    public ObservableCollection<Message> Messages { get; } = [];

    readonly VerticalStackLayout _stack = new() { Spacing = Tokens.Space.S4 };

    public MessageGroup()
    {
        Messages.CollectionChanged += (_, _) => Refresh(structure: true);
        Content = _stack;
        Ready();
    }

    protected override void Rebuild()
    {
        _stack.Clear();
        for (var i = 0; i < Messages.Count; i++)
        {
            Messages[i].ShowsHeader = i == 0;
            Messages[i].ShowsAvatar = i == 0;
            _stack.Add(Messages[i]);
        }
    }

    protected override void Restyle() { }
}
