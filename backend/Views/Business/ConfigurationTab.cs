using NTA.APPLICATION.Models;
using NTA.DOMAIN.Licensing;
using NTA_CRMS.Dialogs;
using NTA_CRMS.UI;

namespace NTA_CRMS.Views.Business;

/// <summary>
/// Business Management → Configuration (Admin, Main branch only): the automatic emails. Each
/// row is an email with its trigger (e.g. "3 days before a membership expires"). Emails are added,
/// edited and switched on or off — never deleted. Only triggers the plan includes are offered.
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
        UiKit.Primary(btnAdd, btnEdit);
        UiKit.Secondary(btnToggle);
        lblTitle.ForeColor = UiKit.Ink;
    }

    public override void RefreshData() =>
        LoadAsync(() => (_services.Configuration.List(), _services.Configuration.ReachNote()), data =>
        {
            grid.DataSource = data.Item1;
            if (grid.Columns[nameof(AutomaticEmailItem.Trigger)] is { } t) t.FillWeight = 170;
            if (grid.Columns[nameof(AutomaticEmailItem.Subject)] is { } s) s.FillWeight = 170;
            lblReach.Text = data.Item2;
            UpdateButtons();
        });

    private void grid_CurrentCellChanged(object? sender, EventArgs e) => UpdateButtons();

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
