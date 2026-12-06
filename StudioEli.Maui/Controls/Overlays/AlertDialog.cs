// Depends on: Controls/Overlays/Dialog.cs, Controls/Overlays/OverlayHost.cs, Controls/Inputs/KeyInput.cs, Controls/Actions.cs (Button)
namespace StudioEli;

/// <summary>
/// AlertDialog asks to confirm one consequential action (04b). The scrim and Esc do not close it: the person
/// picks cancel or confirm. A destructive confirm uses the danger button and focus starts on cancel.
/// <code>if (await alert.ConfirmAsync(deleteButton, ct)) Delete();</code>
/// </summary>
public class AlertDialog : Dialog
{
    public static readonly BindableProperty CancelTextProperty = Prop<AlertDialog, string>(nameof(CancelText), "Cancel");
    public static readonly BindableProperty ConfirmTextProperty = Prop<AlertDialog, string>(nameof(ConfirmText), "Confirm");
    public static readonly BindableProperty IsDestructiveProperty = Prop<AlertDialog, bool>(nameof(IsDestructive), false);

    /// <summary>The cancel verb.</summary>
    public string CancelText { get => (string)GetValue(CancelTextProperty); set => SetValue(CancelTextProperty, value); }
    /// <summary>The confirm verb, naming the action: DELETE, PUBLISH.</summary>
    public string ConfirmText { get => (string)GetValue(ConfirmTextProperty); set => SetValue(ConfirmTextProperty, value); }
    /// <summary>Confirm in the danger variant; keyboard focus starts on cancel.</summary>
    public bool IsDestructive { get => (bool)GetValue(IsDestructiveProperty); set => SetValue(IsDestructiveProperty, value); }

    readonly Button _cancel = new() { Variant = ButtonVariant.Secondary };
    readonly Button _confirm = new() { Variant = ButtonVariant.Primary };

    public AlertDialog()
    {
        IsDismissible = false;
        _cancel.Clicked += (_, _) => Close(false);
        _confirm.Clicked += (_, _) => Close(true);
        Actions = [_cancel, _confirm];
        // Role alertdialog has no MAUI form: the title and data line are announced when it opens.
        Opened += (_, _) => SemanticScreenReader.Default.Announce(string.Join(", ", new[] { Title, Meta }.Where(s => !string.IsNullOrEmpty(s))));
    }

    /// <summary>Opens the alert; true when the person confirmed.</summary>
    public async Task<bool> ConfirmAsync(Element? owner = null, CancellationToken cancellationToken = default) =>
        await ShowAsync<bool>(owner, cancellationToken);

    protected override View? InitialFocus() => IsDestructive ? _cancel : _confirm;

    protected override void Restyle()
    {
        _cancel.Text = CancelText;
        _confirm.Text = ConfirmText;
        _confirm.Variant = IsDestructive ? ButtonVariant.Danger : ButtonVariant.Primary;
        base.Restyle();
    }
}
