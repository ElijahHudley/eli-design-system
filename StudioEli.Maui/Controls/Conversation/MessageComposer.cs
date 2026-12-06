// Depends on: Controls/Forms.cs (Field), Controls/Actions.cs (Button), Controls/Inputs/IconButton.cs
using System.Collections.ObjectModel;
using System.Windows.Input;

namespace StudioEli;

/// <summary>
/// MessageComposer writes a message (T22, rebuilt on the Conversation set): a multiline Field, pending Attachments
/// above it, an optional attach button and Send. Return makes a new line; Send posts. Send is off while the text is
/// blank with nothing attached, and while IsBusy.
/// </summary>
public class MessageComposer : ThemedView
{
    public static readonly BindableProperty TextProperty = Prop<MessageComposer, string>(nameof(Text), "", BindingMode.TwoWay);
    public static readonly BindableProperty PlaceholderProperty = Prop<MessageComposer, string>(nameof(Placeholder), "Message");
    public static readonly BindableProperty SendTextProperty = Prop<MessageComposer, string>(nameof(SendText), "Send");
    public static readonly BindableProperty SendCommandProperty = Prop<MessageComposer, ICommand?>(nameof(SendCommand), null);
    public static readonly BindableProperty AttachCommandProperty = Prop<MessageComposer, ICommand?>(nameof(AttachCommand), null);
    public static readonly BindableProperty AttachDescriptionProperty = Prop<MessageComposer, string>(nameof(AttachDescription), "Attach");
    public static readonly BindableProperty IsBusyProperty = Prop<MessageComposer, bool>(nameof(IsBusy), false);
    public static readonly BindableProperty MaxLengthProperty = Prop<MessageComposer, int>(nameof(MaxLength), int.MaxValue);

    public string Text { get => (string)GetValue(TextProperty); set => SetValue(TextProperty, value); }
    /// <summary>Also the field's accessible name: the composer has no visible label.</summary>
    public string Placeholder { get => (string)GetValue(PlaceholderProperty); set => SetValue(PlaceholderProperty, value); }
    public string SendText { get => (string)GetValue(SendTextProperty); set => SetValue(SendTextProperty, value); }
    /// <summary>Executed with the trimmed text. The composer clears itself after.</summary>
    public ICommand? SendCommand { get => (ICommand?)GetValue(SendCommandProperty); set => SetValue(SendCommandProperty, value); }
    /// <summary>Shows the attach button when set.</summary>
    public ICommand? AttachCommand { get => (ICommand?)GetValue(AttachCommandProperty); set => SetValue(AttachCommandProperty, value); }
    public string AttachDescription { get => (string)GetValue(AttachDescriptionProperty); set => SetValue(AttachDescriptionProperty, value); }
    /// <summary>True while a send is in flight: Send shows busy and is off.</summary>
    public bool IsBusy { get => (bool)GetValue(IsBusyProperty); set => SetValue(IsBusyProperty, value); }
    /// <summary>Shows the count line when set.</summary>
    public int MaxLength { get => (int)GetValue(MaxLengthProperty); set => SetValue(MaxLengthProperty, value); }

    /// <summary>Pending Attachments, shown above the field. The composer does not clear them; the host does on send.</summary>
    public ObservableCollection<View> Attachments { get; } = [];

    /// <summary>Raised with the trimmed text.</summary>
    public event EventHandler<string>? Sent;

    readonly Field _field = new() { IsMultiline = true };
    readonly Button _send = new() { Variant = ButtonVariant.Primary };
    readonly IconButton _attach = new(SymbolKind.Plus, "Attach") { VerticalOptions = LayoutOptions.End };
    readonly FlexLayout _attachments = new() { Wrap = Microsoft.Maui.Layouts.FlexWrap.Wrap };

    public MessageComposer()
    {
        _field.SetBinding(Field.TextProperty, new Binding(nameof(Text), BindingMode.TwoWay, source: this));
        _field.FormValueChanged += (_, _) => Refresh();
        _send.Clicked += (_, _) => Send();
        _send.VerticalOptions = LayoutOptions.End;
        _attach.Clicked += (_, _) =>
        {
            if (AttachCommand?.CanExecute(null) == true) AttachCommand.Execute(null);
        };
        Attachments.CollectionChanged += (_, _) =>
        {
            _attachments.Clear();
            foreach (var a in Attachments)
            {
                a.Margin = new Thickness(0, 0, Tokens.Space.S8, Tokens.Space.S8);
                _attachments.Add(a);
            }
            Refresh();
        };

        var row = new Grid
        {
            ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star), new(GridLength.Auto)],
            ColumnSpacing = Tokens.Space.S8,
        };
        row.Add(_attach, 0);
        row.Add(_field, 1);
        row.Add(_send, 2);
        Content = new VerticalStackLayout { Spacing = Tokens.Space.S8, Children = { _attachments, row } };
        Ready();
    }

    bool CanSend => !IsBusy && IsEnabled && (!string.IsNullOrWhiteSpace(Text) || Attachments.Count > 0);

    /// <summary>Sends the current text if allowed. Returns false when Send is off.</summary>
    public bool Send()
    {
        if (!CanSend) return false;
        var text = Text.Trim();
        if (SendCommand is { } command)
        {
            if (!command.CanExecute(text)) return false;
            command.Execute(text);
        }
        Sent?.Invoke(this, text);
        Text = "";
        _field.FocusControl();
        return true;
    }

    public bool FocusControl() => _field.FocusControl();

    protected override void Restyle()
    {
        _field.Placeholder = Placeholder;
        _field.MaxLength = MaxLength;
        _field.ShowCount = MaxLength < int.MaxValue;
        SemanticProperties.SetDescription(_field, Placeholder);
        _send.Text = SendText;
        _send.IsBusy = IsBusy;
        _send.IsEnabled = CanSend;
        _attach.IsVisible = AttachCommand is not null;
        _attach.Label = AttachDescription;
        _attachments.IsVisible = Attachments.Count > 0;
    }
}
