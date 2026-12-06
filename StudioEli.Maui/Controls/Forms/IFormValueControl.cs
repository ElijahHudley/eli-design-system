// Depends on: nothing beyond the foundation.
namespace StudioEli;

/// <summary>
/// The field contract (shared/07-FORMS.md, maui/11-FORMS.md): every value control a Form can hold implements it,
/// so FormField can read, reset, validate and focus any input without knowing its type.
/// </summary>
public interface IFormValueControl
{
    /// <summary>The value as the form submits it. Setting it is how Form.Reset restores defaults.</summary>
    object? FormValue { get; set; }

    /// <summary>Shows or clears the invalid state on the control itself (border). The FormField draws the error line.</summary>
    bool IsInvalid { get; set; }

    /// <summary>Moves focus into the control. Returns false when the platform cannot.</summary>
    bool FocusControl();

    /// <summary>The person changed the value.</summary>
    event EventHandler? FormValueChanged;

    /// <summary>Focus left the control: the field counts as touched.</summary>
    event EventHandler? FormBlurred;
}
