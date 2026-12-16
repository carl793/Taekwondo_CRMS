using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Add or edit a staff account. A new account gets its password here; an existing one is changed
/// with "Reset password…". The rules (unique email, not yourself, keep one active Admin) are
/// checked by PeopleService and shown below the form.
/// </summary>
public partial class StaffEditForm : Form
{
    private readonly AppServices _services;
    private readonly StaffFormModel _model;
    private bool _saved;

    private StaffEditForm(AppServices services, StaffFormModel model)
        : this(services, model, services.People.BranchOptions()) { }

    /// <param name="branches">The branch choices (read in the background by <see cref="Open"/>).</param>
    private StaffEditForm(AppServices services, StaffFormModel model, IEnumerable<ListOption> branches)
    {
        _services = services;
        _model = model;
        InitializeComponent();
        InputGuard.Names(txtName);   // typing guards; the service checks every rule on save
        InputGuard.Emails(txtEmail);
        Skin.Attach(this);
        UnsavedChanges.Guard(this);   // Cancel, Esc or X asks before typed changes are lost
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnCancel, btnResetPassword);
        lblError.ForeColor = UiKit.Danger;

        var isNew = model.UserId is null;
        Text = isNew ? "Add staff account" : $"Edit staff account — {model.FullName}";
        txtName.Text = model.FullName;
        txtEmail.Text = model.Email;
        UiKit.Bind(cboRole, ListOption.FromCodes([UserRoles.DeskStaff, UserRoles.Manager, UserRoles.Admin], Labels.Role), model.Role);
        UiKit.Bind(cboBranch, branches, model.BranchId);
        chkActive.Checked = model.IsActive;
        lblPassword.Visible = txtPassword.Visible = lblConfirm.Visible = txtConfirm.Visible = isNew;
        btnResetPassword.Visible = !isNew;
        if (model.IsSelf)
        {
            chkActive.Enabled = false;
            cboRole.Enabled = false;
            lblRoleHelp.Text = "This is your own account: you can't deactivate it or remove your Admin role.";
        }
        cboRole.SelectedIndexChanged += (_, _) => ShowRoleHelp();
        ShowRoleHelp();
    }

    /// <returns>True when saved (or a password was reset).</returns>
    internal static bool Open(IWin32Window owner, AppServices services, Guid? userId)
    {
        // Read in the background ("Opening..." if the database is slow), then built here.
        if (!Opening.Load(owner, () => (
                found: userId is { } id ? services.People.Get(id) : OperationResult<StaffFormModel>.Ok(services.People.New()),
                branches: services.People.BranchOptions().ToList()), out var data)) return false;
        if (!UiKit.Check(owner, data.found, "Staff account")) return false;
        using var form = new StaffEditForm(services, data.found.Value!, data.branches);
        return form.ShowDialog(owner) == DialogResult.OK || form._saved;
    }

    private void ShowRoleHelp()
    {
        if (_model.IsSelf) return;
        lblRoleHelp.Text = UiKit.SelectedCode(cboRole) switch
        {
            UserRoles.Admin => "Admin: everything, including Business Management (catalog, staff, configuration, audit logs).",
            UserRoles.Manager => "Manager: day-to-day work plus editing athlete records.",
            UserRoles.DeskStaff => "Desk Staff: leads, registration, attendance, payments and feedback.",
            _ => ""
        };
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        lblError.Text = "";
        if (_model.UserId is null && txtPassword.Text != txtConfirm.Text)
        {
            lblError.Text = "The two passwords don't match.";
            return;
        }
        _model.FullName = txtName.Text;
        _model.Email = txtEmail.Text;
        _model.Role = UiKit.SelectedCode(cboRole);
        _model.BranchId = UiKit.SelectedGuid(cboBranch);
        _model.IsActive = chkActive.Checked;
        _model.Password = txtPassword.Text;
        var result = _services.People.Save(_model);
        if (!result.Succeeded)
        {
            lblError.Text = result.ErrorText;
            return;
        }
        DialogResult = DialogResult.OK;
        Close();
    }

    private void btnResetPassword_Click(object? sender, EventArgs e)
    {
        if (_model.UserId is not { } id) return;
        if (PasswordResetForm.Ask(this, _services, id, _model.FullName))
        {
            _saved = true;
            UiKit.ShowInfo(this, $"{_model.FullName}'s password was changed. Tell them the new password in person.", "Password reset");
        }
    }
}
