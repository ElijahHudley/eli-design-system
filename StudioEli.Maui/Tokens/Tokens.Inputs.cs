// Depends on: nothing beyond the foundation.
namespace StudioEli;

public static partial class Tokens
{
    /// <summary>
    /// Trait tokens: how one control serves the three families without branching on product.
    /// Source: STUDIO ELI/shared/02-UNIFIED-TOKENS.md, "Trait tokens" table. Not emitted by tools/gen_tokens.py.
    /// </summary>
    public static class Trait
    {
        /// <summary>selected-bg: ink in Paper, Midnight and Neutral; accent in Extremo. Chip, Segmented, calendar day.</summary>
        public static string SelectedBg(Palette p) => p.IsExtremo ? Key.Accent : Key.Ink;

        /// <summary>selected-fg: bg in Paper, Midnight and Neutral; on-accent in Extremo.</summary>
        public static string SelectedFg(Palette p) => p.IsExtremo ? Key.OnAccent : Key.Bg;

        /// <summary>focus-ring-width: 2 in Paper, Midnight and Neutral; 1 in Extremo.</summary>
        public static double FocusRingWidth(Palette p) => p.IsExtremo ? 1 : 2;

        /// <summary>focus-ring-offset: 1 in Paper, Midnight and Neutral; 2 in Extremo.</summary>
        public static double FocusRingOffset(Palette p) => p.IsExtremo ? 2 : 1;

        /// <summary>
        /// Border of an invalid control: status-error-text in Extremo, status-error elsewhere.
        /// Source: shared/07-FORMS.md, "Visual rules", Error state.
        /// </summary>
        public static string ErrorBorder(Palette p) => p.IsExtremo ? Key.StatusErrorText : Key.StatusError;

        /// <summary>The field label above a control: Label (Mono 11, ink-muted) or the Extremo ExLabel (Mono 700 10, ink-faint).</summary>
        public static TextStyle FieldLabel(Palette p) => p.IsExtremo ? Text.ExLabel : Text.Label;

        /// <summary>Colour of the field label: ink-muted, ink-faint in Extremo (C-04).</summary>
        public static string FieldLabelInk(Palette p) => p.IsExtremo ? Key.InkFaint : Key.InkMuted;

        /// <summary>ease-default: ease-snap in Paper, Midnight and Neutral; ease-standard in Extremo.</summary>
        public static Easing EaseDefault(Palette p) => p.IsExtremo ? Ease.Standard : Ease.Snap;

        /// <summary>dur-state: 200 ms in every family.</summary>
        public const int DurState = 200;

        /// <summary>Square slider knob in Extremo: 9 x 9 (C-05, trait slider-knob-w / -h).</summary>
        public const double SliderKnobExtremo = 9;
        /// <summary>Rows a listbox popover shows before it scrolls. The handoff gives no listbox height
        /// (shared/04 Combobox, maui/04 Dropdown); 8 rows is our choice, matching a common native select.</summary>
        public const int ListboxRows = 8;
    }

    /// <summary>
    /// Container side padding per breakpoint. Source: shared/03-COMPONENT-INVENTORY.md, Layout, Container
    /// ("web 80/40/18 Extremo, 40/24/16 STUDIO ELI"). 80 is not on the space scale.
    /// </summary>
    public static class Gutter
    {
        public const double ExtremoWide = 80;
        public const double ExtremoMedium = 40;
        public const double ExtremoNarrow = 18;
        public const double Wide = 40;
        public const double Medium = 24;
        public const double Narrow = 16;
        /// <summary>Content cap outside Extremo: the web max 1280–1360 (shared/02 §Scales, Breakpoints); the upper value.</summary>
        public const double Cap = 1360;
    }

    /// <summary>
    /// The two shadow tokens. Source: STUDIO ELI/tokens.json "shadow" (shadow-dialog 0 12px 32px rgba(0,0,0,.4);
    /// shadow-lift 0 4px 12px rgba(0,0,0,.4)). Extremo themes set both to none (shared/02 §Scales, Shadow).
    /// </summary>
    public static class Shadows
    {
        static readonly Color Umbra = Color.FromRgba(0, 0, 0, 255);

        /// <summary>shadow-dialog for popovers and dialogs, or null in Extremo.</summary>
        public static Shadow? Dialog(Palette p) => p.IsExtremo ? null : new Shadow
        {
            Brush = new SolidColorBrush(Umbra),
            Offset = new Point(0, 12),
            Radius = 16,
            Opacity = .4f,
        };

        /// <summary>shadow-lift for a lifted drag item, or null in Extremo.</summary>
        public static Shadow? Lift(Palette p) => p.IsExtremo ? null : new Shadow
        {
            Brush = new SolidColorBrush(Umbra),
            Offset = new Point(0, 4),
            Radius = 6,
            Opacity = .4f,
        };
    }
}
