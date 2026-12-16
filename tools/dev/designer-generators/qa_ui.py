"""Designer files for the QA revision round (2026-12-16): the offer editor, the campaign planner and the people list.
For NEW screens only: never regenerate a file that was edited in Visual Studio."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from designer_gen import C, emit, DDL, MUTED, BOLD
import lab1_ui as base
from lab2_ui import dialog, label

WHITE, BORDER = base.WHITE, base.BORDER
SUB = dict(ForeColor=MUTED)
ALL4 = 'AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right'
BOTTOM_LEFT = 'AnchorStyles.Bottom | AnchorStyles.Left'
BOTTOM_RIGHT = 'AnchorStyles.Bottom | AnchorStyles.Right'


def combo(name, parent, x, y, w, handler):
    return C('ComboBox', name, parent, (x, y), (w, 23), DropDownStyle=DDL, events={'SelectedIndexChanged': handler})


def date(name, parent, x, y, handler, check=False):
    props = dict(Format='DateTimePickerFormat.Short')
    if check:
        props.update(ShowCheckBox='true', Checked='false')
    return C('DateTimePicker', name, parent, (x, y), (150, 23), events={'ValueChanged': handler}, **props)


def number(name, parent, x, y, w, lo, hi, value, handler=None):
    events = {'ValueChanged': handler} if handler else None
    return C('NumericUpDown', name, parent, (x, y), (w, 23), events=events,
             Minimum=f'new decimal(new int[] {{ {lo}, 0, 0, 0 }})', Maximum=f'new decimal(new int[] {{ {hi}, 0, 0, 0 }})',
             Value=f'new decimal(new int[] {{ {value}, 0, 0, 0 }})')


def check(name, parent, x, y, text, handler=None):
    return C('CheckBox', name, parent, (x, y), text=text, auto=True, events={'CheckedChanged': handler} if handler else None)


# ============================================================== Catalog → Promos: the offer editor
def offer_form():
    ctl = [
        label('lblName', None, 20, 16, 'Offer name *'),
        C('TextBox', 'txtName', None, (20, 36), (520, 23), MaxLength='100', events={'TextChanged': 'Changed'}),
        label('lblKind', None, 20, 72, 'Kind of deal'),
        combo('cboKind', None, 20, 92, 250, 'Changed'),
        label('lblWho', None, 290, 72, 'Who can use it *'),
        combo('cboWho', None, 290, 92, 250, 'Changed'),
        label('lblType', None, 20, 128, 'Discount type *'),
        combo('cboType', None, 20, 148, 250, 'cboType_SelectedIndexChanged'),
        label('lblAmount', None, 290, 128, 'Percent off *'),
        number('numAmount', None, 290, 148, 120, 0, 1000000, 0, 'Changed'),
        label('lblFrom', None, 20, 184, 'Valid from'),
        date('dtpFrom', None, 20, 204, 'Changed', check=True),
        label('lblTo', None, 290, 184, 'Valid until'),
        date('dtpTo', None, 290, 204, 'Changed', check=True),
        check('chkMembershipOnly', None, 20, 244, 'Memberships only (enrolment and renewals; not fees or walk-ins)', 'Changed'),
        check('chkOncePerPerson', None, 20, 270, 'Once per person (each athlete can use it one time)', 'Changed'),
        label('lblInShort', None, 20, 304, 'In short', Font=BOLD),
        C('Label', 'lblSummary', None, (20, 324), (520, 44), text=''),
        C('Label', 'lblHint', None, (20, 374), (520, 76), text='', **SUB),
        check('chkActive', None, 20, 456, 'Switched on (change it from the list)'),
        C('Label', 'lblError', None, (20, 484), (300, 52), text=''),
        C('Button', 'btnCancel', None, (330, 540), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnSave', None, (426, 540), (114, 32), text='Save offer', events={'Click': 'btnSave_Click'}),
    ]
    emit(base.path('Dialogs', 'OfferForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'OfferForm', 'Form', dialog('Offer', 560, 588), ctl)


# ============================================================== people: choose some, or see who matches
def people_list():
    ctl = [
        C('Label', 'lblIntro', None, (16, 14), (688, 36), text='', **SUB),
        label('lblSearch', None, 16, 56, 'Search'),
        C('TextBox', 'txtSearch', None, (16, 76), (220, 23), PlaceholderText='"Name"', events={'TextChanged': 'Filter_Changed'}),
        label('lblShow', None, 248, 56, 'Membership'),
        combo('cboShow', None, 248, 76, 170, 'Filter_Changed'),
        C('Button', 'btnAll', None, (430, 74), (150, 27), text='Select all matching', events={'Click': 'btnAll_Click'}),
        C('Button', 'btnClear', None, (586, 74), (118, 27), text='Clear selection', events={'Click': 'btnClear_Click'}),
        C('DataGridView', 'grid', None, (16, 110), (688, 384), Anchor=ALL4),
        C('Label', 'lblPicked', None, (16, 506), (480, 40), text='', Anchor=BOTTOM_LEFT, Font=BOLD),
        C('Button', 'btnCancel', None, (508, 512), (96, 32), text='Cancel', Anchor=BOTTOM_RIGHT, DialogResult='DialogResult.Cancel'),
        C('Button', 'btnOk', None, (610, 512), (94, 32), text='Use these', Anchor=BOTTOM_RIGHT, events={'Click': 'btnOk_Click'}),
    ]
    props = dialog('People', 720, 560, sizable=True)
    emit(base.path('Dialogs', 'PeopleListForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'PeopleListForm', 'Form', props, ctl)


# ============================================================== Retention Insights → plan a campaign (five steps)
def campaign_wizard():
    step = lambda name: C('Panel', name, None, (20, 82), (740, 476), Visible='false')
    ctl = [
        C('FlowLayoutPanel', 'flpSteps', None, (20, 14), (740, 34), WrapContents='false'),
        C('Label', 'lblStepHint', None, (20, 54), (740, 22), text='', **SUB),

        # 1 Basics
        step('pnlBasics'),
        label('lblBasis', 'pnlBasics', 0, 0, 'Why: the evidence this campaign answers *'),
        C('TextBox', 'txtBasis', 'pnlBasics', (0, 20), (740, 64), Multiline='true', ScrollBars='ScrollBars.Vertical', MaxLength='2000',
          PlaceholderText='"e.g. Report Oct 1 – Dec 15: renewal rate 61%, down from 78% the period before"'),
        label('lblName', 'pnlBasics', 0, 96, 'Campaign name *'),
        C('TextBox', 'txtName', 'pnlBasics', (0, 116), (440, 23), MaxLength='150'),
        label('lblGoal', 'pnlBasics', 0, 152, 'Goal (what counts as success) *'),
        combo('cboGoal', 'pnlBasics', 0, 172, 300, 'cboGoal_SelectedIndexChanged'),
        C('Label', 'lblGoalHint', 'pnlBasics', (316, 168), (424, 44), text='', **SUB),
        label('lblStart', 'pnlBasics', 0, 216, 'Starts'),
        date('dtpStart', 'pnlBasics', 0, 236, 'Dates_Changed'),
        label('lblEnd', 'pnlBasics', 170, 216, 'Ends (emails and offer)'),
        date('dtpEnd', 'pnlBasics', 170, 236, 'Dates_Changed'),
        label('lblMeasure', 'pnlBasics', 340, 216, 'Measure results for (days)'),
        number('numMeasure', 'pnlBasics', 340, 236, 90, 7, 120, 30),
        check('chkHoldOut', 'pnlBasics', 0, 280, 'Hold back a random 20% (no email, no offer) to compare with'),
        C('Label', 'lblBasicsHint', 'pnlBasics', (0, 312), (740, 60), text='', **SUB),

        # 2 Who
        step('pnlWho'),
        C('Label', 'lblFixed', 'pnlWho', (0, 0), (740, 60), text='', Visible='false'),
        C('RadioButton', 'optEveryone', 'pnlWho', (0, 0), text='Every active member', auto=True, events={'CheckedChanged': 'Who_Changed'}),
        C('RadioButton', 'optMembers', 'pnlWho', (0, 26), text='Members who match these rules', auto=True, events={'CheckedChanged': 'Who_Changed'}),
        C('Panel', 'pnlRules', 'pnlWho', (20, 52), (720, 172)),
        label('lblMembership', 'pnlRules', 0, 0, 'Membership'),
        combo('cboMembership', 'pnlRules', 0, 20, 220, 'Who_Changed'),
        number('numDays', 'pnlRules', 230, 20, 70, 1, 365, 30, 'Who_Changed'),
        label('lblDays', 'pnlRules', 306, 23, 'days'),
        label('lblPlan', 'pnlRules', 370, 0, 'Plan'),
        combo('cboPlan', 'pnlRules', 370, 20, 170, 'Who_Changed'),
        label('lblBelt', 'pnlRules', 550, 0, 'Belt'),
        combo('cboBelt', 'pnlRules', 550, 20, 170, 'Who_Changed'),
        label('lblAge', 'pnlRules', 0, 52, 'Age group'),
        combo('cboAge', 'pnlRules', 0, 72, 220, 'Who_Changed'),
        check('chkMinMonths', 'pnlRules', 0, 112, 'Members for at least', 'Who_Changed'),
        number('numMinMonths', 'pnlRules', 170, 110, 60, 1, 240, 12, 'Who_Changed'),
        label('lblMinMonths', 'pnlRules', 236, 113, 'months (loyalty)'),
        check('chkNoCheckIn', 'pnlRules', 370, 112, 'No check-in for at least', 'Who_Changed'),
        number('numNoCheckIn', 'pnlRules', 540, 110, 60, 3, 365, 14, 'Who_Changed'),
        label('lblNoCheckIn', 'pnlRules', 606, 113, 'days'),
        check('chkAtRisk', 'pnlRules', 0, 146, 'Only athletes flagged at risk', 'Who_Changed'),
        check('chkBirthday', 'pnlRules', 370, 146, 'Birthday in the month it starts', 'Who_Changed'),
        C('RadioButton', 'optLeads', 'pnlWho', (0, 232), text="Leads (people who asked but haven't joined)", auto=True, events={'CheckedChanged': 'Who_Changed'}),
        C('Panel', 'pnlLeads', 'pnlWho', (20, 256), (720, 48)),
        label('lblLeadStatus', 'pnlLeads', 0, 0, 'Status'),
        combo('cboLeadStatus', 'pnlLeads', 0, 20, 220, 'Who_Changed'),
        label('lblLeadSource', 'pnlLeads', 240, 0, 'Source'),
        combo('cboLeadSource', 'pnlLeads', 240, 20, 220, 'Who_Changed'),
        C('RadioButton', 'optChosen', 'pnlWho', (0, 314), text='Athletes I choose one by one', auto=True, events={'CheckedChanged': 'Who_Changed'}),
        C('Button', 'btnChoose', 'pnlWho', (20, 338), (150, 28), text='Choose people…', events={'Click': 'btnChoose_Click'}),
        C('Label', 'lblChosen', 'pnlWho', (180, 344), text='', auto=True),
        C('Panel', 'pnlCount', 'pnlWho', (0, 384), (740, 92)),
        C('Label', 'lblCount', 'pnlCount', (0, 6), (580, 22), text='', Font=BOLD),
        C('Button', 'btnSeeWho', 'pnlCount', (600, 0), (140, 28), text='See who…', events={'Click': 'btnSeeWho_Click'}),
        C('Label', 'lblWhoText', 'pnlCount', (0, 32), (740, 58), text='', **SUB),

        # 3 Offer
        step('pnlOffer'),
        label('lblOffer', 'pnlOffer', 0, 0, 'Offer (optional)'),
        combo('cboOffer', 'pnlOffer', 0, 20, 560, 'cboOffer_SelectedIndexChanged'),
        C('Button', 'btnNewOffer', 'pnlOffer', (572, 18), (168, 28), text='New offer…', events={'Click': 'btnNewOffer_Click'}),
        C('Label', 'lblOfferDetails', 'pnlOffer', (0, 58), (740, 120), text=''),
        C('Label', 'lblOfferHint', 'pnlOffer', (0, 190), (740, 140), text='', **SUB),

        # 4 Message
        step('pnlMessage'),
        label('lblSubject', 'pnlMessage', 0, 0, 'Email subject *'),
        C('TextBox', 'txtSubject', 'pnlMessage', (0, 20), (740, 23), MaxLength='300'),
        label('lblBody', 'pnlMessage', 0, 54, 'Email *'),
        C('TextBox', 'txtBody', 'pnlMessage', (0, 74), (740, 300), Multiline='true', ScrollBars='ScrollBars.Vertical', MaxLength='4000'),
        C('Label', 'lblFields', 'pnlMessage', (0, 384), (570, 80), text='', **SUB),
        C('Button', 'btnSuggested', 'pnlMessage', (580, 382), (160, 28), text='Use suggested wording', events={'Click': 'btnSuggested_Click'}),

        # 5 Review
        step('pnlReview'),
        C('TextBox', 'txtReview', 'pnlReview', (0, 0), (740, 476), Multiline='true', ReadOnly='true', ScrollBars='ScrollBars.Vertical'),

        C('Label', 'lblError', None, (20, 566), (440, 66), text=''),
        C('Button', 'btnCancel', None, (470, 592), (90, 32), text='Cancel', DialogResult='DialogResult.Cancel'),
        C('Button', 'btnBack', None, (566, 592), (90, 32), text='‹ Back', events={'Click': 'btnBack_Click'}),
        C('Button', 'btnNext', None, (662, 592), (98, 32), text='Next ›', events={'Click': 'btnNext_Click'}),
    ]
    emit(base.path('Dialogs', 'CampaignWizardForm.Designer.cs'), 'NTA_CRMS.Dialogs', 'CampaignWizardForm', 'Form', dialog('Plan a campaign', 780, 640), ctl)


if __name__ == '__main__':
    offer_form()
    people_list()
    campaign_wizard()
    print('qa designers written')
