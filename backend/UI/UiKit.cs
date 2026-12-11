using NTA.APPLICATION.Common;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.UI;

/// <summary>
/// Look-and-feel shared by every screen, plus small helpers for binding dropdowns, reading pickers and
/// showing service results. With the neumorphic skin on (Ui:Look, default "v3"), the palette below
/// holds the skin's colours, so screens that colour a label by meaning (muted, danger...) follow the
/// skin, and the button and grid helpers hand their controls to the skin (UI/Skin). With Ui:Look
/// "classic", everything looks as it did before the overhaul.
/// </summary>
internal static class UiKit
{
    public static Color Sidebar => Pick("#152a31", l => l.Ink);
    public static Color SidebarHover => Pick("#27434c", l => l.Floor);
    public static Color SidebarText => Pick("#dce5e7", l => l.Ink);
    public static Color SidebarCaption => Pick("#94abb1", l => l.Ink2);
    public static Color Accent => Pick("#f0b44d", l => l.Clay);
    public static Color Brand => Pick("#176d61", l => l.Sage);
    public static Color BrandDark => Pick("#0d4f46", l => l.Eyebrow);
    public static Color BrandPale => Pick("#e3f1ee", l => l.RowSelMid);
    public static Color Canvas => Pick("#f4f6f6", l => l.Surface);
    public static Color Ink => Pick("#152128", l => l.Ink);
    public static Color Muted => Pick("#627078", l => l.Ink2);
    public static Color Line => Pick("#d9e0e3", l => l.Rule);
    public static Color Danger => Pick("#b53b43", l => l.ClayInk);
    public static Color DangerPale => Pick("#fbecee", l => Solid(l, l.WarnBg));
    public static Color Warning => Pick("#9a6513", l => l.ClayInk);
    public static Color WarningPale => Pick("#fff4df", l => Solid(l, l.WarnBg));
    public static Color Info => Pick("#246c98", l => l.Eyebrow);
    public static Color InfoPale => Pick("#e9f4fa", l => Solid(l, l.ChipBg));
    /// <summary>Cards and lists (white in the classic look, the warm surface in the skin).</summary>
    public static Color Paper => Pick("#ffffff", l => l.Surface);

    private static Color Pick(string classic, Func<Look, Color> skinned) =>
        Look.Current.Skinned ? skinned(Look.Current) : ColorTranslator.FromHtml(classic);

    /// <summary>A tint that is see-through in the earlier looks falls back to the surface (BackColor can't always be transparent).</summary>
    private static Color Solid(Look l, Color c) => c.A == 0 ? l.Surface : c;

    // ---- Buttons ---------------------------------------------------------------------

    public static void Primary(params Button[] buttons) => Style(buttons, Role.Primary, Brand, Color.White, Brand);
    public static void Secondary(params Button[] buttons) => Style(buttons, Role.Button, Color.White, Ink, Line);
    public static void DangerButton(params Button[] buttons) => Style(buttons, Role.Danger, Color.White, Danger, Danger);

    private static void Style(Button[] buttons, Role role, Color back, Color fore, Color border)
    {
        if (Skin.On)
        {
            foreach (var b in buttons) Skin.SetRole(b, role);
            return;
        }
        StyleButtons(buttons, back, fore, border);
    }

    private static void StyleButtons(Button[] buttons, Color back, Color fore, Color border)
    {
        foreach (var b in buttons)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = back;
            b.ForeColor = fore;
            b.FlatAppearance.BorderColor = border;
            b.Cursor = Cursors.Hand;
            b.UseVisualStyleBackColor = false;
        }
    }

    // ---- Status badges -----------------------------------------------------------------

    /// <summary>Same good / bad / warn / info grouping the mock's badge() used.</summary>
    public static (Color Back, Color Fore) Tone(string? value)
    {
        var v = (value ?? "").ToLowerInvariant().Replace(" ", "").Replace("-", "");
        if (v.StartsWith("overdue")) return (DangerPale, Danger);
        if (v.StartsWith("scheduled·")) return (InfoPale, Info);
        return v switch
        {
            "active" or "allowed" or "paid" or "resolved" or "sent" or "approved" or "attended" or "trialattended" or "converted"
                => (BrandPale, BrandDark),
            "expired" or "denied" or "void" or "lost" or "dismissed" or "discarded" or "noshow" or "cancelled" or "suspended" or "complaint"
                => (DangerPale, Danger),
            "pending" or "draftpendingreview" or "unpaid" or "underreview" or "new" or "followup" or "scheduled" or "suggestion"
                => (WarningPale, Warning),
            "contacted" or "rescheduled" or "compliment" => (InfoPale, Info),
            _ => (Color.Empty, Color.Empty)
        };
    }

    // ---- Grids -------------------------------------------------------------------------

    public static void StyleGrid(DataGridView grid)
    {
        grid.ReadOnly = true;
        grid.AllowUserToAddRows = false;
        grid.AllowUserToDeleteRows = false;
        grid.AllowUserToResizeRows = false;
        grid.MultiSelect = false;
        grid.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
        grid.RowHeadersVisible = false;
        grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
        if (Skin.On)
        {
            GridSkin.Apply(grid);
            return;
        }
        grid.BackgroundColor = Color.White;
        grid.BorderStyle = BorderStyle.FixedSingle;
        grid.GridColor = Line;
        grid.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
        grid.EnableHeadersVisualStyles = false;
        grid.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
        grid.ColumnHeadersHeight = 32;
        grid.ColumnHeadersDefaultCellStyle.BackColor = Canvas;
        grid.ColumnHeadersDefaultCellStyle.ForeColor = Muted;
        // The header of the current cell's column must not turn into a dark "selected" block.
        grid.ColumnHeadersDefaultCellStyle.SelectionBackColor = Canvas;
        grid.ColumnHeadersDefaultCellStyle.SelectionForeColor = Muted;
        grid.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
        grid.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.Single;
        grid.RowTemplate.Height = 30;
        grid.DefaultCellStyle.SelectionBackColor = BrandPale;
        grid.DefaultCellStyle.SelectionForeColor = Ink;
        grid.DefaultCellStyle.ForeColor = Ink;
        // Statuses are plain text (no coloured cells): colour is kept for buttons and dashboard cards.
    }

    /// <summary>
    /// The version 3 tables show what staff decide with: only these columns, in this order, with these
    /// headers and widths (fill weights). Every other bound column is hidden (its data stays on the row
    /// for the screen's own use). Call after each bind: generated columns are re-created then.
    /// </summary>
    public static void Columns(DataGridView grid, params (string Property, string Header, float Weight)[] columns)
    {
        var shown = new HashSet<DataGridViewColumn>();
        var index = 0;
        foreach (var (property, header, weight) in columns)
        {
            var column = grid.Columns.Cast<DataGridViewColumn>().FirstOrDefault(c => c.DataPropertyName == property || c.Name == property);
            if (column is null) continue;
            column.Visible = true;
            column.HeaderText = header;
            column.FillWeight = weight;
            column.DisplayIndex = Math.Min(index++, grid.Columns.Count - 1);
            shown.Add(column);
        }
        foreach (DataGridViewColumn column in grid.Columns)
            if (!shown.Contains(column) && column.DataPropertyName.Length > 0) column.Visible = false;
    }

    /// <summary>
    /// Dates written "MMM d, yyyy" in these columns, alone or inside a sentence ("Nov 30, 2026 (today)",
    /// "Paolo Reyes, Nov 23, 2026"), read "Nov 30" when they fall in this year, so the narrow version 3
    /// columns fit them; other years keep the year.
    /// </summary>
    public static void ShortDates(DataGridView grid, params string[] properties)
    {
        var names = new HashSet<string>(properties);
        grid.CellFormatting += (_, e) =>
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0 || !names.Contains(grid.Columns[e.ColumnIndex].DataPropertyName) || e.Value is not string { Length: > 0 } text) return;
            var shorter = ShortDate(text);
            if (shorter == text) return;
            e.Value = shorter;
            e.FormattingApplied = true;
        };
    }

    private static readonly System.Text.RegularExpressions.Regex DateInText =
        new(@"\b(Jan|Feb|Mar|Apr|May|Jun|Jul|Aug|Sep|Oct|Nov|Dec) (\d{1,2}), (\d{4})\b", System.Text.RegularExpressions.RegexOptions.Compiled);

    /// <summary>"Nov 30, 2026" → "Nov 30" in this year's dates, wherever they are in the text.</summary>
    public static string ShortDate(string text) =>
        DateInText.Replace(text, m => int.Parse(m.Groups[3].Value) == DateTime.Today.Year ? $"{m.Groups[1].Value} {m.Groups[2].Value}" : m.Value);

    public static T? SelectedRow<T>(DataGridView grid) where T : class => grid.CurrentRow?.DataBoundItem as T;

    public static T? RowAt<T>(DataGridView grid, int rowIndex) where T : class =>
        rowIndex >= 0 && rowIndex < grid.Rows.Count ? grid.Rows[rowIndex].DataBoundItem as T : null;

    /// <summary>
    /// Per-row action link (e.g. "View/Edit", "Convert"), like the mock's Actions column.
    /// The text per row is supplied in CellFormatting so it can differ (or be blank) per row.
    /// Call after every DataSource change: it keeps the action columns last.
    /// </summary>
    public static DataGridViewLinkColumn ActionColumn(DataGridView grid, string name, string header, int width)
    {
        if (grid.Columns[name] is not DataGridViewLinkColumn col)
        {
            col = new DataGridViewLinkColumn
            {
                Name = name,
                HeaderText = header,
                LinkColor = Skin.On ? Look.Current.Eyebrow : Brand,
                ActiveLinkColor = Skin.On ? Look.Current.Ink : BrandDark,
                VisitedLinkColor = Skin.On ? Look.Current.Eyebrow : Brand,
                TrackVisitedState = false,
                LinkBehavior = LinkBehavior.HoverUnderline,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Width = width,
                SortMode = DataGridViewColumnSortMode.NotSortable
            };
            col.DefaultCellStyle.Font = new Font("Segoe UI", 9F, FontStyle.Bold);
            grid.Columns.Add(col);
        }
        col.DisplayIndex = grid.Columns.Count - 1;
        return col;
    }

    /// <summary>Clickable count / status badge: plain grey chip (statuses are not colour-coded).</summary>
    public static Label Badge(string text, string toneKey, EventHandler? onClick = null)
    {
        if (Skin.On)
        {
            var chip = new Label
            {
                AutoSize = true,
                Text = text,
                Padding = new Padding(10, 4, 10, 4),
                Margin = new Padding(0, 3, 8, 3),
                Font = SkinFonts.Records(8.25f, bold: true),
                Cursor = onClick is null ? Cursors.Default : Cursors.Hand
            };
            Skin.SetRole(chip, Role.Chip);
            if (onClick is not null) chip.Click += onClick;
            return chip;
        }
        var badge = new Label
        {
            AutoSize = true,
            Text = text,
            Padding = new Padding(8, 3, 8, 3),
            Margin = new Padding(0, 3, 8, 3),
            BackColor = Canvas,
            ForeColor = Ink,
            BorderStyle = BorderStyle.FixedSingle,
            Font = new Font("Segoe UI", 8.25F, FontStyle.Bold),
            Cursor = onClick is null ? Cursors.Default : Cursors.Hand
        };
        if (onClick is not null) badge.Click += onClick;
        return badge;
    }

    // ---- Dropdowns ---------------------------------------------------------------------

    public static void Bind(ComboBox combo, IEnumerable<ListOption> options, object? selected = null)
    {
        combo.BeginUpdate();
        combo.Items.Clear();
        if (combo.Tag is string prompt && combo.DropDownStyle == ComboBoxStyle.DropDownList)
            combo.Items.Add(new ListOption(null, $"— {prompt} —"));
        foreach (var o in options) combo.Items.Add(o);
        combo.EndUpdate();
        Select(combo, selected);
        if (!WideLists.TryGetValue(combo, out _))
        {
            WideLists.Add(combo, WideLists);
            combo.DropDown += (_, _) => WidenList(combo);
        }
    }

    /// <summary>The boxes whose open list already widens itself (held weakly: a closed dialog's boxes go with it).</summary>
    private static readonly System.Runtime.CompilerServices.ConditionalWeakTable<ComboBox, object> WideLists = new();

    /// <summary>
    /// The open list is as wide as its longest item (up to 640 px), so no choice is cut (2026-12-07: an open
    /// charge, "Promotion test: December promotion test — ₱850.00 (due Dec 15, 2026)", ended in "De…").
    /// Measured when the list opens, with the font the skin gave the box.
    /// </summary>
    private static void WidenList(ComboBox combo)
    {
        if (combo.IsDisposed) return;
        var widest = 0;
        foreach (var item in combo.Items)
            widest = Math.Max(widest, TextRenderer.MeasureText(combo.GetItemText(item), combo.Font).Width);
        var scroll = combo.Items.Count > combo.MaxDropDownItems ? SystemInformation.VerticalScrollBarWidth : 0;
        combo.DropDownWidth = Math.Clamp(widest + scroll + Theme.Skin.Px(combo, 12), combo.Width, Theme.Skin.Px(combo, 640));
    }

    // ---- Layout --------------------------------------------------------------------------

    /// <summary>
    /// A label sharing a row with buttons on its right (a list's totals beside its actions): it ends just
    /// before the first visible one, whatever the window's width and whichever buttons show. Its designer width
    /// held only on the designer's own panel width; on a 1366 x 768 screen the Payments totals ran under
    /// "Void charge" (2026-12-07).
    /// </summary>
    public static void EndBefore(Control label, params Control[] right)
    {
        void Fit()
        {
            if (label.Parent is not { } parent) return;
            var edge = right.Where(c => c.Visible && c.Parent == parent).Select(c => c.Left).DefaultIfEmpty(parent.ClientSize.Width).Min();
            label.Width = Math.Max(0, edge - Theme.Skin.Px(label, 8) - label.Left);
        }
        if (label.Parent is { } holder) holder.Layout += (_, _) => Fit();
        foreach (var c in right)
        {
            c.VisibleChanged += (_, _) => Fit();
            c.LocationChanged += (_, _) => Fit();
        }
        Fit();
    }

    /// <summary>
    /// A dialog's question that takes the lines it needs (a void or refund question names the charge, the athlete
    /// and what voiding does): once the skin has given the form its fonts, the prompt grows, everything under it
    /// moves down by as much, and so does the window's bottom (2026-12-07: the Void charge question lost its last
    /// three lines). Call after <c>Skin.Attach</c>, so the measuring runs after the skin's own Load step.
    /// </summary>
    public static void FitPrompt(Form form, Label prompt)
    {
        form.Load += (_, _) =>
        {
            var need = prompt.GetPreferredSize(new Size(prompt.Width, 0)).Height + Theme.Skin.Px(prompt, 2);
            var grow = need - prompt.Height;
            if (grow <= 0) return;
            var below = form.Controls.Cast<Control>().Where(c => c != prompt && c.Top >= prompt.Bottom - 2).ToDictionary(c => c, c => c.Bounds);
            form.ClientSize = new Size(form.ClientSize.Width, form.ClientSize.Height + grow);
            foreach (var (c, bounds) in below) c.Bounds = new Rectangle(bounds.X, bounds.Y + grow, bounds.Width, bounds.Height);   // whatever their anchors did
            prompt.Height = need;
        };
    }

    /// <summary>
    /// A text that may need a second line (an event's date, place, organiser and deadline): <paramref name="holder"/>
    /// grows or shrinks so the label docked in it shows all of it, at any window width (2026-12-07: on a
    /// 1366 x 768 screen the tournament line was cut in half).
    /// </summary>
    public static void GrowToFit(Label label, Control holder, int minHeight)
    {
        var busy = false;
        void Fit()
        {
            if (busy || label.Width <= 0) return;
            busy = true;
            try
            {
                var need = Math.Max(minHeight, label.GetPreferredSize(new Size(label.Width, 0)).Height);
                if (need != label.Height) holder.Height += need - label.Height;
            }
            finally { busy = false; }
        }
        label.TextChanged += (_, _) => Fit();
        label.FontChanged += (_, _) => Fit();
        holder.SizeChanged += (_, _) => Fit();
        Fit();
    }

    public static void Select(ComboBox combo, object? value)
    {
        foreach (var item in combo.Items)
        {
            if (item is ListOption o && Equals(o.Value, value))
            {
                combo.SelectedItem = item;
                return;
            }
        }
        combo.SelectedIndex = -1;
        if (combo.DropDownStyle != ComboBoxStyle.DropDownList) combo.Text = "";
    }

    /// <summary>For type-to-search combos: accepts a picked item OR exactly-typed text.</summary>
    public static ListOption? Selected(ComboBox combo)
    {
        if (combo.SelectedItem is ListOption picked) return picked;
        var typed = combo.Text.Trim();
        // Exactly one match, or nothing: two people can share a name, and guessing would pick the wrong one.
        var matches = combo.Items.OfType<ListOption>().Where(o => string.Equals(o.Label, typed, StringComparison.OrdinalIgnoreCase)).Take(2).ToList();
        return matches.Count == 1 ? matches[0] : null;
    }

    public static Guid? SelectedGuid(ComboBox combo) => Selected(combo)?.Value as Guid?;
    public static string? SelectedCode(ComboBox combo) => Selected(combo)?.Value as string;

    /// <summary>
    /// Hint shown while nothing is chosen. Call BEFORE Bind.
    ///  • Fixed lists (DropDownList): Bind adds a first "— text —" item whose value is null, so it
    ///    reads as "nothing selected" and required-field validation still applies.
    ///  • Type-to-search boxes (DropDown): native grey cue text in the edit box.
    /// </summary>
    public static void Prompt(ComboBox combo, string text)
    {
        combo.Tag = text;
        if (combo.DropDownStyle == ComboBoxStyle.DropDownList) return;
        void SetCue() => SendMessage(combo.Handle, CbSetCueBanner, IntPtr.Zero, text);
        if (combo.IsHandleCreated) SetCue();
        else combo.HandleCreated += (_, _) => SetCue();
    }

    private const int CbSetCueBanner = 0x1703;

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);

    public static void MakeSearchable(ComboBox combo)
    {
        combo.DropDownStyle = ComboBoxStyle.DropDown;
        combo.AutoCompleteMode = AutoCompleteMode.SuggestAppend;
        combo.AutoCompleteSource = AutoCompleteSource.ListItems;
    }

    // ---- Dates -------------------------------------------------------------------------

    public static DateOnly ToDateOnly(DateTimePicker picker) => DateOnly.FromDateTime(picker.Value);
    public static DateOnly? CheckedDate(DateTimePicker picker) => picker.Checked ? DateOnly.FromDateTime(picker.Value) : null;
    public static void SetDate(DateTimePicker picker, DateOnly date) => picker.Value = date.ToDateTime(TimeOnly.MinValue);

    /// <summary>Combines a date picker and a time picker (local time).</summary>
    public static DateTime Combine(DateTimePicker datePicker, DateTimePicker timePicker) =>
        datePicker.Value.Date.Add(new TimeSpan(timePicker.Value.Hour, timePicker.Value.Minute, 0));

    // ---- Messages ----------------------------------------------------------------------

    /// <summary>Shows the service's validation / permission errors. Returns true on success.</summary>
    public static bool Check(IWin32Window? owner, OperationResult result, string title = "Please check the form")
    {
        if (result.Succeeded) return true;
        MessageBox.Show(owner, result.ErrorText, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
        return false;
    }

    public static void ShowInfo(IWin32Window? owner, string message, string title = "NTA Athlete CRMS") =>
        MessageBox.Show(owner, message, title, MessageBoxButtons.OK, MessageBoxIcon.Information);

    public static bool Confirm(IWin32Window? owner, string message, string title = "Please confirm") =>
        MessageBox.Show(owner, message, title, MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes;
}
