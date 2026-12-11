using System.Runtime.InteropServices;
using NTA.APPLICATION.Common;

namespace NTA_CRMS.UI.Theme;

/// <summary>
/// Input fields sit in carved wells (painted by the surface under them). Text boxes, number boxes and
/// lists lose their border and move a little inside their designed rectangle so the well shows around
/// them; drop-down lists paint their own box, text and chevron; date pickers keep the Windows field.
/// </summary>
internal static class Inputs
{
    private static Look L => Look.Current;

    public static void Style(Control c, SkinState st)
    {
        c.ForeColor = L.Ink;
        switch (c)
        {
            case TextBox box:
                box.BackColor = L.Surface;
                Font(box);
                if (box.Dock != DockStyle.None) Docked(box, st);
                else if (!st.WellSet) Inset(box, st, box.Multiline, () => box.BorderStyle = BorderStyle.None);
                break;
            case NumericUpDown number:
                number.BackColor = L.Surface;
                Font(number);
                if (!st.WellSet) Inset(number, st, tall: false, () => number.BorderStyle = BorderStyle.None);
                // The up/down arrows are WinForms' own child control: paint skin arrows over it.
                if (number.Controls.Cast<Control>().FirstOrDefault(x => x.GetType().Name == "UpDownButtons") is { } spin)
                    spin.Paint += (_, e) => Spin(spin, number, e.Graphics);
                break;
            case ListBox list:
                list.BackColor = L.Surface;
                Font(list);
                list.IntegralHeight = false;
                if (!st.WellSet) Inset(list, st, tall: true, () => list.BorderStyle = BorderStyle.None);
                break;
            case ComboBox combo:
                combo.FlatStyle = FlatStyle.Flat;
                combo.BackColor = L.Surface;
                Font(combo);
                if (combo.DrawMode == DrawMode.Normal)
                {
                    combo.DrawMode = DrawMode.OwnerDrawFixed;
                    combo.ItemHeight = Math.Max(combo.Font.Height + 2, Skin.Px(combo, 17));
                    combo.DrawItem += DrawItem;
                }
                st.Well = Around(combo, 3, 2);
                st.WellSet = true;
                ComboSkin.Attach(combo);
                break;
            case DateTimePicker date:
                Font(date);
                date.CalendarMonthBackground = L.Popup;
                date.CalendarTitleBackColor = L.Sage;
                date.CalendarTitleForeColor = L.OnPrimary;
                date.CalendarForeColor = L.Ink;
                st.Well = Around(date, 4, 3);
                st.WellSet = true;
                DateSkin.Attach(date);
                break;
        }
    }

    private static void Font(Control c)
    {
        if (!SkinFonts.IsSkinFont(c.Font)) c.Font = SkinFonts.Records(Math.Min(c.Font.SizeInPoints, 10f), c.Font.Bold);
    }

    private static Padding Around(Control c, int x, int y)
    {
        int px = Skin.Px(c, x), py = Skin.Px(c, y);
        return new Padding(px, py, px, py);
    }

    /// <summary>
    /// Moves the field inside its designed rectangle: the well is that rectangle grown by 3 x 2 px,
    /// and the borderless field sits in it with room for the carved edge.
    /// </summary>
    private static void Inset(Control c, SkinState st, bool tall, Action borderOff)
    {
        var original = c.Bounds;
        // A single-line field is laid out from the standard field height (23 px at 100%), whatever height the
        // text box happens to have now: some were already only as tall as their text, and their wells came out
        // thinner than the lists beside them (Angga, 2026-11-30).
        if (!tall && original.Height < Skin.Px(c, 23)) original.Height = Skin.Px(c, 23);
        var well = Rectangle.Inflate(original, Skin.Px(c, 3), Skin.Px(c, 2));
        borderOff();
        var padX = Skin.Px(c, 10);
        var lead = Icons.Exists(st.Icon) ? Skin.Px(c, 22) : 0;   // room for a search icon in the well
        Rectangle inner;
        if (tall)
        {
            inner = Rectangle.Inflate(well, -padX, -Skin.Px(c, 7));
        }
        else
        {
            // A borderless single-line field is only as tall as its text. Its preferred height says so at once;
            // its Height may still be the bordered one until Windows resizes it (then the well came out thin).
            var h = c is TextBoxBase { Multiline: false } box ? box.PreferredHeight : c.Height;
            inner = new Rectangle(well.X + padX + lead, well.Y + (well.Height - h) / 2, well.Width - 2 * padX - lead, h);
        }
        if (inner.Width < 16 || inner.Height < 8) inner = original;
        if (c.Parent is FlowLayoutPanel or TableLayoutPanel)
        {
            // A layout panel places the field: keep its footprint by turning the inset into margins.
            var m = c.Margin;
            c.Margin = new Padding(m.Left + inner.X - original.X, m.Top + inner.Y - original.Y,
                m.Right + original.Right - inner.Right, m.Bottom + original.Bottom - inner.Bottom);
            c.Size = inner.Size;
        }
        else
        {
            c.Bounds = inner;
        }
        st.Well = new Padding(inner.X - well.X, inner.Y - well.Y, well.Right - inner.Right, well.Bottom - inner.Bottom);
        st.WellSet = true;
    }

    /// <summary>A docked text box (a details pane) moves into a panel of the same size that holds its well.</summary>
    private static void Docked(TextBox box, SkinState st)
    {
        if (st.WellSet || box.Parent is not { } parent) return;
        st.WellSet = true;
        var holder = new Panel
        {
            Name = box.Name + "Well",
            Dock = box.Dock,
            Bounds = box.Bounds,
            Margin = box.Margin,
            Padding = new Padding(Skin.Px(box, 12), Skin.Px(box, 8), Skin.Px(box, 12), Skin.Px(box, 8))
        };
        var index = parent.Controls.GetChildIndex(box);
        parent.Controls.Add(holder);
        parent.Controls.SetChildIndex(holder, index);
        box.BorderStyle = BorderStyle.None;
        box.Dock = DockStyle.Fill;
        holder.Controls.Add(box);
        var edge = Skin.Px(box, 2);
        st.Well = new Padding(holder.Padding.Left - edge, holder.Padding.Top - edge, holder.Padding.Right - edge, holder.Padding.Bottom - edge);
    }

    /// <summary>Two small chevrons over the well, the half being pressed in ink.</summary>
    private static void Spin(Control spin, NumericUpDown number, Graphics g)
    {
        Skin.Backdrop(spin, g, spin.ClientRectangle);
        var half = spin.Height / 2;
        var pressed = Control.MouseButtons == MouseButtons.Left && spin.ClientRectangle.Contains(spin.PointToClient(Control.MousePosition))
            ? spin.PointToClient(Control.MousePosition).Y < half ? 1 : 2 : 0;
        var size = Math.Min(spin.Width, half + Skin.Px(spin, 4));
        Color Ink(int part) => !number.Enabled ? Painters.Unavailable : pressed == part ? L.Ink : L.Ink2;
        Icons.Draw(g, Icons.Up, new RectangleF((spin.Width - size) / 2f, half - size + Skin.Px(spin, 3), size, size), Ink(1));
        Icons.Draw(g, Icons.Down, new RectangleF((spin.Width - size) / 2f, half - Skin.Px(spin, 3), size, size), Ink(2));
    }

    /// <summary>Drop-down list items: paper list, sage highlight, Atkinson Hyperlegible.</summary>
    private static void DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ComboBox combo) return;
        var edit = (e.State & DrawItemState.ComboBoxEdit) != 0;
        var hot = (e.State & DrawItemState.Selected) != 0 && !edit;
        using (var back = new SolidBrush(edit ? L.Surface : hot ? L.RowSelMid : L.Popup))
            e.Graphics.FillRectangle(back, e.Bounds);
        if (e.Index < 0) return;
        var text = combo.GetItemText(combo.Items[e.Index]);
        var bounds = Rectangle.Inflate(e.Bounds, -Skin.Px(combo, 6), 0);
        var ink = combo.Enabled ? L.Ink : Painters.Unavailable;
        // A bold field (the payment counter's athlete) keeps its list items regular; the hot one is bold.
        var font = hot ? SkinFonts.Records(combo.Font.SizeInPoints, bold: true) : combo.Font.Bold ? SkinFonts.Records(combo.Font.SizeInPoints) : combo.Font;
        TextRenderer.DrawText(e.Graphics, text, font, bounds, ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
    }
}

/// <summary>
/// Paints a combo box's own area (its text and chevron over the well behind it) instead of the
/// Windows box. The drop-down list stays a Windows list, drawn by <see cref="Inputs"/>.
/// </summary>
internal sealed class ComboSkin : NativeWindow
{
    private const int WmPaint = 0x000F;
    private const int WmPrintClient = 0x0318;
    private const int WmMouseMove = 0x0200;
    private const int WmMouseLeave = 0x02A3;

    private readonly ComboBox _combo;
    private bool _hover;

    private ComboSkin(ComboBox combo) => _combo = combo;

    public static void Attach(ComboBox combo)
    {
        var skin = new ComboSkin(combo);
        if (combo.IsHandleCreated) skin.AssignHandle(combo.Handle);
        combo.HandleCreated += (_, _) => skin.AssignHandle(combo.Handle);
        combo.HandleDestroyed += (_, _) => skin.ReleaseHandle();
        combo.SelectedIndexChanged += (_, _) => combo.Invalidate();
        combo.TextChanged += (_, _) => combo.Invalidate();
        combo.EnabledChanged += (_, _) => combo.Invalidate();
        combo.DropDownClosed += (_, _) => combo.Invalidate();
    }

    protected override void WndProc(ref Message m)
    {
        switch (m.Msg)
        {
            case WmPaint when _combo.DropDownStyle != ComboBoxStyle.Simple:
            {
                var ps = new PaintStruct();
                var hdc = BeginPaint(m.HWnd, ref ps);
                try
                {
                    using var screen = Graphics.FromHdc(hdc);
                    using var buffer = BufferedGraphicsManager.Current.Allocate(screen, _combo.ClientRectangle);
                    Render(buffer.Graphics);
                    buffer.Render(screen);
                }
                finally
                {
                    EndPaint(m.HWnd, ref ps);
                }
                m.Result = IntPtr.Zero;
                return;
            }
            case WmPrintClient when _combo.DropDownStyle != ComboBoxStyle.Simple:
            {
                using var g = Graphics.FromHdc(m.WParam);
                Render(g);
                m.Result = IntPtr.Zero;
                return;
            }
            case WmMouseMove when !_hover:
                _hover = true;
                var track = new TrackMouseEventInfo { cbSize = Marshal.SizeOf<TrackMouseEventInfo>(), dwFlags = 0x2, hwndTrack = m.HWnd };
                TrackMouseEvent(ref track);
                _combo.Invalidate();
                break;
            case WmMouseLeave:
                _hover = false;
                _combo.Invalidate();
                break;
        }
        base.WndProc(ref m);
    }

    private void Render(Graphics g)
    {
        var look = Look.Current;
        var rect = _combo.ClientRectangle;
        Skin.Backdrop(_combo, g, rect);
        var button = Skin.Px(_combo, 24);
        var enabled = _combo.Enabled;
        if (_combo.DropDownStyle == ComboBoxStyle.DropDownList)
        {
            var text = _combo.SelectedIndex >= 0 ? _combo.GetItemText(_combo.SelectedItem) : _combo.Text;
            var ink = enabled ? look.Ink : Painters.Unavailable;   // muted but crisp (it was 2.4:1)
            if (_combo.SelectedItem is ListOption { Value: null }) ink = enabled ? look.Ink2 : ink;   // the "— choose —" prompt
            Painters.Fits(_combo, g, text ?? "", _combo.Font, rect.Width - button - Skin.Px(_combo, 8));
            TextRenderer.DrawText(g, text, _combo.Font, new Rectangle(Skin.Px(_combo, 8), 0, rect.Width - button - Skin.Px(_combo, 8), rect.Height), ink,
                TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
        var chevron = Skin.Px(_combo, 16);
        var iconInk = !enabled ? Painters.Unavailable : _hover || _combo.DroppedDown ? look.Ink : look.Ink2;
        Icons.Draw(g, Icons.Down, new RectangleF(rect.Right - button + (button - chevron) / 2f - Skin.Px(_combo, 2), (rect.Height - chevron) / 2f, chevron, chevron), iconInk);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct PaintStruct
    {
        public IntPtr hdc;
        public bool fErase;
        public int left, top, right, bottom;
        public bool fRestore;
        public bool fIncUpdate;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 32)] public byte[] rgbReserved;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct TrackMouseEventInfo
    {
        public int cbSize;
        public uint dwFlags;
        public IntPtr hwndTrack;
        public uint dwHoverTime;
    }

    [DllImport("user32.dll")] private static extern IntPtr BeginPaint(IntPtr hWnd, ref PaintStruct lpPaint);
    [DllImport("user32.dll")] private static extern bool EndPaint(IntPtr hWnd, ref PaintStruct lpPaint);
    [DllImport("user32.dll")] private static extern bool TrackMouseEvent(ref TrackMouseEventInfo lpEventTrack);
}

/// <summary>
/// Paints a date picker like the other fields (its value and a calendar icon over the well) while it is
/// not being typed in. Once it has the keyboard focus, or its calendar is open, Windows draws it, so
/// the part being edited stays highlighted. Spin buttons (time pickers) are their own window and keep
/// drawing themselves.
/// </summary>
internal sealed class DateSkin : NativeWindow
{
    private const int WmPaint = 0x000F;
    private const int WmPrintClient = 0x0318;

    private readonly DateTimePicker _date;
    private bool _open;

    private DateSkin(DateTimePicker date) => _date = date;

    public static void Attach(DateTimePicker date)
    {
        var skin = new DateSkin(date);
        if (date.IsHandleCreated) skin.AssignHandle(date.Handle);
        date.HandleCreated += (_, _) => skin.AssignHandle(date.Handle);
        date.HandleDestroyed += (_, _) => skin.ReleaseHandle();
        date.DropDown += (_, _) => { skin._open = true; date.Invalidate(); };
        date.CloseUp += (_, _) => { skin._open = false; date.Invalidate(); };
        date.ValueChanged += (_, _) => date.Invalidate();
        date.GotFocus += (_, _) => date.Invalidate();
        date.LostFocus += (_, _) => date.Invalidate();
        date.EnabledChanged += (_, _) => date.Invalidate();
    }

    /// <summary>
    /// Windows draws the field while it is typed in or its calendar is open (by day). Its field is always white, so at
    /// night the skin keeps drawing it: the value follows each key, and the focus shows as the well's sage rim.
    /// </summary>
    private bool Native => !Look.Current.Dark && (_date.Focused || _open);

    protected override void WndProc(ref Message m)
    {
        if (m.Msg == WmPaint && !Native)
        {
            var ps = new PaintStruct();
            var hdc = BeginPaint(m.HWnd, ref ps);
            try
            {
                using var screen = Graphics.FromHdc(hdc);
                using var buffer = BufferedGraphicsManager.Current.Allocate(screen, _date.ClientRectangle);
                Render(buffer.Graphics);
                buffer.Render(screen);
            }
            finally
            {
                EndPaint(m.HWnd, ref ps);
            }
            m.Result = IntPtr.Zero;
            return;
        }
        if (m.Msg == WmPrintClient && !Native)
        {
            using var g = Graphics.FromHdc(m.WParam);
            Render(g);
            m.Result = IntPtr.Zero;
            return;
        }
        base.WndProc(ref m);
    }

    private string Text()
    {
        var culture = System.Globalization.CultureInfo.CurrentCulture.DateTimeFormat;
        var format = _date.Format switch
        {
            DateTimePickerFormat.Long => culture.LongDatePattern,
            DateTimePickerFormat.Time => culture.LongTimePattern,
            DateTimePickerFormat.Custom when !string.IsNullOrEmpty(_date.CustomFormat) => _date.CustomFormat,
            _ => culture.ShortDatePattern
        };
        return _date.Value.ToString(format);
    }

    private void Render(Graphics g)
    {
        var look = Look.Current;
        var rect = _date.ClientRectangle;
        Skin.Backdrop(_date, g, rect);
        g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
        var x = Skin.Px(_date, 7);
        var active = _date.Enabled && (!_date.ShowCheckBox || _date.Checked);
        if (_date.ShowCheckBox)
        {
            var size = Skin.Px(_date, 13);
            var box = new Rectangle(Skin.Px(_date, 4), (rect.Height - size) / 2, size, size);
            var radius = 4f * Skin.Scale(_date);
            if (_date.Checked)
            {
                Depth.Face(g, box, radius, look.ToggleA, look.ToggleB);
                Icons.Draw(g, Icons.Check, RectangleF.Inflate(box, -2.5f, -2.5f), look.OnPrimary);
            }
            else
            {
                Painters.Fill(g, box, radius, look.Surface);
                Depth.Inner(g, box, radius, look.InsetSm, Skin.Scale(_date));
            }
            x = box.Right + Skin.Px(_date, 5);
        }
        var right = Skin.Px(_date, 21);
        var ink = active ? look.Ink : Painters.Unavailable;
        TextRenderer.DrawText(g, Text(), _date.Font, new Rectangle(x, 0, rect.Width - x - right, rect.Height), ink,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        if (!_date.ShowUpDown)
        {
            var icon = Skin.Px(_date, 16);
            Icons.Draw(g, Icons.Calendar, new RectangleF(rect.Right - right + (right - icon) / 2f - Skin.Px(_date, 2), (rect.Height - icon) / 2f, icon, icon),
                _date.Enabled ? look.Ink2 : Painters.Unavailable);
        }
    }

    [System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential)]
    private struct PaintStruct
    {
        public IntPtr hdc;
        public bool fErase;
        public int left, top, right, bottom;
        public bool fRestore;
        public bool fIncUpdate;
        [System.Runtime.InteropServices.MarshalAs(System.Runtime.InteropServices.UnmanagedType.ByValArray, SizeConst = 32)] public byte[] rgbReserved;
    }

    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern IntPtr BeginPaint(IntPtr hWnd, ref PaintStruct lpPaint);
    [System.Runtime.InteropServices.DllImport("user32.dll")] private static extern bool EndPaint(IntPtr hWnd, ref PaintStruct lpPaint);
}
