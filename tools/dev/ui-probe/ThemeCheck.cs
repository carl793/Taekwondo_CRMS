using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

/// <summary>
/// Dark mode switched while the app runs (2026-12-06): the main window, with several modules opened (one shown, the
/// others kept off the window), is switched through its settings menu to the other theme and back. After each switch
/// no control may still carry a colour that belongs only to the theme it left, the choice must be saved, and pictures
/// of three screens are kept (switch-dark-*, switch-light-*).
/// </summary>
static class ThemeCheck
{
    const BindingFlags Any = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;

    static object Field(object o, string name) => o.GetType().GetField(name, Any)!.GetValue(o)!;

    public static string Run(Assembly desk, object services)
    {
        var lookType = desk.GetType("NTA_CRMS.UI.Theme.Look", true)!;
        object Current() => lookType.GetProperty("Current", Any)!.GetValue(null)!;
        bool Dark() => (bool)lookType.GetProperty("Dark", Any)!.GetValue(Current())!;
        HashSet<int> Tokens(object look) => lookType.GetFields(BindingFlags.Public | BindingFlags.Instance)
            .Where(f => f.FieldType == typeof(Color)).Select(f => (Color)f.GetValue(look)!).Where(c => c.A > 0).Select(c => c.ToArgb()).ToHashSet();
        var prefs = (string)desk.GetType("NTA_CRMS.UI.Theme.UiPreferences", true)!.GetProperty("FilePath", Any)!.GetValue(null)!;

        using var form = (Form)Activator.CreateInstance(desk.GetType("NTA_CRMS.MainForm", true)!, Any, null, [services, null], null)!;
        form.StartPosition = FormStartPosition.Manual;
        form.ShowInTaskbar = false;
        form.Location = new Point(-6000, -6000);
        form.Size = new Size(1366, 768);
        form.Show();
        var navigate = form.GetType().GetMethod("Navigate", Any)!;
        var open = ((List<Button>)Field(form, "_open")).ToDictionary(b => b.Name);
        var views = (System.Collections.IDictionary)Field(form, "_views");
        void Go(string nav)
        {
            navigate.Invoke(form, [open[nav]]);
            var waited = Stopwatch.StartNew();
            do Lab1Probe.Pump(300); while (Busy(form) && waited.Elapsed.TotalSeconds < 40);
            Lab1Probe.Pump(500);
        }
        foreach (var nav in new[] { "btnNavPayments", "btnNavDevelopment", "btnNavBusiness", "btnNavReports", "btnNavDashboard" })
            if (open.ContainsKey(nav)) Go(nav);

        var menu = (ToolStripMenuItem)Field(form, "mnuDarkMode");
        var report = new List<string>();
        foreach (var target in new[] { !Dark(), Dark() })
        {
            var before = Tokens(Current());
            menu.Checked = target;   // as a click on the menu item does (CheckOnClick)
            var waited = Stopwatch.StartNew();
            do Lab1Probe.Pump(150); while (Dark() != target && waited.Elapsed.TotalSeconds < 10);
            Lab1Probe.Pump(800);
            if (Dark() != target) throw new Exception($"the look did not switch to {(target ? "dark" : "light")}");
            var saved = File.ReadAllText(prefs);
            if (!saved.Contains(target ? "\"dark\"" : "\"light\"")) throw new Exception("the choice was not saved: " + saved);
            var gone = before.Except(Tokens(Current())).ToHashSet();
            var left = new List<string>();
            Scan(form, gone, left);
            foreach (Control view in views.Values) if (view.Parent is null) Scan(view, gone, left);
            if (left.Count > 0) throw new Exception($"after switching to {(target ? "dark" : "light")}, {left.Count} colour(s) of the old theme remain: " + string.Join(" | ", left.Take(12)));
            var name = target ? "dark" : "light";
            foreach (var (nav, shot) in new[] { ("btnNavDashboard", "dashboard"), ("btnNavReports", "reports"), ("btnNavPayments", "payments") })
                if (open.ContainsKey(nav))
                {
                    Go(nav);
                    Lab2Probe.Shoot(form, $"switch-{name}-{shot}");
                }
            report.Add($"to {name}: no old colours left in {views.Count} module(s), saved");
        }
        form.Close();
        return string.Join("; ", report);
    }

    static bool Busy(Control c) => c.UseWaitCursor || c.Controls.Cast<Control>().Any(Busy);

    static void Scan(Control c, HashSet<int> gone, List<string> left)
    {
        void Look(string what, Color color)
        {
            if (!color.IsEmpty && color.A > 0 && gone.Contains(color.ToArgb())) left.Add($"{Path(c)}.{what} {ColorTranslator.ToHtml(color)}");
        }
        Look("BackColor", c.BackColor);
        Look("ForeColor", c.ForeColor);
        if (c is DataGridView grid)
        {
            Look("BackgroundColor", grid.BackgroundColor);
            Look("GridColor", grid.GridColor);
            foreach (var (name, style) in new[] { ("Cells", grid.DefaultCellStyle), ("Headers", grid.ColumnHeadersDefaultCellStyle) })
            {
                Look(name + ".BackColor", style.BackColor);
                Look(name + ".ForeColor", style.ForeColor);
                Look(name + ".SelectionBackColor", style.SelectionBackColor);
                Look(name + ".SelectionForeColor", style.SelectionForeColor);
            }
            return;
        }
        if (c is LinkLabel link) Look("LinkColor", link.LinkColor);
        foreach (Control child in c.Controls) Scan(child, gone, left);
    }

    static string Path(Control c)
    {
        var parts = new List<string>();
        for (var x = c; x is not null && parts.Count < 4; x = x.Parent) parts.Add(x.Name is { Length: > 0 } n ? n : x.GetType().Name);
        parts.Reverse();
        return string.Join("/", parts);
    }
}
