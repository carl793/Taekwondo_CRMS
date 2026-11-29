"""Designer files for the Lab 2 (Standard tier) screens and dialogs. For NEW screens only: never
regenerate a file that was edited in Visual Studio."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from designer_gen import C, emit, RIGHT, DDL, FC, MUTED, BOLD
import lab1_ui as base

FILL, TOP, BOTTOM, LEFT = base.FILL, base.TOP, base.BOTTOM, base.LEFT
WHITE, BORDER, CARD_PAD, TITLE_FONT, SUB, TAB_ROOT = base.WHITE, base.BORDER, base.CARD_PAD, base.TITLE_FONT, base.SUB, base.TAB_ROOT
path, header, flabel, combo, search, button = base.path, base.header, base.flabel, base.combo, base.search, base.button
WIDE = 'AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right'
DEV = ('NTA_CRMS.Views.Development', 'Development')


def dialog(title, w, h, accept=None, cancel='btnCancel', sizable=False):
    props = {'ClientSize': f'new Size({w}, {h})', 'MinimizeBox': 'false', 'ShowInTaskbar': 'false',
             'StartPosition': 'FormStartPosition.CenterParent', 'Text': f'"{title}"', 'BackColor': WHITE}
    if sizable:
        props.update({'FormBorderStyle': 'FormBorderStyle.Sizable', 'MinimumSize': f'new Size({w}, {h})'})
    else:
        props.update({'FormBorderStyle': 'FormBorderStyle.FixedDialog', 'MaximizeBox': 'false'})
    if cancel:
        props['CancelButton'] = cancel
    return props


def fbutton(name, parent, w, text, handler):
    """A button inside a flow panel."""
    return C('Button', name, parent, None, (w, 30), text=text, Margin='new Padding(0, 0, 6, 6)', events={'Click': handler})


def label(name, parent, x, y, text, **kw):
    return C('Label', name, parent, (x, y), text=text, auto=True, **kw)


# ============================================================== event tabs (tests, tournaments)
def event_tab(cls, title, subtitle, new_text, buttons):
    ctl = [
        C('Panel', 'pnlRight', None, (384, 8), (696, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlRight', (16, 108), (662, 340), Dock=FILL,
          events={'CurrentCellChanged': 'grid_CurrentCellChanged', 'CellDoubleClick': 'grid_CellDoubleClick'}),
        C('FlowLayoutPanel', 'flpActions', 'pnlRight', (16, 448), (662, 92), Dock=BOTTOM, Padding='new Padding(0, 10, 0, 0)', AutoSize='true', AutoSizeMode='AutoSizeMode.GrowAndShrink'),
    ]
    for name, w, text in buttons:
        ctl.append(fbutton(name, 'flpActions', w, text, name + '_Click'))
    ctl += [
        C('Panel', 'pnlEvent', 'pnlRight', (16, 12), (662, 96), Dock=TOP),
        # Docked, not anchored: right-anchored labels keep the wrong width once their narrow panel has been 0 wide.
        C('Label', 'lblInfo', 'pnlEvent', (0, 24), (662, 42), text='', Dock=FILL, **SUB),
        C('Label', 'lblMoney', 'pnlEvent', (0, 66), (662, 30), text='', Dock=BOTTOM),
        C('Label', 'lblEvent', 'pnlEvent', (0, 0), (662, 24), text='', Dock=TOP, Font=TITLE_FONT, AutoEllipsis='true'),
        C('Panel', 'pnlGap', None, (372, 8), (12, 552), Dock=LEFT),
        C('Panel', 'pnlLeft', None, (0, 8), (372, 552), Dock=LEFT, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'gridEvents', 'pnlLeft', (16, 148), (338, 392), Dock=FILL, events={'CurrentCellChanged': 'gridEvents_CurrentCellChanged'}),
        C('Panel', 'pnlToolbar', 'pnlLeft', (16, 92), (338, 56), Dock=TOP),
        flabel('lblStatus', 'pnlToolbar', 0, 'Status'),
        combo('cboStatus', 'pnlToolbar', 0, 150),
        button('btnNew', 'pnlToolbar', 198, 19, 140, new_text, 'btnNew_Click', h=28),
        C('Panel', 'pnlHeader', 'pnlLeft', (16, 12), (338, 80), Dock=TOP),
        C('Label', 'lblTitle', 'pnlHeader', (0, 0), text=title, auto=True, Font=TITLE_FONT),
        C('Label', 'lblSubtitle', 'pnlHeader', (1, 26), (334, 52), text=subtitle, Anchor=WIDE, **SUB),
    ]
    emit(path('Views', 'Development', f'{cls}.Designer.cs'), DEV[0], cls, 'UserControl', TAB_ROOT, ctl)


def promotion_tests():
    event_tab('PromotionTestsTab', 'Promotion tests', 'Enlist many athletes at once, collect their fees, and record every result in one form.', 'New test...',
              [('btnAdd', 110, 'Add athletes...'), ('btnCollect', 110, 'Collect fees...'), ('btnResults', 124, 'Record results...'), ('btnPay', 80, 'Pay...'),
               ('btnAllowUnpaid', 116, 'Allow unpaid...'), ('btnWithdraw', 100, 'Withdraw...'), ('btnWaive', 94, 'Waive fee...'), ('btnRefund', 90, 'Refund...'),
               ('btnCorrect', 124, 'Correct result...'), ('btnEdit', 90, 'Edit test...'), ('btnCancelEvent', 106, 'Cancel test...'),
               ('btnPdf', 92, 'List (PDF)'), ('btnExcel', 92, 'List (Excel)')])


def tournaments():
    event_tab('TournamentsTab', 'Tournament rosters', 'Enlist many athletes at once. Divisions are derived; submit and export the official roster.', 'New tournament...',
              [('btnAdd', 110, 'Add athletes...'), ('btnCollect', 110, 'Collect fees...'), ('btnSubmit', 124, 'Submit roster...'), ('btnPay', 80, 'Pay...'),
               ('btnAllowUnpaid', 116, 'Allow unpaid...'), ('btnDiscipline', 100, 'Discipline...'), ('btnWithdraw', 100, 'Withdraw...'), ('btnWaive', 94, 'Waive fee...'), ('btnRefund', 90, 'Refund...'),
               ('btnReopen', 92, 'Reopen...'), ('btnEdit', 108, 'Edit event...'), ('btnCancelEvent', 110, 'Cancel event...'),
               ('btnPdf', 100, 'Roster (PDF)'), ('btnExcel', 104, 'Roster (Excel)'), ('btnInternal', 104, 'Internal copy')])


# ============================================================== retention
def retention():
    ctl = [
        C('Panel', 'pnlCard', None, (0, 8), (1080, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlCard', (16, 136), (1046, 264), Dock=FILL, events={'CurrentCellChanged': 'grid_CurrentCellChanged', 'CellDoubleClick': 'grid_CellDoubleClick'}),
        C('TextBox', 'txtDetails', 'pnlCard', (16, 400), (1046, 96), Dock=BOTTOM, Multiline='true', ReadOnly='true', ScrollBars='ScrollBars.Vertical', BorderStyle=BORDER),
        C('Panel', 'pnlActions', 'pnlCard', (16, 496), (1046, 48), Dock=BOTTOM),
        C('Label', 'lblCount', 'pnlActions', (0, 18), text='', auto=True, **SUB),
        button('btnEmail', 'pnlActions', 436, 11, 130, 'Review email...', 'btnEmail_Click'),
        button('btnProfile', 'pnlActions', 576, 11, 120, 'Open profile', 'btnProfile_Click'),
        button('btnDismiss', 'pnlActions', 706, 11, 120, 'Dismiss...', 'btnDismiss_Click'),
        button('btnAction', 'pnlActions', 836, 11, 210, 'Log action...', 'btnAction_Click'),
        C('Panel', 'pnlToolbar', 'pnlCard', (16, 80), (1046, 56), Dock=TOP),
        flabel('lblSearch', 'pnlToolbar', 0, 'Search'),
        search('txtSearch', 'pnlToolbar', 0, 220, 'Athlete name'),
        flabel('lblStatus', 'pnlToolbar', 232, 'Status'),
        combo('cboStatus', 'pnlToolbar', 232, 190),
        flabel('lblReason', 'pnlToolbar', 434, 'Reason'),
        combo('cboReason', 'pnlToolbar', 434, 190),
    ] + header('pnlCard', 'At-risk athletes', '', h=68)
    emit(path('Views', 'Development', 'RetentionTab.Designer.cs'), DEV[0], 'RetentionTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== inventory
def inventory():
    ctl = [
        C('Panel', 'pnlRight', None, (672, 8), (408, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'gridMoves', 'pnlRight', (16, 64), (374, 430), Dock=FILL),
        C('Panel', 'pnlMoveActions', 'pnlRight', (16, 494), (374, 48), Dock=BOTTOM),
        button('btnMove', 'pnlMoveActions', 204, 11, 170, 'Record movement...', 'btnMove_Click'),
        C('Panel', 'pnlMoveHeader', 'pnlRight', (16, 12), (374, 52), Dock=TOP),
        C('Label', 'lblItemHint', 'pnlMoveHeader', (0, 24), (374, 28), text='', Dock=FILL, **SUB),
        C('Label', 'lblItem', 'pnlMoveHeader', (0, 0), (374, 24), text='Movements', Dock=TOP, Font=TITLE_FONT, AutoEllipsis='true'),
        C('Panel', 'pnlGap', None, (660, 8), (12, 552), Dock=LEFT),
        C('Panel', 'pnlLeft', None, (0, 8), (660, 552), Dock=LEFT, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlLeft', (16, 120), (626, 374), Dock=FILL, events={'CurrentCellChanged': 'grid_CurrentCellChanged', 'CellDoubleClick': 'grid_CellDoubleClick'}),
        C('Panel', 'pnlActions', 'pnlLeft', (16, 494), (626, 48), Dock=BOTTOM),
        C('Label', 'lblCount', 'pnlActions', (0, 18), text='', auto=True, **SUB),
        button('btnToggle', 'pnlActions', 294, 11, 100, 'Switch off', 'btnToggle_Click'),
        button('btnEdit', 'pnlActions', 404, 11, 100, 'Edit...', 'btnEdit_Click'),
        button('btnAdd', 'pnlActions', 514, 11, 112, 'Add item...', 'btnAdd_Click'),
        C('Panel', 'pnlToolbar', 'pnlLeft', (16, 64), (626, 56), Dock=TOP),
        flabel('lblSearch', 'pnlToolbar', 0, 'Search'),
        search('txtSearch', 'pnlToolbar', 0, 180, 'Item or category'),
        flabel('lblCategory', 'pnlToolbar', 192, 'Category'),
        combo('cboCategory', 'pnlToolbar', 192, 150),
        C('CheckBox', 'chkLow', 'pnlToolbar', (356, 23), text='Low stock only', auto=True, events={'CheckedChanged': FC}),
        C('CheckBox', 'chkInactive', 'pnlToolbar', (476, 23), text='Show switched off', auto=True, events={'CheckedChanged': FC}),
        C('Panel', 'pnlHeader', 'pnlLeft', (16, 12), (626, 52), Dock=TOP),
        C('Label', 'lblTitle', 'pnlHeader', (0, 0), text='Inventory', auto=True, Font=TITLE_FONT),
        C('Label', 'lblSubtitle', 'pnlHeader', (1, 26), text='Stock is the sum of its movements; it is never typed.', auto=True, **SUB),
    ]
    emit(path('Views', 'Development', 'InventoryTab.Designer.cs'), DEV[0], 'InventoryTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== reports
def reports():
    ctl = [
        C('Panel', 'pnlScroll', None, (0, 108), (1080, 452), Dock=FILL, AutoScroll='true', BackColor='Color.FromArgb(244, 246, 246)'),
        C('Panel', 'pnlTop', None, (0, 8), (1080, 100), Dock=TOP, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('Label', 'lblTitle', 'pnlTop', (16, 10), text='Reports', auto=True, Font=TITLE_FONT),
        C('Label', 'lblSubtitle', 'pnlTop', (110, 14), (950, 20), text='', Anchor=WIDE, **SUB),
        C('Label', 'lblPeriod', 'pnlTop', (16, 42), text='Period', auto=True, **SUB),
        C('ComboBox', 'cboPeriod', 'pnlTop', (16, 62), (150, 23), DropDownStyle=DDL, events={'SelectedIndexChanged': 'cboPeriod_SelectedIndexChanged'}),
        C('Label', 'lblFrom', 'pnlTop', (178, 42), text='From', auto=True, **SUB),
        C('DateTimePicker', 'dtpFrom', 'pnlTop', (178, 62), (120, 23), Format='DateTimePickerFormat.Short', events={'ValueChanged': 'Date_ValueChanged'}),
        C('Label', 'lblTo', 'pnlTop', (310, 42), text='To', auto=True, **SUB),
        C('DateTimePicker', 'dtpTo', 'pnlTop', (310, 62), (120, 23), Format='DateTimePickerFormat.Short', events={'ValueChanged': 'Date_ValueChanged'}),
        button('btnPdf', 'pnlTop', 804, 58, 126, 'Export PDF...', 'btnPdf_Click'),
        button('btnExcel', 'pnlTop', 936, 58, 126, 'Export Excel...', 'btnExcel_Click'),
    ]
    emit(path('Views', 'Reports', 'ReportsTab.Designer.cs'), 'NTA_CRMS.Views.Reports', 'ReportsTab', 'UserControl', TAB_ROOT, ctl)


# ============================================================== athlete picker (inside dialogs)
def picker():
    ctl = [
        C('DataGridView', 'grid', None, (0, 84), (920, 280), Dock=FILL),
        C('Panel', 'pnlToolbar', None, (0, 0), (920, 84), Dock=TOP),
        flabel('lblSearch', 'pnlToolbar', 0, 'Search'),
        C('TextBox', 'txtSearch', 'pnlToolbar', (0, 22), (190, 23), PlaceholderText='"Athlete name"', events={'TextChanged': 'Filter_Changed'}),
        flabel('lblBelt', 'pnlToolbar', 200, 'Belt'),
        combo('cboBelt', 'pnlToolbar', 200, 130, 'Filter_Changed'),
        flabel('lblGender', 'pnlToolbar', 340, 'Gender'),
        combo('cboGender', 'pnlToolbar', 340, 110, 'Filter_Changed'),
        flabel('lblAge', 'pnlToolbar', 460, 'Age category'),
        combo('cboAge', 'pnlToolbar', 460, 130, 'Filter_Changed'),
        flabel('lblDiscipline', 'pnlToolbar', 600, 'Discipline'),
        combo('cboDiscipline', 'pnlToolbar', 600, 120, 'Filter_Changed'),
        C('CheckBox', 'chkEveryone', 'pnlToolbar', (734, 24), text='Show everyone', auto=True, events={'CheckedChanged': 'chkEveryone_CheckedChanged'}),
        C('Button', 'btnAll', 'pnlToolbar', (0, 52), (130, 26), text='Select all shown', events={'Click': 'btnAll_Click'}),
        C('Button', 'btnClear', 'pnlToolbar', (136, 52), (80, 26), text='Clear', events={'Click': 'btnClear_Click'}),
        C('Label', 'lblPicked', 'pnlToolbar', (228, 57), text='', auto=True, Font=BOLD),
    ]
    emit(path('UI', 'AthletePicker.Designer.cs'), 'NTA_CRMS.UI', 'AthletePicker', 'UserControl', {'Size': 'new Size(920, 364)', 'BackColor': WHITE}, ctl)


# ============================================================== event dialog (create / edit)
def event_form():
    ctl = [
        label('lblName', None, 16, 14, 'Name *'),
        C('TextBox', 'txtName', None, (16, 34), (330, 23), MaxLength='150'),
        label('lblDate', None, 358, 14, 'Date *'),
        C('DateTimePicker', 'dtpDate', None, (358, 34), (120, 23), Format='DateTimePickerFormat.Short', events={'ValueChanged': 'dtpDate_ValueChanged'}),
        C('CheckBox', 'chkTime', None, (490, 12), text='Start time', auto=True, events={'CheckedChanged': 'chkTime_CheckedChanged'}),
        C('DateTimePicker', 'dtpTime', None, (490, 34), (100, 23), Format='DateTimePickerFormat.Time', ShowUpDown='true'),
        label('lblVenue', None, 602, 14, 'Venue'),
        C('TextBox', 'txtVenue', None, (602, 34), (326, 23), MaxLength='200'),
        label('lblFee', None, 16, 66, 'Fee per athlete (0 = free)'),
        C('NumericUpDown', 'numFee', None, (16, 86), (150, 23), DecimalPlaces='2', Maximum='new decimal(1000000)', Increment='new decimal(50)', ThousandsSeparator='true'),
        C('CheckBox', 'chkDue', None, (178, 64), text='Payment due date', auto=True, events={'CheckedChanged': 'chkDue_CheckedChanged'}),
        C('DateTimePicker', 'dtpDue', None, (178, 86), (168, 23), Format='DateTimePickerFormat.Short'),
        label('lblOrganizer', None, 358, 66, 'Organizer'),
        C('TextBox', 'txtOrganizer', None, (358, 86), (232, 23), MaxLength='200'),
        label('lblNotes', None, 602, 66, 'Notes'),
        C('TextBox', 'txtNotes', None, (602, 86), (326, 23), MaxLength='1000'),
        C('Label', 'lblPick', None, (16, 120), (912, 20), text='', **SUB),
        C('UI.AthletePicker', 'picker', None, (16, 142), (912, 386), Anchor='AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right'),
        C('Label', 'lblError', None, (16, 534), (680, 62), text='', Anchor='AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right'),
        C('Button', 'btnCancel', None, (706, 556), (90, 32), text='Cancel', Anchor='AnchorStyles.Bottom | AnchorStyles.Right', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnSave', None, (804, 556), (124, 32), text='Save', Anchor='AnchorStyles.Bottom | AnchorStyles.Right', events={'Click': 'btnSave_Click'}),
    ]
    emit(path('Dialogs', 'EventForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'EventForm', 'Form', dialog('Event', 944, 604), ctl)


def add_athletes():
    ctl = [
        C('Label', 'lblIntro', None, (16, 12), (912, 20), text='', **SUB),
        C('UI.AthletePicker', 'picker', None, (16, 36), (912, 420)),
        C('Label', 'lblError', None, (16, 462), (680, 62), text=''),
        C('Button', 'btnCancel', None, (706, 484), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnSave', None, (804, 484), (124, 32), text='Add', events={'Click': 'btnSave_Click'}),
    ]
    emit(path('Dialogs', 'AddAthletesForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'AddAthletesForm', 'Form', dialog('Add athletes', 944, 532), ctl)


def results_form():
    ctl = [
        C('Label', 'lblIntro', None, (16, 12), (872, 36), text='', **SUB),
        C('Button', 'btnAllPassed', None, (16, 52), (130, 28), text='Mark all passed', events={'Click': 'btnAllPassed_Click'}),
        C('Label', 'lblTotals', None, (160, 58), text='', auto=True, Font=BOLD),
        C('DataGridView', 'grid', None, (16, 88), (872, 360), events={'CurrentCellDirtyStateChanged': 'grid_CurrentCellDirtyStateChanged', 'CellValueChanged': 'grid_CellValueChanged', 'CellFormatting': 'grid_CellFormatting'}),
        C('Label', 'lblError', None, (16, 454), (640, 66), text=''),
        C('Button', 'btnCancel', None, (668, 482), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnSave', None, (764, 482), (124, 32), text='Save results', events={'Click': 'btnSave_Click'}),
    ]
    emit(path('Dialogs', 'RecordResultsForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'RecordResultsForm', 'Form', dialog('Record results', 904, 528), ctl)


def collect_form():
    ctl = [
        C('Label', 'lblIntro', None, (16, 12), (680, 20), text='', **SUB),
        C('Button', 'btnAll', None, (16, 36), (110, 26), text='Select all', events={'Click': 'btnAll_Click'}),
        C('Button', 'btnNone', None, (132, 36), (80, 26), text='Clear', events={'Click': 'btnNone_Click'}),
        C('Label', 'lblPicked', None, (224, 41), text='', auto=True, Font=BOLD),
        C('DataGridView', 'grid', None, (16, 68), (680, 260)),
        label('lblMethod', None, 16, 340, 'Payment type *'),
        C('ComboBox', 'cboMethod', None, (16, 360), (120, 23), DropDownStyle=DDL),
        label('lblDate', None, 148, 340, 'Received at *'),
        C('DateTimePicker', 'dtpDate', None, (148, 360), (120, 23), Format='DateTimePickerFormat.Short'),
        label('lblDue', None, 280, 340, 'Total due'),
        C('TextBox', 'txtDue', None, (280, 360), (120, 23), ReadOnly='true'),
        label('lblTendered', None, 412, 340, 'Total tendered *'),
        C('NumericUpDown', 'numTendered', None, (412, 360), (132, 23), DecimalPlaces='2', Maximum='new decimal(10000000)', Increment='new decimal(100)', ThousandsSeparator='true',
          events={'ValueChanged': 'Amount_Changed', 'KeyUp': 'Amount_KeyUp'}),
        label('lblChange', None, 556, 340, 'Change'),
        C('TextBox', 'txtChange', None, (556, 360), (140, 23), ReadOnly='true'),
        C('Label', 'lblError', None, (16, 392), (440, 60), text=''),
        C('Button', 'btnCancel', None, (468, 412), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnSave', None, (566, 412), (130, 32), text='Record payments', events={'Click': 'btnSave_Click'}),
    ]
    emit(path('Dialogs', 'CollectFeesForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'CollectFeesForm', 'Form', dialog('Collect fees', 712, 458), ctl)


def money_reason_form():
    ctl = [
        C('Label', 'lblPrompt', None, (16, 14), (448, 56), text=''),
        C('CheckBox', 'chkRefund', None, (16, 76), text='Refund now', auto=True, events={'CheckedChanged': 'chkRefund_CheckedChanged'}),
        label('lblMethod', None, 250, 78, 'Given back as'),
        C('ComboBox', 'cboMethod', None, (340, 74), (124, 23), DropDownStyle=DDL),
        label('lblReason', None, 16, 108, 'Reason *'),
        C('TextBox', 'txtReason', None, (16, 128), (448, 90), Multiline='true', ScrollBars='ScrollBars.Vertical', MaxLength='500'),
        C('Label', 'lblError', None, (16, 224), (230, 40), text=''),
        C('Button', 'btnCancel', None, (252, 232), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnOk', None, (348, 232), (116, 32), text='Confirm', events={'Click': 'btnOk_Click'}),
    ]
    emit(path('Dialogs', 'MoneyReasonForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'MoneyReasonForm', 'Form', dialog('Reason', 480, 278), ctl)


def choice_reason_form():
    ctl = [
        C('Label', 'lblPrompt', None, (16, 14), (428, 56), text=''),
        label('lblChoice', None, 16, 76, 'Choose *'),
        C('ComboBox', 'cboChoice', None, (16, 96), (428, 23), DropDownStyle=DDL),
        label('lblReason', None, 16, 128, 'Reason *'),
        C('TextBox', 'txtReason', None, (16, 148), (428, 90), Multiline='true', ScrollBars='ScrollBars.Vertical', MaxLength='500'),
        C('Label', 'lblError', None, (16, 244), (210, 40), text=''),
        C('Button', 'btnCancel', None, (232, 252), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnOk', None, (328, 252), (116, 32), text='Save', events={'Click': 'btnOk_Click'}),
    ]
    emit(path('Dialogs', 'ChoiceReasonForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'ChoiceReasonForm', 'Form', dialog('Choose', 460, 298), ctl)


def cancel_membership_form():
    ctl = [
        C('Label', 'lblIntro', None, (16, 14), (528, 40), text=''),
        C('RadioButton', 'optAll', None, (16, 58), text='Cancel the whole membership (it ends today)', auto=True, Checked='true', events={'CheckedChanged': 'opt_CheckedChanged'}),
        C('RadioButton', 'optFuture', None, (16, 82), text='Cancel only the renewal paid ahead', auto=True),
        C('Panel', 'pnlPeriods', None, (16, 112), (528, 150), AutoScroll='true', BorderStyle=BORDER),
        C('CheckBox', 'chkKeepOwed', None, (16, 268), text='Keep the unpaid amount as owed', auto=True),
        C('Label', 'lblEntries', None, (16, 294), (528, 58), text='', **SUB),
        C('CheckBox', 'chkWithdraw', None, (16, 356), text='Withdraw from these events (unpaid fees cancelled)', auto=True, Checked='true', events={'CheckedChanged': 'chkWithdraw_CheckedChanged'}),
        C('CheckBox', 'chkRefundEntries', None, (16, 380), text='Refund event fees already paid', auto=True, Checked='true'),
        label('lblTotal', None, 16, 412, '', Font=BOLD),
        label('lblMethod', None, 300, 414, 'Given back as'),
        C('ComboBox', 'cboMethod', None, (392, 410), (152, 23), DropDownStyle=DDL),
        label('lblReason', None, 16, 440, 'Reason *'),
        C('TextBox', 'txtReason', None, (16, 460), (528, 70), Multiline='true', ScrollBars='ScrollBars.Vertical', MaxLength='500'),
        C('Label', 'lblError', None, (16, 536), (290, 44), text=''),
        C('Button', 'btnCancel', None, (312, 544), (90, 32), text='Close', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnOk', None, (408, 544), (136, 32), text='Cancel membership', events={'Click': 'btnOk_Click'}),
    ]
    emit(path('Dialogs', 'CancelMembershipForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'CancelMembershipForm', 'Form', dialog('Cancel membership', 560, 592), ctl)


def date_reason_form():
    ctl = [
        C('Label', 'lblPrompt', None, (16, 14), (428, 56), text=''),
        label('lblDate', None, 16, 76, 'Date *'),
        C('DateTimePicker', 'dtpDate', None, (16, 96), (200, 23), Format='DateTimePickerFormat.Short'),
        label('lblReason', None, 16, 128, 'Reason *'),
        C('TextBox', 'txtReason', None, (16, 148), (428, 90), Multiline='true', ScrollBars='ScrollBars.Vertical', MaxLength='500'),
        C('Label', 'lblError', None, (16, 244), (210, 40), text=''),
        C('Button', 'btnCancel', None, (232, 252), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnOk', None, (328, 252), (116, 32), text='Save', events={'Click': 'btnOk_Click'}),
    ]
    emit(path('Dialogs', 'DateReasonForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'DateReasonForm', 'Form', dialog('Date', 460, 298), ctl)


def inventory_item_form():
    ctl = [
        label('lblName', None, 16, 14, 'Item name *'),
        C('TextBox', 'txtName', None, (16, 34), (368, 23), MaxLength='200'),
        label('lblCategory', None, 16, 66, 'Category'),
        C('ComboBox', 'cboCategory', None, (16, 86), (368, 23)),
        label('lblThreshold', None, 16, 118, 'Reorder when stock is at or below *'),
        C('NumericUpDown', 'numThreshold', None, (16, 138), (170, 23), Maximum='new decimal(100000)'),
        label('lblOpening', None, 214, 118, 'Opening stock'),
        C('NumericUpDown', 'numOpening', None, (214, 138), (170, 23), Maximum='new decimal(100000)'),
        C('Label', 'lblError', None, (16, 170), (368, 40), text=''),
        C('Button', 'btnCancel', None, (196, 214), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnSave', None, (292, 214), (92, 32), text='Save', events={'Click': 'btnSave_Click'}),
    ]
    emit(path('Dialogs', 'InventoryItemForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'InventoryItemForm', 'Form', dialog('Inventory item', 400, 260), ctl)


def stock_movement_form():
    ctl = [
        C('Label', 'lblItem', None, (16, 14), (368, 20), text='', Font=BOLD),
        label('lblType', None, 16, 44, 'Movement *'),
        C('ComboBox', 'cboType', None, (16, 64), (200, 23), DropDownStyle=DDL, events={'SelectedIndexChanged': 'cboType_SelectedIndexChanged'}),
        label('lblQuantity', None, 228, 44, 'Quantity *'),
        C('NumericUpDown', 'numQuantity', None, (228, 64), (156, 23), Minimum='new decimal(-100000)', Maximum='new decimal(100000)', events={'ValueChanged': 'numQuantity_ValueChanged'}),
        C('Label', 'lblHint', None, (16, 92), (368, 34), text='', **SUB),
        label('lblDate', None, 16, 130, 'Date *'),
        C('DateTimePicker', 'dtpDate', None, (16, 150), (200, 23), Format='DateTimePickerFormat.Short'),
        label('lblReason', None, 16, 182, 'Reason'),
        C('TextBox', 'txtReason', None, (16, 202), (368, 60), Multiline='true', ScrollBars='ScrollBars.Vertical', MaxLength='500'),
        C('Label', 'lblError', None, (16, 268), (368, 36), text=''),
        C('Button', 'btnCancel', None, (196, 308), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnSave', None, (292, 308), (92, 32), text='Save', events={'Click': 'btnSave_Click'}),
    ]
    emit(path('Dialogs', 'StockMovementForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'StockMovementForm', 'Form', dialog('Stock movement', 400, 354), ctl)


if __name__ == '__main__':
    promotion_tests(); tournaments(); retention(); inventory(); reports(); picker()
    event_form(); add_athletes(); results_form(); collect_form(); money_reason_form(); choice_reason_form(); date_reason_form()
    cancel_membership_form(); inventory_item_form(); stock_movement_form()
    print('lab 2 designers written')
