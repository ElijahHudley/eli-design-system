// Depends on: Controls/Overlays/Popover.cs, Controls/Overlays/OverlayHost.cs, Controls/Feedback.cs (BottomSheet)
namespace StudioEli;

/// <summary>
/// Where a picker's panel opens (prefab §3): a Popover under the field with a pointer, a BottomSheet on touch
/// below 720. The sheet is put into the OverlayHost's modal layer while open, so the page needs no extra child.
/// </summary>
sealed class PickerSurface
{
    readonly Popover _popover = new() { Placement = Placement.Bottom };
    BottomSheet? _sheet;
    OverlayHost? _host;
    bool _closing;

    public PickerSurface()
    {
        _popover.Frame.Padding = Tokens.Space.S12;
        _popover.Closed += (_, _) => Finished();
    }

    /// <summary>Raised once when the panel closes, however it was closed.</summary>
    public event EventHandler? Closed;

    public bool IsOpen { get; private set; }

    public Placement Placement
    {
        get => _popover.Placement;
        set => _popover.Placement = value;
    }

    public void Open(View anchor, View content, string title)
    {
        if (IsOpen) return;
        _host = OverlayHost.For(anchor);
        var useSheet = Platform.IsTouch && _host is not null && _host.Width < Tokens.Bp.Compact;
        IsOpen = true;
        if (useSheet)
        {
            if (_sheet is null)
            {
                _sheet = new BottomSheet();
                _sheet.Closed += (_, _) => Finished();
            }
            Detach(content);
            _sheet.Title = title;
            _sheet.Child = content;
            _host!.ShowModal(_sheet);
            _sheet.IsOpen = true;
        }
        else
        {
            Detach(content);
            _popover.Content = content;
            _popover.Anchor = anchor;
            _popover.IsOpen = true;
            if (!_popover.IsOpen) IsOpen = false;
        }
    }

    public void Close()
    {
        if (!IsOpen || _closing) return;
        if (_sheet?.IsOpen == true) _sheet.IsOpen = false;
        else if (_popover.IsOpen) _popover.IsOpen = false;
    }

    /// <summary>Re-places an open popover after its anchor moved.</summary>
    public void Reposition() => _popover.Reposition();

    void Detach(View content)
    {
        if (_popover.Content == content) _popover.Content = null;
        if (_sheet?.Child == content) _sheet.Child = null;
    }

    void Finished()
    {
        if (!IsOpen) return;
        _closing = true;
        IsOpen = false;
        if (_sheet is not null && _host is not null) _host.CloseModal(_sheet);
        _closing = false;
        Closed?.Invoke(this, EventArgs.Empty);
    }
}
