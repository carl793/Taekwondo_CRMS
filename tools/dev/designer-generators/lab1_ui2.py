"""Designer files for the review-round changes: Operations (override requests), Configuration
(automatic emails), the automatic-email editor and the override review dialog."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from designer_gen import C, emit, lbl, RIGHT, DDL, MUTED
import lab1_ui as base   # shared helpers (importing it no longer regenerates anything)

FILL, TOP, BOTTOM, LEFT = base.FILL, base.TOP, base.BOTTOM, base.LEFT
WHITE, BORDER, CARD_PAD, TITLE_FONT, SUB, TAB_ROOT = base.WHITE, base.BORDER, base.CARD_PAD, base.TITLE_FONT, base.SUB, base.TAB_ROOT
button, path, dialog_root, field = base.button, base.path, base.dialog_root, base.field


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
        C('Label', 'lblDeniedTitle', 'pnlDeniedHeader', (0, 0), text='Override requests', auto=True, Font=TITLE_FONT),
        C('Label', 'lblDeniedHint', 'pnlDeniedHeader', (1, 26), (496, 38),
          text='Denied check-ins that staff asked an Admin to let in. Approve lets the athlete in; Reject keeps them out. The entry itself stays Denied.',
          Anchor='AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right', **SUB),
    ]
    emit(path('Views', 'Business', 'OperationsTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'OperationsTab', 'UserControl', TAB_ROOT, ctl)


def configuration():
    ctl = [
        C('Panel', 'pnlCard', None, (0, 8), (1080, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlCard', (16, 80), (1046, 418), Dock=FILL,
          events={'CellDoubleClick': 'grid_CellDoubleClick', 'CurrentCellChanged': 'grid_CurrentCellChanged'}),
        C('Panel', 'pnlActions', 'pnlCard', (16, 498), (1046, 44), Dock=BOTTOM),
        C('Label', 'lblReach', 'pnlActions', (0, 4), (740, 36), text='', **SUB),
        button('btnToggle', 'pnlActions', 756, 8, 140, 'Turn off', 'btnToggle_Click'),
        button('btnEdit', 'pnlActions', 906, 8, 140, 'Edit', 'btnEdit_Click'),
        C('Panel', 'pnlToolbar', 'pnlCard', (16, 12), (1046, 68), Dock=TOP),
        C('Label', 'lblTitle', 'pnlToolbar', (0, 0), text='Automatic emails', auto=True, Font=TITLE_FONT),
        C('Label', 'lblHint', 'pnlToolbar', (1, 26), (860, 40),
          text='Each email has a trigger: what makes the system draft it, and when. Drafts are never sent automatically: staff review and send each one in Leads → Emails.',
          Anchor='AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right', **SUB),
        button('btnAdd', 'pnlToolbar', 896, 4, 150, 'Add email', 'btnAdd_Click'),
    ]
    emit(path('Views', 'Business', 'ConfigurationTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'ConfigurationTab', 'UserControl', TAB_ROOT, ctl)


def automatic_email():
    ml = dict(Multiline='true', ScrollBars='ScrollBars.Vertical', AcceptsReturn='true')
    ctl = [
        lbl('lblName', None, 20, 14, 'Email name *'), field('txtName', 20, 34, 430, MaxLength='100'),
        lbl('lblTrigger', None, 20, 66, 'Drafted when *'), field('cboTrigger', 20, 86, 300, 'ComboBox', DropDownStyle=DDL),
        lbl('lblDays', None, 334, 66, 'Days *'),
        C('NumericUpDown', 'numDays', None, (334, 86), (116, 23), Minimum='new decimal(new int[] { 1, 0, 0, 0 })', Maximum='new decimal(new int[] { 90, 0, 0, 0 })',
          Value='new decimal(new int[] { 1, 0, 0, 0 })'),
        C('Label', 'lblTriggerText', None, (20, 114), (430, 22), text='', ForeColor=MUTED),
        C('CheckBox', 'chkActive', None, (20, 138), (300, 22), text='On (drafted automatically)'),
        lbl('lblSubject', None, 20, 166, 'Subject *'), field('txtSubject', 20, 186, 430, MaxLength='200'),
        lbl('lblBody', None, 20, 216, 'Message *'),
        C('TextBox', 'txtBody', None, (20, 236), (430, 290), **ml),
        lbl('lblPreview', None, 470, 14, 'Preview (sample values)'),
        C('TextBox', 'txtPreview', None, (470, 34), (430, 492), ReadOnly='true', BackColor='Color.FromArgb(244, 246, 246)', **ml),
        C('Label', 'lblPlaceholders', None, (20, 532), (880, 36), text='', ForeColor=MUTED),
        C('Label', 'lblError', None, (20, 568), (640, 40), text=''),
        C('Button', 'btnReset', None, (20, 610), (190, 32), text='Use default wording', events={'Click': 'btnReset_Click'}),
        C('Button', 'btnSave', None, (706, 610), (100, 32), text='Save', events={'Click': 'btnSave_Click'}),
        C('Button', 'btnCancel', None, (812, 610), (88, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
    ]
    root = dialog_root(920, 656, 'Automatic email')
    root.pop('AcceptButton')   # Enter adds a new line in the message
    emit(path('Dialogs', 'AutomaticEmailForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'AutomaticEmailForm', 'Form', root, ctl)


def override_review():
    ctl = [
        C('Label', 'lblInfo', None, (20, 16), (420, 100), text=''),
        lbl('lblReason', None, 20, 122, 'Your reason * (saved with your decision)'),
        C('TextBox', 'txtReason', None, (20, 142), (420, 64), Multiline='true', MaxLength='500'),
        C('Label', 'lblError', None, (20, 210), (420, 36), text=''),
        C('Button', 'btnApprove', None, (20, 252), (160, 32), text='Approve: let in', events={'Click': 'btnApprove_Click'}),
        C('Button', 'btnReject', None, (186, 252), (130, 32), text='Reject', events={'Click': 'btnReject_Click'}),
        C('Button', 'btnCancel', None, (340, 252), (100, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
    ]
    root = dialog_root(460, 300, 'Review override request')
    root.pop('AcceptButton')
    emit(path('Dialogs', 'OverrideReviewForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'OverrideReviewForm', 'Form', root, ctl)


for fn in (operations, configuration, automatic_email, override_review):
    fn()
print('designers written')
