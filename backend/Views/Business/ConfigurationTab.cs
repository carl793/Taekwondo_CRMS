using NTA.APPLICATION.Models;
using NTA.DOMAIN.Licensing;
using System.Drawing.Drawing2D;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Configuration (Admin, Main branch only): the automatic emails. Each
/// row is an email with its trigger (e.g. "3 days before a membership expires"). Emails are added,
/// edited and switched on or off — never deleted. Only triggers the plan includes are offered.
/// Version 3 columns: Email · Drafted when · On/off (a switch); the subject and wording show in the editor.
/// </summary>
public partial class ConfigurationTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;

    internal ConfigurationTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Session.CanWrite(Features.Configuration);
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAdd);
        UiKit.Secondary(btnEdit, btnToggle);
        lblTitle.ForeColor = UiKit.Ink;
        grid.DataBindingComplete += (_, _) => UiKit.Columns(grid,
            (nameof(AutomaticEmailItem.Email), "Email", 34),
            (nameof(AutomaticEmailItem.Trigger), "Drafted when", 48),
            (nameof(AutomaticEmailItem.Status), "On/off", 18));
        // The switch is drawn here: the table's own text and chip painting are given an empty value.
        grid.CellFormatting += (_, e) =>
        {
            if (!Skin.On || e.RowIndex < 0 || grid.Columns[e.ColumnIndex].DataPropertyName != nameof(AutomaticEmailItem.Status)) return;
            e.Value = "";
            e.FormattingApplied = true;
        };
        grid.CellPainting += grid_CellPainting;
        GridSkin.Drawn(grid, nameof(AutomaticEmailItem.Status));   // the switch keeps its column's width
    }

    public override string HelpText =>
        "Each email has a trigger: what makes the system draft it, and when. Drafts are never sent automatically: staff review and send " +
        "each one in Leads & Inquiries → Emails.\r\n" +
        "Emails are added, edited and turned on or off, never deleted. Edit (or a double-click) opens the email with its subject and wording.";

    /// <summary>On/off as a small switch: sage and to the right when on, carved and to the left when off.</summary>
    private void grid_CellPainting(object? sender, DataGridViewCellPaintingEventArgs e)
    {
        if (!Skin.On || e.RowIndex < 0 || e.ColumnIndex < 0 || e.Graphics is null) return;
        if (grid.Columns[e.ColumnIndex].DataPropertyName != nameof(AutomaticEmailItem.Status)) return;
        if (UiKit.RowAt<AutomaticEmailItem>(grid, e.RowIndex) is not { } row) return;
        var selected = (e.State & DataGridViewElementStates.Selected) != 0;
        if (!selected) e.PaintBackground(e.CellBounds, false);
        var look = Look.Current;
        var s = Skin.Scale(grid);
        var g = e.Graphics;
        var smoothing = g.SmoothingMode;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        int width = Skin.Px(grid, 34), height = Skin.Px(grid, 18);
        var track = new Rectangle(e.CellBounds.X + e.CellStyle!.Padding.Left + GridSkin.TextLeft, e.CellBounds.Y + (e.CellBounds.Height - height) / 2, width, height);
        if (row.IsActive)
        {
            Depth.Face(g, track, height / 2f, look.ToggleA, look.ToggleB);
            Depth.Inner(g, track, height / 2f, look.PrimaryInner, s);
        }
        else
        {
            Painters.Fill(g, track, height / 2f, look.Surface);
            Depth.Inner(g, track, height / 2f, look.InsetSm, s);
        }
        var d = height - Skin.Px(grid, 4);
        var knob = new Rectangle(row.IsActive ? track.Right - d - Skin.Px(grid, 2) : track.X + Skin.Px(grid, 2), track.Y + Skin.Px(grid, 2), d, d);
        Depth.Face(g, knob, d / 2f, look.FaceA, look.FaceB);
        Depth.Inner(g, knob, d / 2f, look.BevelShades, s);
        g.SmoothingMode = smoothing;
        var text = new Rectangle(track.Right + Skin.Px(grid, 8), e.CellBounds.Y, Math.Max(0, e.CellBounds.Right - track.Right - Skin.Px(grid, 10)), e.CellBounds.Height);
        var font = selected ? SkinFonts.Records(9.25f, bold: true) : SkinFonts.Records(9.25f);
        TextRenderer.DrawText(g, row.IsActive ? "On" : "Off", font, text, row.IsActive ? look.Ink : look.Ink2,
            TextFormatFlags.Left | TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine | TextFormatFlags.NoPrefix);
        e.Handled = true;
    }

    public override void RefreshData() =>
        LoadAsync(() => (_services.Configuration.List(), _services.Configuration.ReachNote()), data =>
        {
            GridPager.Bind(grid, data.Item1);
            lblReach.Text = data.Item2;
            UpdateButtons();
        });

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void UpdateButtons()
    {
        var row = UiKit.SelectedRow<AutomaticEmailItem>(grid);
        btnAdd.Enabled = _canWrite;
        btnEdit.Enabled = btnToggle.Enabled = _canWrite && row is not null;
        btnToggle.Text = row is { IsActive: false } ? "Turn on" : "Turn off";
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (_canWrite && UiKit.RowAt<AutomaticEmailItem>(grid, e.RowIndex) is { } row) Edit(row.TemplateType);
    }

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<AutomaticEmailItem>(grid) is { } row) Edit(row.TemplateType);
    }

    private void btnAdd_Click(object? sender, EventArgs e) => Edit(null);

    private void Edit(string? templateType)
    {
        if (AutomaticEmailForm.Open(FindForm()!, _services, templateType)) RefreshData();
    }

    private void btnToggle_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<AutomaticEmailItem>(grid) is not { } row) return;
        var on = !row.IsActive;
        var question = on
            ? $"Turn \"{row.Email}\" on? From now on the system drafts it {row.Trigger.ToLowerInvariant()}."
            : $"Turn \"{row.Email}\" off? The system stops drafting it. Drafts already in Leads → Emails stay there.";
        if (!UiKit.Confirm(FindForm(), question, "Automatic email")) return;
        if (UiKit.Check(FindForm(), _services.Configuration.SetActive(row.TemplateType, on), "Automatic email")) RefreshData();
    }
}
