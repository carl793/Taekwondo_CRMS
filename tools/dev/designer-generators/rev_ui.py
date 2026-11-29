"""Designer file for Business Management -> Revenue."""
import os, sys
sys.path.insert(0, os.path.dirname(__file__))
from designer_gen import C, emit, lbl, RIGHT, DDL, FC, MUTED
import lab1_ui as base

FILL, TOP, BOTTOM = base.FILL, base.TOP, base.BOTTOM
WHITE, BORDER, CARD_PAD, TITLE_FONT, SUB, TAB_ROOT = base.WHITE, base.BORDER, base.CARD_PAD, base.TITLE_FONT, base.SUB, base.TAB_ROOT
flabel, combo, button, path, header = base.flabel, base.combo, base.button, base.path, base.header


def date(name, parent, x):
    return C('DateTimePicker', name, parent, (x, 22), (120, 23), Format='DateTimePickerFormat.Short',
             ShowCheckBox='true', Checked='false', events={'ValueChanged': 'Date_ValueChanged'})


def revenue():
    ctl = [
        C('Panel', 'pnlCard', None, (0, 8), (1080, 552), Dock=FILL, BackColor=WHITE, BorderStyle=BORDER, Padding=CARD_PAD),
        C('DataGridView', 'grid', 'pnlCard', (16, 250), (1046, 248), Dock=FILL),
        C('Panel', 'pnlActions', 'pnlCard', (16, 498), (1046, 44), Dock=BOTTOM),
        C('Label', 'lblCount', 'pnlActions', (0, 14), text='', auto=True, **SUB),
        C('Panel', 'pnlView', 'pnlCard', (16, 210), (1046, 40), Dock=TOP),
        C('Label', 'lblView', 'pnlView', (0, 12), text='Show', auto=True, **SUB),
        C('ComboBox', 'cboView', 'pnlView', (44, 8), (240, 23), DropDownStyle=DDL, events={'SelectedIndexChanged': FC}),
        C('Label', 'lblViewHint', 'pnlView', (298, 12), text='', auto=True, **SUB),
        C('FlowLayoutPanel', 'flpTiles', 'pnlCard', (16, 122), (1046, 88), Dock=TOP, WrapContents='false',
          Padding='new Padding(0, 4, 0, 4)'),
        C('Panel', 'pnlToolbar', 'pnlCard', (16, 64), (1046, 58), Dock=TOP),
        flabel('lblPeriod', 'pnlToolbar', 0, 'Period'),
        combo('cboPeriod', 'pnlToolbar', 0, 130, 'cboPeriod_SelectedIndexChanged'),
        flabel('lblFrom', 'pnlToolbar', 142, 'Received from'),
        date('dtpFrom', 'pnlToolbar', 142),
        flabel('lblTo', 'pnlToolbar', 274, 'To'),
        date('dtpTo', 'pnlToolbar', 274),
        flabel('lblType', 'pnlToolbar', 406, 'Charge type'),
        combo('cboType', 'pnlToolbar', 406, 160),
        flabel('lblMethod', 'pnlToolbar', 578, 'Payment type'),
        combo('cboMethod', 'pnlToolbar', 578, 120),
        flabel('lblStaff', 'pnlToolbar', 710, 'Recorded by'),
        combo('cboStaff', 'pnlToolbar', 710, 170),
        button('btnClear', 'pnlToolbar', 950, 20, 96, 'Clear filters', 'btnClear_Click', h=27),
    ] + header('pnlCard', 'Revenue', '')
    emit(path('Views', 'Business', 'RevenueTab.Designer.cs'), 'NTA_CRMS.Views.Business', 'RevenueTab', 'UserControl', TAB_ROOT, ctl)


if __name__ == '__main__':
    revenue()
    print('revenue designer written')
