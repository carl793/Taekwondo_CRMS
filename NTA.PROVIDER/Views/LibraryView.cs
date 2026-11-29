using NTA.APPLICATION.Provider;

namespace NTA.PROVIDER.Views;

/// <summary>
/// The Library ("Steam library" for CRMS features): pick a tier on the left, then tick the feature
/// tiles that tier unlocks. Price and branch limit are edited under Tier details.
/// </summary>
public partial class LibraryView : UserControl
{
    private static readonly Color Unlocked = Color.FromArgb(226, 242, 232);
    private static readonly Color Locked = Color.FromArgb(236, 238, 239);

    private readonly LibraryService _library;
    private List<TierModel> _tiers = new();
    private bool _binding;

    internal LibraryView(LibraryService library)
    {
        _library = library;
        InitializeComponent();
    }

    /// <summary>Raised after a saved change (the shell recounts what is not yet published).</summary>
    public event Action? Changed;

    private TierModel? SelectedTier => lstTiers.SelectedIndex >= 0 && lstTiers.SelectedIndex < _tiers.Count ? _tiers[lstTiers.SelectedIndex] : null;

    public void LoadData(string? keepTier = null)
    {
        keepTier ??= SelectedTier?.Tier;
        _tiers = _library.Tiers();
        _binding = true;
        lstTiers.Items.Clear();
        foreach (var t in _tiers)
            lstTiers.Items.Add($"{t.DisplayName}  —  PHP {t.MonthlyPrice:#,##0}/mo  ·  {(t.MaxBranches?.ToString() ?? "unlimited")} branch(es)  ·  {t.EnabledFeatures} features  ·  {t.Tenants} tenant(s)");
        _binding = false;
        var index = Math.Max(0, _tiers.FindIndex(t => t.Tier == keepTier));
        if (_tiers.Count > 0) lstTiers.SelectedIndex = index;
    }

    private void lstTiers_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_binding || SelectedTier is not { } tier) return;
        numPrice.Value = Math.Min(numPrice.Maximum, tier.MonthlyPrice);
        chkUnlimited.Checked = tier.MaxBranches is null;
        numMaxBranches.Value = tier.MaxBranches ?? 1;
        numMaxBranches.Enabled = tier.MaxBranches is not null;
        txtDescription.Text = tier.Description ?? "";
        ShowTiles(tier);
    }

    private void ShowTiles(TierModel tier)
    {
        var tiles = _library.Library(tier.Tier);
        lblLibraryTitle.Text = $"{tier.DisplayName} — {tiles.Count(t => t.Enabled)} of {tiles.Count} features unlocked";
        flowTiles.SuspendLayout();
        flowTiles.Controls.Clear();
        foreach (var module in tiles.GroupBy(t => t.Module))
        {
            var header = new Label
            {
                Text = module.Key.ToUpperInvariant(),
                Font = new Font("Segoe UI", 8.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(98, 112, 120),
                AutoSize = false,
                Width = Math.Max(400, flowTiles.ClientSize.Width - 40),
                Height = 24,
                TextAlign = ContentAlignment.BottomLeft,
                Margin = new Padding(4, 10, 4, 2)
            };
            flowTiles.Controls.Add(header);
            flowTiles.SetFlowBreak(header, true);
            var last = (Control)header;
            foreach (var tile in module) flowTiles.Controls.Add(last = Tile(tier.Tier, tile));
            flowTiles.SetFlowBreak(last, true);
        }
        flowTiles.ResumeLayout();
    }

    private Panel Tile(string tier, FeatureTile feature)
    {
        var panel = new Panel
        {
            Size = new Size(260, 104),
            Margin = new Padding(4),
            BorderStyle = BorderStyle.FixedSingle,
            BackColor = feature.Enabled ? Unlocked : Locked
        };
        panel.Controls.Add(new Label
        {
            Text = feature.Name, Font = new Font("Segoe UI", 9.75F, FontStyle.Bold),
            Location = new Point(8, 6), Size = new Size(240, 20)
        });
        panel.Controls.Add(new Label
        {
            Text = feature.Description + (feature.MainOnly ? "  (Main branch only)" : ""),
            ForeColor = Color.FromArgb(70, 82, 90), Location = new Point(8, 28), Size = new Size(244, 44)
        });
        var toggle = new CheckBox
        {
            Text = feature.Enabled ? "Unlocked" : "Locked",
            Checked = feature.Enabled, Location = new Point(8, 74), AutoSize = true,
            Tag = feature.Code
        };
        toggle.CheckedChanged += (_, _) =>
        {
            var result = _library.SetFeature(tier, (string)toggle.Tag!, toggle.Checked);
            if (!result.Succeeded)
            {
                MessageBox.Show(this, result.ErrorText, "Library", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            toggle.Text = toggle.Checked ? "Unlocked" : "Locked";
            panel.BackColor = toggle.Checked ? Unlocked : Locked;
            var enabled = flowTiles.Controls.OfType<Panel>().SelectMany(p => p.Controls.OfType<CheckBox>()).Count(c => c.Checked);
            var total = flowTiles.Controls.OfType<Panel>().Count();
            lblLibraryTitle.Text = $"{SelectedTier?.DisplayName} — {enabled} of {total} features unlocked";
            Changed?.Invoke();
        };
        panel.Controls.Add(toggle);
        return panel;
    }

    private void chkUnlimited_CheckedChanged(object? sender, EventArgs e) => numMaxBranches.Enabled = !chkUnlimited.Checked;

    private void btnSaveTier_Click(object? sender, EventArgs e)
    {
        if (SelectedTier is not { } tier) return;
        var result = _library.UpdateTier(tier.Tier, numPrice.Value, chkUnlimited.Checked ? null : (int)numMaxBranches.Value, txtDescription.Text);
        if (!result.Succeeded)
        {
            MessageBox.Show(this, result.ErrorText, "Tier details", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return;
        }
        LoadData(tier.Tier);
        Changed?.Invoke();
    }
}
