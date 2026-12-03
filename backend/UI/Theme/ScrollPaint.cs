using System.Runtime.InteropServices;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Clean scrolling for skinned pages that scroll (Reports, and any other AutoScroll panel).
/// Windows scrolls a panel by copying the pixels already on screen and asking the uncovered strip and the
/// moved cards to repaint later. Here the cards' shadows and faces are painted from the window behind, so
/// for a moment the copied picture and the late repaints disagree: cards showed twice or cut in half while
/// the wheel turned (Angga, 2026-12-01; measured with the probe's NTA_UI_SCROLL check). Each scroll step
/// now happens with drawing switched off, then everything in view is repainted at once.
/// </summary>
internal sealed class ScrollPaint : NativeWindow
{
    private const int WM_SETREDRAW = 0x000B, WM_HSCROLL = 0x0114, WM_VSCROLL = 0x0115, WM_MOUSEWHEEL = 0x020A, WM_MOUSEHWHEEL = 0x020E;
    private const uint RDW_INVALIDATE = 0x1, RDW_ERASE = 0x4, RDW_ALLCHILDREN = 0x80, RDW_UPDATENOW = 0x100, RDW_FRAME = 0x400;

    [DllImport("user32.dll")] private static extern IntPtr SendMessage(IntPtr hwnd, int msg, IntPtr w, IntPtr l);
    [DllImport("user32.dll")] private static extern bool RedrawWindow(IntPtr hwnd, IntPtr rect, IntPtr region, uint flags);

    private readonly ScrollableControl _panel;
    private int _depth;

    private ScrollPaint(ScrollableControl panel)
    {
        _panel = panel;
        if (panel.IsHandleCreated) AssignHandle(panel.Handle);
        panel.HandleCreated += (_, _) => AssignHandle(panel.Handle);
        panel.HandleDestroyed += (_, _) => ReleaseHandle();
    }

    /// <summary>Gives a scrolling panel clean scroll steps (once per panel).</summary>
    public static void Attach(ScrollableControl panel)
    {
        var st = Skin.State(panel);
        if (st.ScrollPaint) return;
        st.ScrollPaint = true;
        _ = new ScrollPaint(panel);
    }

    protected override void WndProc(ref Message m)
    {
        if (m.Msg is not (WM_MOUSEWHEEL or WM_MOUSEHWHEEL or WM_VSCROLL or WM_HSCROLL) || _depth > 0 || !_panel.Visible)
        {
            base.WndProc(ref m);
            return;
        }
        var before = _panel.AutoScrollPosition;
        _depth++;
        SendMessage(Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
        try
        {
            base.WndProc(ref m);
        }
        finally
        {
            SendMessage(Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
            _depth--;
            // Nothing moved (the end of the page): only the scroll bar may need its frame back.
            var flags = RDW_INVALIDATE | RDW_FRAME | RDW_UPDATENOW;
            if (_panel.AutoScrollPosition != before) flags |= RDW_ERASE | RDW_ALLCHILDREN;
            RedrawWindow(Handle, IntPtr.Zero, IntPtr.Zero, flags);
        }
    }
}
