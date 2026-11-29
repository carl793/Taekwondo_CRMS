"""Emits WinForms .Designer.cs files (designer-compatible) from compact layout specs."""
import os

INIT_TYPES = {'NumericUpDown', 'DataGridView'}
CONTAINERS = {'Panel', 'GroupBox', 'FlowLayoutPanel', 'TabControl', 'TabPage'}


class C:
    def __init__(self, type_, name, parent=None, loc=None, size=None, text=None, auto=False, events=None, **props):
        self.type, self.name, self.parent = type_, name, parent
        self.loc, self.size, self.text, self.auto = loc, size, text, auto
        self.events = events or {}
        self.props = props


def cs_str(s):
    return '"' + s.replace('\\', '\\\\').replace('"', '\\"').replace('\n', '\\r\\n') + '"'


def emit(path, ns, cls, kind, root_props, controls):
    lines = []
    w = lines.append
    w(f'namespace {ns};')
    w('')
    w(f'partial class {cls}')
    w('{')
    w('    private System.ComponentModel.IContainer components = null;')
    w('')
    w('    protected override void Dispose(bool disposing)')
    w('    {')
    w('        if (disposing && (components != null))')
    w('        {')
    w('            components.Dispose();')
    w('        }')
    w('        base.Dispose(disposing);')
    w('    }')
    w('')
    region = 'Windows Form Designer generated code' if kind == 'Form' else 'Component Designer generated code'
    w(f'    #region {region}')
    w('')
    w('    private void InitializeComponent()')
    w('    {')
    for c in controls:
        w(f'        {c.name} = new {c.type}();')
    containers = [c for c in controls if c.type in CONTAINERS]
    for c in controls:
        if c.type in INIT_TYPES:
            w(f'        ((System.ComponentModel.ISupportInitialize){c.name}).BeginInit();')
    for c in containers:
        w(f'        {c.name}.SuspendLayout();')
    w('        SuspendLayout();')

    tab_counter = {}
    for c in controls:
        w('        // ')
        w(f'        // {c.name}')
        w('        // ')
        if c.type in CONTAINERS:
            for child in [x for x in controls if x.parent == c.name]:
                w(f'        {c.name}.Controls.Add({child.name});')
        if c.auto:
            w(f'        {c.name}.AutoSize = true;')
        for k, v in c.props.items():
            w(f'        {c.name}.{k} = {v};')
        if c.loc:
            w(f'        {c.name}.Location = new Point({c.loc[0]}, {c.loc[1]});')
        w(f'        {c.name}.Name = "{c.name}";')
        if c.size:
            w(f'        {c.name}.Size = new Size({c.size[0]}, {c.size[1]});')
        key = c.parent or '<root>'
        tab_counter[key] = tab_counter.get(key, -1) + 1
        w(f'        {c.name}.TabIndex = {tab_counter[key]};')
        if c.text is not None:
            w(f'        {c.name}.Text = {cs_str(c.text)};')
        for ev, handler in c.events.items():
            w(f'        {c.name}.{ev} += {handler};')

    w('        // ')
    w(f'        // {cls}')
    w('        // ')
    w('        AutoScaleDimensions = new SizeF(7F, 15F);')
    w('        AutoScaleMode = AutoScaleMode.Font;')
    for k, v in root_props.items():
        w(f'        {k} = {v};')
    for child in [x for x in controls if x.parent is None]:
        w(f'        Controls.Add({child.name});')
    w(f'        Name = "{cls}";')
    for c in controls:
        if c.type in INIT_TYPES:
            w(f'        ((System.ComponentModel.ISupportInitialize){c.name}).EndInit();')
    for c in containers:
        w(f'        {c.name}.ResumeLayout(false);')
        w(f'        {c.name}.PerformLayout();')
    w('        ResumeLayout(false);')
    w('        PerformLayout();')
    w('    }')
    w('')
    w('    #endregion')
    w('')
    for c in controls:
        w(f'    private {c.type} {c.name};')
    w('}')
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with open(path, 'w', encoding='utf-8', newline='\r\n') as f:
        f.write('\n'.join(lines) + '\n')


# ---------------------------------------------------------------- shared pieces

RIGHT = 'AnchorStyles.Top | AnchorStyles.Right'
BOTTOM_RIGHT = 'AnchorStyles.Bottom | AnchorStyles.Right'
BOTTOM_LEFT = 'AnchorStyles.Bottom | AnchorStyles.Left'
DDL = 'ComboBoxStyle.DropDownList'
FC = 'FilterChanged'
MUTED = 'Color.FromArgb(98, 112, 120)'
BOLD = 'new Font("Segoe UI", 9F, FontStyle.Bold)'


def lbl(name, parent, x, y, text, **kw):
    return C('Label', name, parent, (x, y), text=text, auto=True, **kw)


def filt_combo(name, parent, x, w, handler=FC):
    return C('ComboBox', name, parent, (x, 22), (w, 23), DropDownStyle=DDL, events={'SelectedIndexChanged': handler})


def filt_date(name, parent, x, handler=FC):
    return C('DateTimePicker', name, parent, (x, 22), (130, 23), Format='DateTimePickerFormat.Short',
             ShowCheckBox='true', Checked='false', events={'ValueChanged': handler})


def list_tab_frame(toolbar, actions, grid_events, toolbar_h=58, extra_bottom=None):
    """grid (Fill) + optional extra bottom panel + actions (Bottom) + toolbar (Top), added in dock-safe order."""
    ctls = [C('DataGridView', 'grid', None, (0, toolbar_h), (1080, 400), Dock='DockStyle.Fill', events=grid_events)]
    if extra_bottom:
        ctls += extra_bottom
    ctls.append(C('Panel', 'pnlActions', None, (0, 504), (1080, 46), Dock='DockStyle.Bottom'))
    ctls.append(C('Panel', 'pnlToolbar', None, (0, 0), (1080, toolbar_h), Dock='DockStyle.Top'))
    return ctls + toolbar + actions


def count_label(parent='pnlActions'):
    return C('Label', 'lblCount', parent, (840, 12), (236, 23), text='', Anchor=RIGHT,
             TextAlign='ContentAlignment.MiddleRight', ForeColor=MUTED)
