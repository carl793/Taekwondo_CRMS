"""Designer files for the Lab 1 (Basic tier) screens: Dashboard, Athlete Records, Business Management."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from designer_gen import C, emit, lbl, RIGHT, BOTTOM_RIGHT, DDL, FC, MUTED, BOLD

ROOT = r'C:\Users\63960\source\repos\backend'
WHITE = 'Color.White'
BORDER = 'BorderStyle.FixedSingle'
CARD_PAD = 'new Padding(16, 12, 16, 8)'
TITLE_FONT = 'new Font("Segoe UI", 12F, FontStyle.Bold)'
SUB = dict(ForeColor=MUTED)
TAB_ROOT = {'Size': 'new Size(1080, 560)'}
FILL, TOP, BOTTOM, LEFT = 'DockStyle.Fill', 'DockStyle.Top', 'DockStyle.Bottom', 'DockStyle.Left'


def path(*parts):
    return os.path.join(ROOT, *parts)


def header(parent, title, subtitle, h=52):
    return [C('Panel', 'pnlHeader', parent, (16, 12), (1046, h), Dock=TOP),
            C('Label', 'lblTitle', 'pnlHeader', (0, 0), text=title, auto=True, Font=TITLE_FONT),
            C('Label', 'lblSubtitle', 'pnlHeader', (1, 26), (1040, 22), text=subtitle, Anchor='AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right', **SUB)]


def flabel(name, parent, x, text):
    return C('Label', name, parent, (x, 2), text=text, auto=True, **SUB)


def combo(name, parent, x, w, handler=FC):
    return C('ComboBox', name, parent, (x, 22), (w, 23), DropDownStyle=DDL, events={'SelectedIndexChanged': handler})


def search(name, parent, x, w, hint):
    return C('TextBox', name, parent, (x, 22), (w, 23), PlaceholderText=f'"{hint}"', events={'TextChanged': FC})


def date(name, parent, x):
    return C('DateTimePicker', name, parent, (x, 22), (120, 23), Format='DateTimePickerFormat.Short',
             ShowCheckBox='true', Checked='false', events={'ValueChanged': FC})


def button(name, parent, x, y, w, text, handler, anchor=RIGHT, h=30):
    return C('Button', name, parent, (x, y), (w, h), text=text, Anchor=anchor, events={'Click': handler})


# ============================================================== Dashboard
def dashboard():
    ctl = [
        C('Panel', 'pnlRecent', None, (0, 144), (1080, 416), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlRecent', (16, 56), (1046, 340), Dock=FILL),
        C('Panel', 'pnlRecentHeader', 'pnlRecent', (16, 12), (1046, 44), Dock=TOP),
        C('Label', 'lblRecent', 'pnlRecentHeader', (0, 6), text='Recent check-ins', auto=True, Font=TITLE_FONT),
        C('Label', 'lblRecentHint', 'pnlRecentHeader', (170, 10), text='', auto=True, **SUB),
        button('btnLeads', 'pnlRecentHeader', 600, 4, 150, 'Leads && inquiries', 'btnLeads_Click'),
        button('btnAttendance', 'pnlRecentHeader', 760, 4, 140, 'Open attendance', 'btnAttendance_Click'),
        button('btnRefresh', 'pnlRecentHeader', 910, 4, 130, 'Refresh', 'btnRefresh_Click'),
        C('Panel', 'pnlGap', None, (0, 132), (1080, 12), Dock=TOP),
        C('FlowLayoutPanel', 'flpCards', None, (0, 0), (1080, 132), Dock=TOP, WrapContents='false'),
    ]
    emit(path('Views', 'Dashboard', 'DashboardTab.Designer.cs'), 'NTA_CRMS.Views.Dashboard', 'DashboardTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== Athlete records
def athlete_records():
    ctl = [
        C('Panel', 'pnlCard', None, (0, 8), (1080, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlCard', (16, 120), (1046, 380), Dock=FILL,
          events={'CellDoubleClick': 'grid_CellDoubleClick', 'CellContentClick': 'grid_CellContentClick'}),
        C('FlowLayoutPanel', 'flpCards', 'pnlCard', (16, 120), (1046, 380), Dock=FILL, AutoScroll='true', Visible='false'),
        C('Panel', 'pnlActions', 'pnlCard', (16, 500), (1046, 44), Dock=BOTTOM),
        C('Label', 'lblCount', 'pnlActions', (0, 14), text='', auto=True, **SUB),
        button('btnOpen', 'pnlActions', 896, 8, 150, 'Open full profile', 'btnOpen_Click'),
        C('Panel', 'pnlToolbar', 'pnlCard', (16, 64), (1046, 56), Dock=TOP),
        flabel('lblSearch', 'pnlToolbar', 0, 'Search'),
        search('txtSearch', 'pnlToolbar', 0, 220, 'Name, phone or email'),
        flabel('lblBelt', 'pnlToolbar', 232, 'Belt rank'),
        combo('cboBelt', 'pnlToolbar', 232, 150),
        flabel('lblStatus', 'pnlToolbar', 394, 'Membership'),
        combo('cboStatus', 'pnlToolbar', 394, 150),
        flabel('lblSpec', 'pnlToolbar', 556, 'Specialization'),
        combo('cboSpec', 'pnlToolbar', 556, 150),
        button('btnTable', 'pnlToolbar', 930, 20, 58, 'Table', 'btnTable_Click', h=27),
        button('btnCards', 'pnlToolbar', 988, 20, 58, 'Cards', 'btnCards_Click', h=27),
    ] + header('pnlCard', 'Athlete records',
               'Every athlete\'s complete record. Open a profile for personal details, membership, attendance and payments.')
    emit(path('Views', 'Development', 'AthleteRecordsTab.Designer.cs'), 'NTA_CRMS.Views.Development', 'AthleteRecordsTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== Athlete profile dialog
def athlete_profile():
    ctl = [
        C('TabControl', 'tabs', None, (0, 84), (860, 470), Dock=FILL),
        C('TabPage', 'pageOverview', 'tabs', (4, 24), (852, 442), text='Overview', BackColor=WHITE, Padding='new Padding(12)'),
        C('Panel', 'pnlOverview', 'pageOverview', (12, 12), (828, 418), Dock=FILL, AutoScroll='true'),
        C('TabPage', 'pageAttendance', 'tabs', (4, 24), (852, 442), text='Attendance', BackColor=WHITE, Padding='new Padding(12)'),
        C('DataGridView', 'gridCheckIns', 'pageAttendance', (12, 72), (828, 358), Dock=FILL),
        C('Label', 'lblAttendance', 'pageAttendance', (12, 12), (828, 60), text='', Dock=TOP),
        C('TabPage', 'pageDevelopment', 'tabs', (4, 24), (852, 442), text='Development history', BackColor=WHITE, Padding='new Padding(12)'),
        C('Panel', 'pnlDevelopment', 'pageDevelopment', (12, 12), (828, 418), Dock=FILL, AutoScroll='true'),
        C('Panel', 'pnlFooter', None, (0, 554), (860, 52), Dock=BOTTOM),
        C('Label', 'lblFooterNote', 'pnlFooter', (16, 18), text='', auto=True, **SUB),
        button('btnClose', 'pnlFooter', 744, 11, 100, 'Close', 'btnClose_Click'),
        C('Panel', 'pnlHeader', None, (0, 0), (860, 84), Dock=TOP, BackColor=WHITE),
        C('Label', 'lblName', 'pnlHeader', (16, 12), text='Athlete', auto=True, Font='new Font("Segoe UI", 14F, FontStyle.Bold)'),
        C('Label', 'lblSummary', 'pnlHeader', (18, 48), (640, 22), text='', **SUB),
        button('btnEdit', 'pnlHeader', 704, 24, 140, 'Edit details', 'btnEdit_Click'),
    ]
    emit(path('Dialogs', 'AthleteProfileForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'AthleteProfileForm', 'Form',
         {'ClientSize': 'new Size(860, 606)', 'FormBorderStyle': 'FormBorderStyle.FixedDialog', 'MaximizeBox': 'false',
          'MinimizeBox': 'false', 'StartPosition': 'FormStartPosition.CenterParent', 'CancelButton': 'btnClose',
          'Text': '"Athlete profile"'}, ctl)


# ============================================================== Operations
def operations():
    ctl = [
        C('Panel', 'pnlRight', None, (546, 8), (534, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'gridFeedback', 'pnlRight', (16, 80), (500, 330), Dock=FILL,
          events={'CellContentClick': 'gridFeedback_CellContentClick', 'CurrentCellChanged': 'gridFeedback_CurrentCellChanged'}),
        C('TextBox', 'txtFeedback', 'pnlRight', (16, 410), (500, 100), Dock=BOTTOM, Multiline='true', ReadOnly='true',
          ScrollBars='ScrollBars.Vertical', BackColor='Color.FromArgb(244, 246, 246)', BorderStyle=BORDER),
        C('Panel', 'pnlFeedbackFooter', 'pnlRight', (16, 510), (500, 32), Dock=BOTTOM),
        C('Label', 'lblFeedbackCount', 'pnlFeedbackFooter', (0, 10), text='', auto=True, **SUB),
        C('Panel', 'pnlFeedbackHeader', 'pnlRight', (16, 12), (500, 68), Dock=TOP),
        C('Label', 'lblFeedbackTitle', 'pnlFeedbackHeader', (0, 0), text='Open feedback && complaints', auto=True, Font=TITLE_FONT),
        C('Label', 'lblFeedbackHint', 'pnlFeedbackHeader', (1, 26), (496, 38), text='Pending and under-review entries. Resolving or dismissing needs resolution notes.',
          Anchor='AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right', **SUB),
        C('Panel', 'pnlSplit', None, (534, 8), (12, 552), Dock=LEFT),
        C('Panel', 'pnlLeft', None, (0, 8), (534, 552), Dock=LEFT, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'gridDenied', 'pnlLeft', (16, 80), (500, 430), Dock=FILL, events={'CellContentClick': 'gridDenied_CellContentClick'}),
        C('Panel', 'pnlDeniedFooter', 'pnlLeft', (16, 510), (500, 32), Dock=BOTTOM),
        C('Label', 'lblDeniedCount', 'pnlDeniedFooter', (0, 10), text='', auto=True, **SUB),
        C('Panel', 'pnlDeniedHeader', 'pnlLeft', (16, 12), (500, 68), Dock=TOP),
        C('Label', 'lblDeniedTitle', 'pnlDeniedHeader', (0, 0), text='Denied check-ins awaiting override', auto=True, Font=TITLE_FONT),
        C('Label', 'lblDeniedHint', 'pnlDeniedHeader', (1, 28), (330, 38), text='Denied at the desk and not yet let in. Overriding keeps the record and adds your name and reason.', **SUB),
        C('ComboBox', 'cboWindow', 'pnlDeniedHeader', (356, 30), (140, 23), DropDownStyle=DDL, Anchor=RIGHT, events={'SelectedIndexChanged': FC}),
    ]
    emit(path('Views', 'Business', 'OperationsTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'OperationsTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== Audit logs
def audit_logs():
    ctl = [
        C('Panel', 'pnlCard', None, (0, 8), (1080, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlCard', (16, 122), (1046, 300), Dock=FILL, events={'CurrentCellChanged': 'grid_CurrentCellChanged'}),
        C('TextBox', 'txtDetails', 'pnlCard', (16, 422), (1046, 76), Dock=BOTTOM, Multiline='true', ReadOnly='true',
          ScrollBars='ScrollBars.Vertical', BackColor='Color.FromArgb(244, 246, 246)', BorderStyle=BORDER),
        C('Panel', 'pnlActions', 'pnlCard', (16, 498), (1046, 44), Dock=BOTTOM),
        C('Label', 'lblCount', 'pnlActions', (0, 14), text='', auto=True, **SUB),
        C('Panel', 'pnlToolbar', 'pnlCard', (16, 64), (1046, 58), Dock=TOP),
        flabel('lblFrom', 'pnlToolbar', 0, 'From'),
        date('dtpFrom', 'pnlToolbar', 0),
        flabel('lblTo', 'pnlToolbar', 130, 'To'),
        date('dtpTo', 'pnlToolbar', 130),
        flabel('lblUser', 'pnlToolbar', 262, 'Staff member'),
        combo('cboUser', 'pnlToolbar', 262, 170),
        flabel('lblAction', 'pnlToolbar', 444, 'Action'),
        combo('cboAction', 'pnlToolbar', 444, 160),
        flabel('lblScope', 'pnlToolbar', 616, 'Scope'),
        combo('cboScope', 'pnlToolbar', 616, 130),
        flabel('lblSearch', 'pnlToolbar', 758, 'Search'),
        search('txtSearch', 'pnlToolbar', 758, 180, 'Record or details'),
        button('btnClear', 'pnlToolbar', 950, 20, 96, 'Clear filters', 'btnClear_Click', h=27),
    ] + header('pnlCard', 'Audit logs', '')
    emit(path('Views', 'Business', 'AuditLogsTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'AuditLogsTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== People
def people():
    ctl = [
        C('Panel', 'pnlCard', None, (0, 8), (1080, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlCard', (16, 122), (1046, 376), Dock=FILL,
          events={'CellContentClick': 'grid_CellContentClick', 'CellDoubleClick': 'grid_CellDoubleClick'}),
        C('Panel', 'pnlActions', 'pnlCard', (16, 498), (1046, 44), Dock=BOTTOM),
        C('Label', 'lblCount', 'pnlActions', (0, 14), text='', auto=True, **SUB),
        C('Panel', 'pnlToolbar', 'pnlCard', (16, 64), (1046, 58), Dock=TOP),
        flabel('lblSearch', 'pnlToolbar', 0, 'Search'),
        search('txtSearch', 'pnlToolbar', 0, 240, 'Name or email'),
        flabel('lblRole', 'pnlToolbar', 252, 'Role'),
        combo('cboRole', 'pnlToolbar', 252, 150),
        flabel('lblStatus', 'pnlToolbar', 414, 'Status'),
        combo('cboStatus', 'pnlToolbar', 414, 150),
        button('btnAdd', 'pnlToolbar', 916, 18, 130, 'Add staff', 'btnAdd_Click'),
    ] + header('pnlCard', 'Staff accounts',
               'Accounts are deactivated, never deleted. You can\'t deactivate yourself, and the club always keeps one active Admin.')
    emit(path('Views', 'Business', 'PeopleTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'PeopleTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== Catalog
def catalog():
    ctl = [
        C('Panel', 'pnlCard', None, (222, 8), (858, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlCard', (16, 80), (824, 418), Dock=FILL,
          events={'CellDoubleClick': 'grid_CellDoubleClick', 'CurrentCellChanged': 'grid_CurrentCellChanged'}),
        C('Panel', 'pnlActions', 'pnlCard', (16, 498), (824, 44), Dock=BOTTOM),
        C('Label', 'lblCount', 'pnlActions', (0, 14), text='', auto=True, **SUB),
        button('btnToggle', 'pnlActions', 540, 8, 140, 'Deactivate', 'btnToggle_Click'),
        button('btnEdit', 'pnlActions', 690, 8, 134, 'Edit', 'btnEdit_Click'),
        C('Panel', 'pnlToolbar', 'pnlCard', (16, 12), (824, 68), Dock=TOP),
        C('Label', 'lblKind', 'pnlToolbar', (0, 0), text='', auto=True, Font=TITLE_FONT),
        C('Label', 'lblKindHint', 'pnlToolbar', (1, 26), (650, 40), text='', Anchor='AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right', **SUB),
        button('btnAdd', 'pnlToolbar', 694, 4, 130, 'Add', 'btnAdd_Click'),
        C('Panel', 'pnlGap', None, (210, 8), (12, 552), Dock=LEFT),
        C('Panel', 'pnlKinds', None, (0, 8), (210, 552), Dock=LEFT, BackColor=WHITE, BorderStyle=BORDER, Padding='new Padding(8, 10, 8, 8)'),
        C('ListBox', 'lstKinds', 'pnlKinds', (8, 40), (192, 500), Dock=FILL, BorderStyle='BorderStyle.None',
          IntegralHeight='false', ItemHeight='28', DrawMode='DrawMode.OwnerDrawFixed',
          events={'SelectedIndexChanged': 'lstKinds_SelectedIndexChanged', 'DrawItem': 'lstKinds_DrawItem'}),
        C('Label', 'lblKinds', 'pnlKinds', (8, 10), (192, 30), text='CLUB CATALOG', Dock=TOP, Font=BOLD, **SUB),
    ]
    emit(path('Views', 'Business', 'CatalogTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'CatalogTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== Configuration
def configuration():
    ctl = [
        C('Panel', 'pnlTemplates', None, (0, 212), (1080, 348), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'gridTemplates', 'pnlTemplates', (16, 80), (1046, 230), Dock=FILL, events={'CellDoubleClick': 'gridTemplates_CellDoubleClick'}),
        C('Panel', 'pnlTemplatesHeader', 'pnlTemplates', (16, 12), (1046, 68), Dock=TOP),
        C('Label', 'lblTemplatesTitle', 'pnlTemplatesHeader', (0, 0), text='Email templates', auto=True, Font=TITLE_FONT),
        C('Label', 'lblTemplatesHint', 'pnlTemplatesHeader', (1, 26), (860, 40), text='The wording of the emails the system drafts. Drafts are never sent automatically: staff review each one in Leads → Emails.',
          Anchor='AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right', **SUB),
        button('btnEditTemplate', 'pnlTemplatesHeader', 896, 4, 150, 'Edit wording', 'btnEditTemplate_Click'),
        C('Panel', 'pnlGap', None, (0, 200), (1080, 12), Dock=TOP),
        C('Panel', 'pnlRules', None, (0, 0), (1080, 200), Dock=TOP, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'gridRules', 'pnlRules', (16, 80), (1046, 110), Dock=FILL, events={'CellDoubleClick': 'gridRules_CellDoubleClick'}),
        C('Panel', 'pnlRulesHeader', 'pnlRules', (16, 12), (1046, 68), Dock=TOP),
        C('Label', 'lblRulesTitle', 'pnlRulesHeader', (0, 0), text='Reminder rules', auto=True, Font=TITLE_FONT),
        C('Label', 'lblRulesHint', 'pnlRulesHeader', (1, 26), (860, 40), text='', Anchor='AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right', **SUB),
        button('btnEditRule', 'pnlRulesHeader', 896, 4, 150, 'Change setting', 'btnEditRule_Click'),
    ]
    emit(path('Views', 'Business', 'ConfigurationTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'ConfigurationTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== Dialogs
def dialog_root(w, h, title, accept='btnSave'):
    return {'ClientSize': f'new Size({w}, {h})', 'FormBorderStyle': 'FormBorderStyle.FixedDialog', 'MaximizeBox': 'false',
            'MinimizeBox': 'false', 'StartPosition': 'FormStartPosition.CenterParent', 'AcceptButton': accept,
            'CancelButton': 'btnCancel', 'Text': f'"{title}"'}


def field(name, x, y, w, kind='TextBox', **props):
    return C(kind, name, None, (x, y), (w, 23), **props)


def staff_edit():
    ctl = [
        lbl('lblName', None, 20, 18, 'Full name *'), field('txtName', 20, 38, 420, MaxLength='150'),
        lbl('lblEmail', None, 20, 72, 'Email (sign-in name) *'), field('txtEmail', 20, 92, 420, MaxLength='200'),
        lbl('lblRole', None, 20, 126, 'Role *'), field('cboRole', 20, 146, 200, 'ComboBox', DropDownStyle=DDL),
        lbl('lblBranch', None, 240, 126, 'Signs in at'), field('cboBranch', 240, 146, 200, 'ComboBox', DropDownStyle=DDL),
        C('CheckBox', 'chkActive', None, (20, 182), (300, 24), text='Account is active (can sign in)'),
        lbl('lblPassword', None, 20, 216, 'Password * (at least 8 characters)'),
        field('txtPassword', 20, 236, 200, UseSystemPasswordChar='true'),
        lbl('lblConfirm', None, 240, 216, 'Confirm password *'),
        field('txtConfirm', 240, 236, 200, UseSystemPasswordChar='true'),
        C('Button', 'btnResetPassword', None, (20, 232), (170, 30), text='Reset password...', events={'Click': 'btnResetPassword_Click'}),
        C('Label', 'lblRoleHelp', None, (20, 272), (420, 52), text='', ForeColor=MUTED),
        C('Label', 'lblError', None, (20, 326), (420, 44), text=''),
        C('Button', 'btnSave', None, (240, 376), (100, 32), text='Save', events={'Click': 'btnSave_Click'}),
        C('Button', 'btnCancel', None, (346, 376), (94, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
    ]
    emit(path('Dialogs', 'StaffEditForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'StaffEditForm', 'Form', dialog_root(460, 424, 'Staff account'), ctl)


def password_reset():
    ctl = [
        C('Label', 'lblIntro', None, (20, 16), (380, 40), text=''),
        lbl('lblPassword', None, 20, 62, 'New password * (at least 8 characters)'),
        field('txtPassword', 20, 82, 380, UseSystemPasswordChar='true'),
        lbl('lblConfirm', None, 20, 116, 'Confirm new password *'),
        field('txtConfirm', 20, 136, 380, UseSystemPasswordChar='true'),
        C('Label', 'lblError', None, (20, 168), (380, 36), text=''),
        C('Button', 'btnSave', None, (196, 208), (110, 32), text='Set password', events={'Click': 'btnSave_Click'}),
        C('Button', 'btnCancel', None, (312, 208), (88, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
    ]
    emit(path('Dialogs', 'PasswordResetForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'PasswordResetForm', 'Form', dialog_root(420, 256, 'Reset password'), ctl)


def catalog_item():
    num = dict(DecimalPlaces='0', Maximum='new decimal(new int[] { 1000000, 0, 0, 0 })', ThousandsSeparator='true')
    ctl = [
        lbl('lblName', None, 20, 16, 'Name *'), field('txtName', 20, 36, 400, MaxLength='100'),
        lbl('lblCode', None, 20, 70, 'Type *'), field('cboCode', 20, 90, 200, 'ComboBox', DropDownStyle=DDL),
        lbl('lblAmount', None, 20, 124, 'Amount *'), C('NumericUpDown', 'numAmount', None, (20, 144), (190, 23), **num),
        lbl('lblAmount2', None, 230, 124, 'To *'), C('NumericUpDown', 'numAmount2', None, (230, 144), (190, 23), **num),
        lbl('lblNumber1', None, 20, 178, 'Number *'), C('NumericUpDown', 'numNumber1', None, (20, 198), (190, 23), Maximum='new decimal(new int[] { 999, 0, 0, 0 })'),
        lbl('lblNumber2', None, 230, 178, 'Number *'), C('NumericUpDown', 'numNumber2', None, (230, 198), (190, 23), Maximum='new decimal(new int[] { 999, 0, 0, 0 })'),
        C('CheckBox', 'chkNumber2None', None, (230, 226), (200, 22), text='Top rank (no next test)', events={'CheckedChanged': 'chkNumber2None_CheckedChanged'}),
        lbl('lblDate1', None, 20, 254, 'Valid from'),
        C('DateTimePicker', 'dtpDate1', None, (20, 274), (190, 23), Format='DateTimePickerFormat.Short', ShowCheckBox='true', Checked='false'),
        lbl('lblDate2', None, 230, 254, 'Valid until'),
        C('DateTimePicker', 'dtpDate2', None, (230, 274), (190, 23), Format='DateTimePickerFormat.Short', ShowCheckBox='true', Checked='false'),
        C('CheckBox', 'chkActive', None, (20, 308), (300, 24), text='Active (offered to staff)'),
        C('Label', 'lblHint', None, (20, 338), (400, 48), text='', ForeColor=MUTED),
        C('Label', 'lblError', None, (20, 388), (400, 48), text=''),
        C('Button', 'btnSave', None, (226, 442), (100, 32), text='Save', events={'Click': 'btnSave_Click'}),
        C('Button', 'btnCancel', None, (332, 442), (88, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
    ]
    emit(path('Dialogs', 'CatalogItemForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'CatalogItemForm', 'Form', dialog_root(440, 490, 'Catalog entry'), ctl)


def number_prompt():
    ctl = [
        C('Label', 'lblPrompt', None, (20, 16), (380, 40), text=''),
        C('NumericUpDown', 'numValue', None, (20, 62), (100, 23), Maximum='new decimal(new int[] { 999, 0, 0, 0 })'),
        C('Label', 'lblUnit', None, (128, 65), text='', auto=True),
        C('Label', 'lblHint', None, (20, 96), (380, 40), text='', ForeColor=MUTED),
        C('Label', 'lblError', None, (20, 138), (380, 36), text=''),
        C('Button', 'btnSave', None, (206, 178), (100, 32), text='Save', events={'Click': 'btnSave_Click'}),
        C('Button', 'btnCancel', None, (312, 178), (88, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
    ]
    emit(path('Dialogs', 'NumberPromptForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'NumberPromptForm', 'Form', dialog_root(420, 226, 'Change setting'), ctl)


def email_template():
    ml = dict(Multiline='true', ScrollBars='ScrollBars.Vertical', AcceptsReturn='true')
    ctl = [
        C('Label', 'lblUsedFor', None, (20, 14), (860, 22), text='', ForeColor=MUTED),
        lbl('lblSubject', None, 20, 42, 'Subject *'),
        field('txtSubject', 20, 62, 430, MaxLength='200'),
        lbl('lblBody', None, 20, 96, 'Message *'),
        C('TextBox', 'txtBody', None, (20, 116), (430, 330), **ml),
        lbl('lblPreview', None, 470, 42, 'Preview (sample values)'),
        C('TextBox', 'txtPreview', None, (470, 62), (410, 384), ReadOnly='true', BackColor='Color.FromArgb(244, 246, 246)', **ml),
        C('Label', 'lblPlaceholders', None, (20, 452), (860, 40), text='', ForeColor=MUTED),
        C('Label', 'lblError', None, (20, 494), (600, 44), text=''),
        C('Button', 'btnReset', None, (20, 546), (190, 32), text='Use built-in wording', events={'Click': 'btnReset_Click'}),
        C('Button', 'btnSave', None, (686, 546), (100, 32), text='Save', events={'Click': 'btnSave_Click'}),
        C('Button', 'btnCancel', None, (792, 546), (88, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
    ]
    root = dialog_root(900, 594, 'Email template')
    root.pop('AcceptButton')   # Enter adds a new line in the message
    emit(path('Dialogs', 'EmailTemplateForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'EmailTemplateForm', 'Form', root, ctl)


if __name__ == '__main__':
    # operations / configuration / email editor are superseded by lab1_ui2.py
    for fn in (dashboard, athlete_records, athlete_profile, audit_logs, people, catalog,
               staff_edit, password_reset, catalog_item):
        fn()
    print('designers written')
