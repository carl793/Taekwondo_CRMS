using NTA.APPLICATION.Common;

namespace NTA_CRMS.UI;

/// <summary>
/// Look-and-feel shared by every screen (palette taken from the HTML mock's style.css),
/// plus small helpers for binding dropdowns, reading pickers and showing service results.
/// </summary>
internal static class UiKit
{
    public static readonly Color Sidebar = ColorTranslator.FromHtml("#152a31");
    public static readonly Color SidebarHover = ColorTranslator.FromHtml("#27434c");
    public static readonly Color SidebarText = ColorTranslator.FromHtml("#dce5e7");
    public static readonly Color SidebarCaption = ColorTranslator.FromHtml("#94abb1");
    public static readonly Color Accent = ColorTranslator.FromHtml("#f0b44d");
    public static readonly Color Brand = ColorTranslator.FromHtml("#176d61");
    public static readonly Color BrandDark = ColorTranslator.FromHtml("#0d4f46");
    public static readonly Color BrandPale = ColorTranslator.FromHtml("#e3f1ee");
    public static readonly Color Canvas = ColorTranslator.FromHtml("#f4f6f6");
    public static readonly Color Ink = ColorTranslator.FromHtml("#152128");
    public static readonly Color Muted = ColorTranslator.FromHtml("#627078");
    public static readonly Color Line = ColorTranslator.FromHtml("#d9e0e3");
    public static readonly Color Danger = ColorTranslator.FromHtml("#b53b43");
    public static readonly Color DangerPale = ColorTranslator.FromHtml("#fbecee");
    public static readonly Color Warning = ColorTranslator.FromHtml("#9a6513");
    public static readonly Color WarningPale = ColorTranslator.FromHtml("#fff4df");
    public static readonly Color Info = ColorTranslator.FromHtml("#246c98");
    public static readonly Color InfoPale = ColorTranslator.FromHtml("#e9f4fa");

    // ---- Buttons ---------------------------------------------------------------------

    public static void Primary(params Button[] buttons) => StyleButtons(buttons, Brand, Color.White, Brand);
    public static void Secondary(params Button[] buttons) => StyleButtons(buttons, Color.White, Ink, Line);
    public static void DangerButton(params Button[] buttons) => StyleButtons(buttons, Color.White, Danger, Danger);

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
                LinkColor = Brand,
                ActiveLinkColor = BrandDark,
                VisitedLinkColor = Brand,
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
