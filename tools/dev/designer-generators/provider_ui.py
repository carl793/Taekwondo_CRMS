"""Designer files for the Provider Console (NTA.PROVIDER). Run: python provider_ui.py <repo NTA.PROVIDER dir>"""
import os
import sys

sys.path.insert(0, os.path.dirname(__file__))
from designer_gen import C, emit  # noqa: E402

ROOT = sys.argv[1]
P = lambda *parts: os.path.join(ROOT, *parts)
NS = "NTA.PROVIDER"
NSD = "NTA.PROVIDER.Dialogs"

DARK = "Color.FromArgb(22, 50, 56)"
WHITE = "Color.White"
LIGHT = "Color.FromArgb(214, 225, 226)"
MUTED = "Color.FromArgb(98, 112, 120)"
RED = "Color.FromArgb(176, 42, 42)"
PALE = "Color.FromArgb(244, 246, 246)"
BOLD = 'new Font("Segoe UI", 9F, FontStyle.Bold)'
TITLE = 'new Font("Segoe UI", 13F, FontStyle.Bold)'
BIG = 'new Font("Segoe UI", 14F, FontStyle.Bold)'
DDL = "ComboBoxStyle.DropDownList"
RIGHT = "AnchorStyles.Top | AnchorStyles.Right"
LR = "AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right"


def lbl(name, parent, x, y, text, w=None, h=None, **kw):
    if w:
        return C("Label", name, parent, (x, y), (w, h or 20), text=text, **kw)
    return C("Label", name, parent, (x, y), text=text, auto=True, **kw)


def txt(name, parent, x, y, w, **kw):
    return C("TextBox", name, parent, (x, y), (w, 23), **kw)


def btn(name, parent, x, y, w, text, handler=None, h=30, **kw):
    ev = {"Click": handler} if handler else {}
    return C("Button", name, parent, (x, y), (w, h), text=text, events=ev, **kw)


def dialog_root(w, h, title, accept, cancel):
    return {
        "AcceptButton": accept, "BackColor": WHITE, "CancelButton": cancel,
        "ClientSize": f"new Size({w}, {h})", "FormBorderStyle": "FormBorderStyle.FixedDialog",
        "MaximizeBox": "false", "MinimizeBox": "false",
        "StartPosition": "FormStartPosition.CenterParent", "Text": f'"{title}"',
    }


# ---------------------------------------------------------------- ProviderLoginForm
emit(P("ProviderLoginForm.Designer.cs"), NS, "ProviderLoginForm", "Form",
     {"AcceptButton": "btnSignIn", "BackColor": WHITE, "CancelButton": "btnExit",
      "ClientSize": "new Size(400, 330)", "FormBorderStyle": "FormBorderStyle.FixedDialog",
      "MaximizeBox": "false", "MinimizeBox": "false", "StartPosition": "FormStartPosition.CenterScreen",
      "Text": '"Provider Console — sign in"'},
     [
         C("Panel", "pnlBrand", None, (0, 0), (400, 70), Dock="DockStyle.Top", BackColor=DARK),
         lbl("lblTitle", "pnlBrand", 20, 14, "NTA CRMS — Provider Console", Font=TITLE, ForeColor=WHITE),
         lbl("lblSub", "pnlBrand", 22, 44, "Developer / super-admin access", ForeColor=LIGHT),
         lbl("lblEmail", None, 24, 88, "Email"),
         txt("txtEmail", None, 24, 108, 352),
         lbl("lblPassword", None, 24, 142, "Password"),
         txt("txtPassword", None, 24, 162, 352, UseSystemPasswordChar="true"),
         lbl("lblConfirm", None, 24, 196, "Confirm password"),
         txt("txtConfirm", None, 24, 216, 352, UseSystemPasswordChar="true"),
         lbl("lblError", None, 24, 246, "", 352, 34, ForeColor=RED),
         btn("btnExit", None, 150, 284, 110, "Exit", h=32, DialogResult="DialogResult.Cancel"),
         btn("btnSignIn", None, 266, 284, 110, "Sign in", "btnSignIn_Click", h=32),
     ])

# ---------------------------------------------------------------- ProviderMainForm
emit(P("ProviderMainForm.Designer.cs"), NS, "ProviderMainForm", "Form",
     {"ClientSize": "new Size(1280, 760)", "MinimumSize": "new Size(1100, 640)",
      "StartPosition": "FormStartPosition.CenterScreen", "Text": '"NTA CRMS — Provider Console"',
      "WindowState": "FormWindowState.Maximized"},
     [
         C("TabControl", "tabMain", None, (0, 56), (1280, 704), Dock="DockStyle.Fill",
           Font='new Font("Segoe UI", 9.75F)', Padding="new Point(14, 6)"),
         C("TabPage", "pageLibrary", "tabMain", (4, 30), (1272, 670), text="Library", BackColor=WHITE),
         C("TabPage", "pageTenants", "tabMain", (4, 30), (1272, 670), text="Tenants", BackColor=WHITE),
         C("Panel", "pnlTop", None, (0, 0), (1280, 56), Dock="DockStyle.Top", BackColor=DARK),
         lbl("lblTitle", "pnlTop", 18, 15, "NTA CRMS · Provider Console", Font=TITLE, ForeColor=WHITE),
         lbl("lblUser", "pnlTop", 330, 12, "Signed in as", 360, 32, Anchor=RIGHT, ForeColor=LIGHT,
             TextAlign="ContentAlignment.MiddleRight"),
         lbl("lblSync", "pnlTop", 700, 12, "Cloud Master: checking...", 316, 32, Anchor=RIGHT, ForeColor=LIGHT,
             TextAlign="ContentAlignment.MiddleRight"),
         btn("btnSync", "pnlTop", 1026, 12, 154, "Sync Master to cloud", "btnSync_Click", h=32, Anchor=RIGHT),
         btn("btnLogout", "pnlTop", 1186, 12, 80, "Log out", "btnLogout_Click", h=32, Anchor=RIGHT),
     ])

# ---------------------------------------------------------------- LibraryView
emit(P("Views", "LibraryView.Designer.cs"), NS + ".Views", "LibraryView", "UserControl",
     {"Size": "new Size(1240, 660)"},
     [
         C("Panel", "pnlLibrary", None, (320, 0), (920, 660), Dock="DockStyle.Fill", Padding="new Padding(8, 0, 8, 8)"),
         C("FlowLayoutPanel", "flowTiles", "pnlLibrary", (8, 64), (904, 588), Dock="DockStyle.Fill",
           AutoScroll="true", BackColor=PALE, Padding="new Padding(8)"),
         C("Panel", "pnlLibraryHeader", "pnlLibrary", (8, 0), (904, 64), Dock="DockStyle.Top"),
         lbl("lblLibraryTitle", "pnlLibraryHeader", 0, 8, "Select a tier", Font=TITLE),
         lbl("lblLibraryHint", "pnlLibraryHeader", 2, 38,
             "Tick a tile to unlock that feature for every tenant on this tier. Main-only features are never available at additional branches.",
             896, 20, ForeColor=MUTED, Anchor=LR),
         C("Panel", "pnlTiers", None, (0, 0), (320, 660), Dock="DockStyle.Left", Padding="new Padding(12)"),
         lbl("lblTiersCaption", "pnlTiers", 12, 10, "TIERS", Font=BOLD),
         C("ListBox", "lstTiers", "pnlTiers", (12, 32), (296, 109), ItemHeight="15",
           events={"SelectedIndexChanged": "lstTiers_SelectedIndexChanged"}),
         C("GroupBox", "grpTier", "pnlTiers", (12, 154), (296, 300), text="Tier details"),
         lbl("lblPrice", "grpTier", 12, 26, "Monthly price (PHP)"),
         C("NumericUpDown", "numPrice", "grpTier", (12, 46), (140, 23), DecimalPlaces="2",
           Maximum="new decimal(new int[] { 1000000, 0, 0, 0 })", ThousandsSeparator="true"),
         lbl("lblBranches", "grpTier", 12, 80, "Branch limit (Main included)"),
         C("NumericUpDown", "numMaxBranches", "grpTier", (12, 100), (80, 23),
           Minimum="new decimal(new int[] { 1, 0, 0, 0 })", Maximum="new decimal(new int[] { 100, 0, 0, 0 })",
           Value="new decimal(new int[] { 1, 0, 0, 0 })"),
         C("CheckBox", "chkUnlimited", "grpTier", (104, 101), text="Unlimited", auto=True,
           events={"CheckedChanged": "chkUnlimited_CheckedChanged"}),
         lbl("lblDescription", "grpTier", 12, 134, "Description"),
         C("TextBox", "txtDescription", "grpTier", (12, 154), (272, 90), Multiline="true",
           ScrollBars="ScrollBars.Vertical"),
         btn("btnSaveTier", "grpTier", 174, 254, 110, "Save tier", "btnSaveTier_Click"),
         lbl("lblTierNote", "pnlTiers", 12, 466,
             "Changes are saved in the local Master. Clubs receive them after \"Sync Master to cloud\", at their next online sign-in.",
             296, 80, ForeColor=MUTED),
     ])

# ---------------------------------------------------------------- TenantsView
emit(P("Views", "TenantsView.Designer.cs"), NS + ".Views", "TenantsView", "UserControl",
     {"Size": "new Size(1240, 660)"},
     [
         C("Panel", "pnlDetail", None, (520, 0), (720, 660), Dock="DockStyle.Fill", Padding="new Padding(12)"),
         C("TabControl", "tabDetail", "pnlDetail", (12, 162), (696, 486), Dock="DockStyle.Fill"),
         C("TabPage", "pageBranches", "tabDetail", (4, 24), (688, 458), text="Branches", BackColor=WHITE),
         C("DataGridView", "gridBranches", "pageBranches", (0, 0), (688, 414), Dock="DockStyle.Fill"),
         C("Panel", "pnlBranchActions", "pageBranches", (0, 414), (688, 44), Dock="DockStyle.Bottom"),
         btn("btnAddBranch", "pnlBranchActions", 0, 7, 130, "Add branch...", "btnAddBranch_Click"),
         btn("btnIssueKey", "pnlBranchActions", 136, 7, 150, "Issue new key...", "btnIssueKey_Click"),
         btn("btnToggleBranch", "pnlBranchActions", 292, 7, 160, "Deactivate branch", "btnToggleBranch_Click"),
         C("TabPage", "pageKeys", "tabDetail", (4, 24), (688, 458), text="Branch keys", BackColor=WHITE),
         C("DataGridView", "gridKeys", "pageKeys", (0, 0), (688, 414), Dock="DockStyle.Fill"),
         C("Panel", "pnlKeyActions", "pageKeys", (0, 414), (688, 44), Dock="DockStyle.Bottom"),
         btn("btnRevokeKey", "pnlKeyActions", 0, 7, 130, "Revoke key", "btnRevokeKey_Click"),
         C("TabPage", "pageHistory", "tabDetail", (4, 24), (688, 458), text="Subscription history", BackColor=WHITE),
         C("DataGridView", "gridHistory", "pageHistory", (0, 0), (688, 458), Dock="DockStyle.Fill"),
         C("Panel", "pnlDetailHeader", "pnlDetail", (12, 12), (696, 150), Dock="DockStyle.Top"),
         lbl("lblName", "pnlDetailHeader", 0, 4, "Select a tenant", Font=BIG),
         lbl("lblCode", "pnlDetailHeader", 2, 36, "", 690, 20, ForeColor=MUTED, Anchor=LR),
         lbl("lblPlan", "pnlDetailHeader", 2, 60, "", 690, 20, Anchor=LR),
         lbl("lblCloud", "pnlDetailHeader", 2, 84, "", 690, 20, ForeColor=MUTED, Anchor=LR),
         btn("btnSubscription", "pnlDetailHeader", 0, 112, 170, "Change plan / renew...", "btnSubscription_Click"),
         btn("btnSuspend", "pnlDetailHeader", 176, 112, 120, "Suspend", "btnSuspend_Click"),
         btn("btnApplySchema", "pnlDetailHeader", 302, 112, 170, "Apply cloud schema", "btnApplySchema_Click"),
         C("Panel", "pnlList", None, (0, 0), (520, 660), Dock="DockStyle.Left", Padding="new Padding(12)"),
         C("DataGridView", "gridTenants", "pnlList", (12, 56), (496, 592), Dock="DockStyle.Fill",
           events={"SelectionChanged": "gridTenants_SelectionChanged"}),
         C("Panel", "pnlListHeader", "pnlList", (12, 12), (496, 44), Dock="DockStyle.Top"),
         lbl("lblTenants", "pnlListHeader", 0, 12, "TENANTS", Font=BOLD),
         btn("btnNewTenant", "pnlListHeader", 368, 6, 128, "New tenant...", "btnNewTenant_Click", Anchor=RIGHT),
     ])

# ---------------------------------------------------------------- NewTenantForm
emit(P("Dialogs", "NewTenantForm.Designer.cs"), NSD, "NewTenantForm", "Form",
     dialog_root(480, 430, "New tenant", "btnCreate", "btnCancel"),
     [
         lbl("lblCode", None, 20, 16, "Code (e.g. TENANT-A)"),
         txt("txtCode", None, 20, 36, 200, CharacterCasing="CharacterCasing.Upper"),
         lbl("lblName", None, 20, 68, "Club name"),
         txt("txtName", None, 20, 88, 440),
         lbl("lblEmail", None, 20, 120, "Contact email"),
         txt("txtEmail", None, 20, 140, 440),
         lbl("lblTier", None, 20, 172, "Plan"),
         C("ComboBox", "cboTier", None, (20, 192), (200, 23), DropDownStyle=DDL,
           events={"SelectedIndexChanged": "cboTier_SelectedIndexChanged"}),
         lbl("lblPaidUntil", None, 240, 172, "Paid until"),
         C("DateTimePicker", "dtpPaidUntil", None, (240, 192), (220, 23), Format="DateTimePickerFormat.Short"),
         lbl("lblBranch", None, 20, 224, "Main branch name"),
         txt("txtBranch", None, 20, 244, 200),
         lbl("lblAddress", None, 240, 224, "Main branch address"),
         txt("txtAddress", None, 240, 244, 220),
         lbl("lblCloud", None, 20, 276, "Cloud database (connection-string name)"),
         C("ComboBox", "cboCloud", None, (20, 296), (440, 23)),
         lbl("lblError", None, 20, 328, "", 440, 48, ForeColor=RED),
         btn("btnCancel", None, 234, 384, 110, "Cancel", h=32, DialogResult="DialogResult.Cancel"),
         btn("btnCreate", None, 350, 384, 110, "Create tenant", "btnCreate_Click", h=32),
     ])

# ---------------------------------------------------------------- SubscriptionForm
emit(P("Dialogs", "SubscriptionForm.Designer.cs"), NSD, "SubscriptionForm", "Form",
     dialog_root(400, 250, "Change plan / renew", "btnSave", "btnCancel"),
     [
         lbl("lblTenant", None, 20, 14, "", 360, 20, Font=BOLD),
         lbl("lblTier", None, 20, 44, "Plan"),
         C("ComboBox", "cboTier", None, (20, 64), (170, 23), DropDownStyle=DDL,
           events={"SelectedIndexChanged": "cboTier_SelectedIndexChanged"}),
         lbl("lblStart", None, 210, 44, "Start date"),
         C("DateTimePicker", "dtpStart", None, (210, 64), (170, 23), Format="DateTimePickerFormat.Short"),
         lbl("lblPaidUntil", None, 20, 98, "Paid until"),
         C("DateTimePicker", "dtpPaidUntil", None, (20, 118), (170, 23), Format="DateTimePickerFormat.Short"),
         lbl("lblNote", None, 210, 98, "Free Basic has no end date. 14 days of grace follow the paid-until date.",
             170, 60, ForeColor=MUTED),
         lbl("lblError", None, 20, 160, "", 360, 36, ForeColor=RED),
         btn("btnCancel", None, 154, 204, 110, "Cancel", h=32, DialogResult="DialogResult.Cancel"),
         btn("btnSave", None, 270, 204, 110, "Save", "btnSave_Click", h=32),
     ])

# ---------------------------------------------------------------- AddBranchForm
emit(P("Dialogs", "AddBranchForm.Designer.cs"), NSD, "AddBranchForm", "Form",
     dialog_root(400, 214, "Add branch", "btnAdd", "btnCancel"),
     [
         lbl("lblTenant", None, 20, 14, "", 360, 20, Font=BOLD),
         lbl("lblName", None, 20, 44, "Branch name"),
         txt("txtName", None, 20, 64, 360),
         lbl("lblAddress", None, 20, 96, "Address"),
         txt("txtAddress", None, 20, 116, 360),
         lbl("lblError", None, 20, 144, "", 360, 22, ForeColor=RED),
         btn("btnCancel", None, 154, 170, 110, "Cancel", h=32, DialogResult="DialogResult.Cancel"),
         btn("btnAdd", None, 270, 170, 110, "Add branch", "btnAdd_Click", h=32),
     ])

# ---------------------------------------------------------------- KeyIssuedForm
emit(P("Dialogs", "KeyIssuedForm.Designer.cs"), NSD, "KeyIssuedForm", "Form",
     dialog_root(520, 232, "Branch key issued", "btnClose", "btnClose"),
     [
         lbl("lblIntro", None, 20, 14, "", 480, 56),
         C("TextBox", "txtKey", None, (20, 78), (480, 23), ReadOnly="true", BackColor=WHITE,
           Font='new Font("Consolas", 10F)'),
         btn("btnCopy", None, 20, 110, 120, "Copy key", "btnCopy_Click"),
         lbl("lblWarning", None, 20, 150,
             "Shown only once: Master stores just a fingerprint (hash) of the key. If it is lost, issue a new key; the old one stops working.",
             480, 36, ForeColor=MUTED),
         btn("btnClose", None, 390, 188, 110, "Done", h=32, DialogResult="DialogResult.OK"),
     ])

print("ok")
