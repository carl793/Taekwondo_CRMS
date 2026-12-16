using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Catalog (Admin, Main branch only): the club-wide lists, one at a time
/// (picked on the left). Entries are added and edited; plans, promos, fees and inquiry reasons are
/// switched off instead of deleted; belts and categories are edited only. Other branches receive
/// the catalog when they sync. Version 3: the lists are a carved section menu (the open one carved in
/// sage, like the sidebar), and each list's explanation is in the "How this page works" card.
/// </summary>
public partial class CatalogTab : DataTabBase
{
    private readonly AppServices _services;
    private readonly bool _canWrite;
    private string _kind = CatalogKinds.Plans;

    internal CatalogTab(AppServices services)
    {
        _services = services;
        _canWrite = services.Session.CanWrite(Features.Catalog);
        InitializeComponent();
        UiKit.StyleGrid(grid);
        UiKit.Primary(btnAdd);
        UiKit.Secondary(btnEdit, btnToggle);
        lblKind.ForeColor = UiKit.Ink;
        lstKinds.BackColor = UiKit.Paper;
        if (Skin.On) Skin.SetRole(lblKinds, Role.Eyebrow);
        foreach (var kind in services.Catalog.Kinds) lstKinds.Items.Add(new ListOption(kind, CatalogKinds.Label(kind)));
    }

    public override string HelpText =>
        "The club-wide lists, one at a time: pick one on the left. Entries are added and edited; plans, promos, fees and inquiry reasons " +
        "are switched off instead of deleted (records that use them keep them), and belts and categories are edited only. Other branches " +
        "receive the catalog when they sync.";

    /// <summary>What the open list is for.</summary>
    public override string? HelpNote => Hint(_kind) is { Length: > 0 } hint ? hint : null;

    protected override void InitializeFilters() => lstKinds.SelectedIndex = 0;

    private void lstKinds_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (lstKinds.SelectedItem is not ListOption { Value: string kind }) return;
        _kind = kind;
        lblKind.Text = CatalogKinds.Label(kind);
        OnHelpChanged();
        btnAdd.Visible = CatalogKinds.CanAdd(kind);
        btnToggle.Visible = CatalogKinds.CanDeactivate(kind);
        btnAdd.Text = "Add " + Singular(kind);
        lstKinds.Invalidate();
        if (!Loading) RefreshData();
    }

    public override void RefreshData()
    {
        var kind = _kind;
        LoadAsync(() => _services.Catalog.List(kind), rows =>
        {
            if (kind != _kind) return;
            GridPager.Bind(grid, rows);
            var (h1, h2) = Headers(kind);
            if (grid.Columns[nameof(CatalogRow.Detail1)] is { } c1) c1.HeaderText = h1;
            if (grid.Columns[nameof(CatalogRow.Detail2)] is { } c2) c2.HeaderText = h2;
            if (grid.Columns[nameof(CatalogRow.Detail1)] is { } wide) wide.FillWeight = kind == CatalogKinds.RiskRules ? 220 : kind == CatalogKinds.BeltRanks ? 190 : 100;
            if (grid.Columns[nameof(CatalogRow.Status)] is { } st) st.Visible = CatalogKinds.CanDeactivate(kind);
            var inactive = rows.Count(r => !r.IsActive);
            lblCount.Text = $"{rows.Count} entr{(rows.Count == 1 ? "y" : "ies")}" + (inactive > 0 ? $" · {inactive} switched off" : "");
            UpdateButtons();
        });
    }

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => AfterGrid(UpdateButtons);   // after the table's own change

    private void UpdateButtons()
    {
        var row = UiKit.SelectedRow<CatalogRow>(grid);
        btnAdd.Enabled = _canWrite;
        btnEdit.Enabled = _canWrite && row is not null;
        btnToggle.Enabled = _canWrite && row is not null && !(row.IsProtected && _kind == CatalogKinds.InquiryReasons);
        btnToggle.Text = row is { IsActive: false } ? "Switch on" : "Switch off";
    }

    private void grid_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
    {
        if (_canWrite && UiKit.RowAt<CatalogRow>(grid, e.RowIndex) is { } row) Edit(row.Id);
    }

    private void btnEdit_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<CatalogRow>(grid) is { } row) Edit(row.Id);
    }

    private void btnAdd_Click(object? sender, EventArgs e) => Edit(null);

    private void Edit(Guid? id)
    {
        // Promos have their own editor (QA round): kind of deal, who can use it, conditions.
        var saved = _kind == CatalogKinds.Promos
            ? OfferForm.Open(FindForm()!, _services, id)
            : CatalogItemForm.Open(FindForm()!, _services, _kind, id);
        if (saved) RefreshData();
    }

    private void btnToggle_Click(object? sender, EventArgs e)
    {
        if (UiKit.SelectedRow<CatalogRow>(grid) is not { } row) return;
        var on = !row.IsActive;
        var question = on
            ? $"Switch \"{row.Name}\" back on? Staff will be able to choose it again."
            : $"Switch \"{row.Name}\" off? Staff can no longer choose it. Records that already use it keep it, and you can switch it back on later.";
        if (!UiKit.Confirm(FindForm(), question, CatalogKinds.Label(_kind))) return;
        if (UiKit.Check(FindForm(), _services.Catalog.SetActive(_kind, row.Id, on), CatalogKinds.Label(_kind))) RefreshData();
    }

    /// <summary>The list on the left: the open list carved in sage, like the sidebar's open module.</summary>
    private void lstKinds_DrawItem(object? sender, DrawItemEventArgs e)
    {
        if (e.Index < 0) return;
        var selected = (e.State & DrawItemState.Selected) != 0;
        if (Skin.On)
        {
            var s = Skin.Scale(lstKinds);
            var look = Look.Current;
            using (var well = new SolidBrush(lstKinds.BackColor)) e.Graphics.FillRectangle(well, e.Bounds);
            var smoothing = e.Graphics.SmoothingMode;
            e.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var item = Rectangle.Inflate(e.Bounds, -Skin.Px(lstKinds, 2), -Skin.Px(lstKinds, 3));
            if (selected) Painters.Selection(e.Graphics, item, 12 * s, s);
            e.Graphics.SmoothingMode = smoothing;
            var label = lstKinds.Items[e.Index].ToString() ?? "";
            var text = new Rectangle(item.X + Skin.Px(lstKinds, 12), item.Y, item.Width - Skin.Px(lstKinds, 14), item.Height);
            const TextFormatFlags line = TextFormatFlags.VerticalCenter | TextFormatFlags.Left | TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            // No letterpress copy under the selected kind: at this size it read as a blur (2026-12-07, Painters.EmbossFrom).
            TextRenderer.DrawText(e.Graphics, label, SkinFonts.Ui(9f, selected ? UiWeight.ExtraBold : UiWeight.SemiBold), text, selected ? look.Ink : look.Ink2, line);
            return;
        }
        using var back = new SolidBrush(selected ? UiKit.BrandPale : UiKit.Paper);
        e.Graphics.FillRectangle(back, e.Bounds);
        var font = selected ? new Font(lstKinds.Font, FontStyle.Bold) : lstKinds.Font;
        TextRenderer.DrawText(e.Graphics, lstKinds.Items[e.Index].ToString(), font,
            new Rectangle(e.Bounds.X + 8, e.Bounds.Y, e.Bounds.Width - 8, e.Bounds.Height),
            selected ? UiKit.BrandDark : UiKit.Ink, TextFormatFlags.VerticalCenter | TextFormatFlags.Left);
        if (selected) font.Dispose();
    }

    private static (string, string) Headers(string kind) => kind switch
    {
        CatalogKinds.Plans => ("Price", "Duration"),
        CatalogKinds.Promos => ("Offer", "Valid dates"),
        CatalogKinds.Fees => ("Amount", "Charged for"),
        CatalogKinds.BeltRanks => ("Order", "Athletes now"),
        CatalogKinds.AgeCategories => ("Ages", "Athletes now"),
        CatalogKinds.WeightCategories => ("Weights", "Athletes now"),
        CatalogKinds.InquiryReasons => ("Position", "Note"),
        CatalogKinds.RiskRules => ("Flags an athlete when", "Note"),
        _ => ("", "")
    };

    private static string Singular(string kind) => kind switch
    {
        CatalogKinds.Plans => "plan",
        CatalogKinds.Promos => "promo",
        CatalogKinds.BeltRanks => "belt",
        CatalogKinds.AgeCategories => "category",
        CatalogKinds.WeightCategories => "category",
        CatalogKinds.InquiryReasons => "reason",
        _ => "entry"
    };

    private static string Hint(string kind) => kind switch
    {
        CatalogKinds.Plans => "Offered at registration and renewal. Switch a plan off to stop offering it; athletes already on it keep it.",
        CatalogKinds.Promos => "Offers (discounts) with their kind of deal and who can use them: everyone, or only the people a campaign sends them to. Staff apply them at registration and at the payment counter, within their dates.",
        CatalogKinds.Fees => "One fee per charge type the system bills: walk-in sessions in every plan; promotion tests and tournaments from the Standard plan. Edit an amount or switch a fee off (memberships are priced by their plan).",
        CatalogKinds.BeltRanks => "The order athletes progress through (#1 = first belt; new athletes start there). Belts are edited, not removed.",
        CatalogKinds.AgeCategories => "Assigned automatically from each athlete's birthdate. Ranges may not overlap; changing one re-classifies athletes.",
        CatalogKinds.WeightCategories => "Assigned automatically from each athlete's weight. Ranges may not overlap; changing one re-classifies athletes.",
        CatalogKinds.RiskRules => "What puts an athlete on the At-Risk & Retention list, and after how many days. Edit the days or switch a rule off; flags follow at the next sign-in or when the tab opens. (Emails have their own triggers, in Configuration.)",
        CatalogKinds.InquiryReasons => "What staff pick when recording a lead's inquiry. \"Other\" is built in and asks staff to describe the reason.",
        _ => ""
    };
}
