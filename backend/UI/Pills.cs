using System.Runtime.CompilerServices;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.UI;

/// <summary>
/// A row of filter pills (one selected), drawn as the version 3 segmented control: a raised track with
/// the chosen pill carved in sage. The track is a plain FlowLayoutPanel from the designer; the pills are
/// made here. In the classic look they are ordinary buttons, the chosen one in bold.
/// </summary>
internal static class Pills
{
    private sealed class Box(object? value)
    {
        public object? Value { get; } = value;
    }

    private sealed class State
    {
        public object? Selected;
        public Action<object?>? Changed;
    }

    private static readonly ConditionalWeakTable<FlowLayoutPanel, State> States = new();

    /// <summary>
    /// Fills <paramref name="track"/> with one pill per option and selects <paramref name="selected"/>.
    /// <paramref name="compact"/>: the smaller pills of a graph's own filter.
    /// </summary>
    public static void Set(FlowLayoutPanel track, IEnumerable<(object? Value, string Text)> options, object? selected, Action<object?> changed, bool compact = false)
    {
        var state = States.GetValue(track, _ => new State());
        state.Selected = selected;
        state.Changed = changed;
        track.SuspendLayout();
        foreach (var old in track.Controls.OfType<Button>().ToList()) old.Dispose();
        var size = compact ? 8.25f : 8.75f;
        var heavy = SkinFonts.Ui(size, UiWeight.ExtraBold);
        foreach (var (value, text) in options)
        {
            var pill = new Button
            {
                Text = text,
                Tag = new Box(value),
                UseMnemonic = false,
                AutoSize = false,
                Height = Skin.Px(track, compact ? 26 : 30),
                Margin = new Padding(Skin.Px(track, compact ? 1 : 2), 0, Skin.Px(track, compact ? 1 : 2), 0),
                Font = SkinFonts.Ui(size, UiWeight.SemiBold),
                TabStop = true
            };
            pill.Width = TextRenderer.MeasureText(text, heavy, new Size(int.MaxValue, int.MaxValue), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + Skin.Px(track, compact ? 20 : 30);
            if (Skin.On) Skin.SetRole(pill, Role.Segment);
            else UiKit.Secondary(pill);
            var chosen = value;
            pill.Click += (_, _) => Select(track, chosen, raise: true);
            track.Controls.Add(pill);
        }
        if (Skin.On) Skin.SetRole(track, Role.Track);
        track.ResumeLayout(true);
        Sync(track, state);
    }

    /// <summary>Selects the pill for <paramref name="value"/>; with <paramref name="raise"/>, tells the screen.</summary>
    public static void Select(FlowLayoutPanel track, object? value, bool raise = false)
    {
        var state = States.GetValue(track, _ => new State());
        var changed = !Equals(state.Selected, value);
        state.Selected = value;
        Sync(track, state);
        if (!raise || !changed) return;
        GridPager.ToStartNear(track);   // another view or filter: its lists start at page 1
        state.Changed?.Invoke(value);
    }

    public static object? Selected(FlowLayoutPanel track) => States.TryGetValue(track, out var s) ? s.Selected : null;

    private static void Sync(FlowLayoutPanel track, State state)
    {
        foreach (var pill in track.Controls.OfType<Button>())
        {
            var on = pill.Tag is Box box && Equals(box.Value, state.Selected);
            if (Skin.On) Skin.Pressed(pill, on);
            else pill.Font = new Font(pill.Font, on ? FontStyle.Bold : FontStyle.Regular);
        }
    }
}
