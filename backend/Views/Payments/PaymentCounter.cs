using System.Drawing.Drawing2D;
using System.Globalization;
using NTA.APPLICATION.Common;
using NTA.APPLICATION.Lookups;
using NTA.APPLICATION.Models;
using NTA.APPLICATION.Services;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Services;
using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Views.Payments;

/// <summary>
/// The payment counter (version 3 design; spec 4.2): exactly what Record payment asks for, with the
/// same price, discount, amount-due and change calculations and the same checks. Pay one of the
/// athlete's open charges, or raise a new one priced from the club's list (membership renewal,
/// walk-in), optionally discounted. Change recalculates as you type; Save stays disabled while the
/// tendered amount is short. The service re-checks everything.
/// The Payments tab keeps one open beside its list; the Record payment dialog (opened from the
/// promotion-test and tournament screens) holds one too.
/// </summary>
public partial class PaymentCounter : UserControl
{
    /// <summary>The value of the display-only charge type shown while an open charge is being paid.</summary>
    private const string OpenChargeType = "open-charge";

    private AppServices _services = null!;
    private TenantLookups _lookups = null!;
    private bool _started;
    private bool _dialogMode;
    private string? _preferredChargeType;
    private Guid? _preferredChargeId;
    private PaymentContext? _context;
    private Guid? _contextFor;
    private bool _contextLoaded;
    /// <summary>The athlete's priced charge types (one per plan, then the fees) for a new charge.</summary>
    private List<ListOption> _types = new();
    /// <summary>The type chosen for a new charge, kept while an open charge is shown instead.</summary>
    private string? _typeKey;
    /// <summary>Set while the counter fills its own lists, so their change events don't run half-way.</summary>
    private bool _quiet;
    /// <summary>What the banner shows: an open charge being paid (sage, clay when overdue) or a note.</summary>
    private bool _paying;
    private bool _overdue;

    public PaymentCounter()
    {
        InitializeComponent();
    }

    /// <summary>A payment was saved (after the receipt message was shown).</summary>
    public event EventHandler? Saved;

    internal Button SaveButton => btnSave;

    internal Button CloseButton => btnCancel;

    /// <summary>Nothing started: no athlete chosen and nothing tendered.</summary>
    internal bool Idle => UiKit.SelectedGuid(cboAthlete) is null && LiveValue(numTendered) == 0;

    /// <summary>Fills the counter's fixed lists. Call once, then <see cref="Begin"/>.</summary>
    internal void Start(AppServices services, bool dialogMode = false)
    {
        _services = services;
        _dialogMode = dialogMode;
        pnlHead.Visible = !dialogMode;   // the dialog's own title says what it is
        btnCancel.Visible = dialogMode;
        UiKit.Primary(btnSave);
        UiKit.Secondary(btnNew, btnCancel);
        lblValidation.ForeColor = UiKit.Danger;
        if (Skin.On)
        {
            Skin.Icon(btnSave, Icons.Check);
            Skin.SetRole(pnlDue, Role.Carved);
            Skin.SetRole(lblDueCaption, Role.Eyebrow);
            Skin.SetRole(lblChangeCaption, Role.Eyebrow);
            Skin.SetRole(lblDueValue, Role.Title);
            Skin.SetRole(lblChangeValue, Role.Title);
            // The banner is painted here: a carved strip, sage while an open charge is being paid.
            Skin.SetRole(lblAutoFill, Role.Skip);
            lblAutoFill.Font = SkinFonts.Records(9.25f);
            lblAutoFill.Paint += PaintBanner;
            lblAutoFill.Resize += (_, _) => lblAutoFill.Invalidate();
            lblRecordedBy.Font = SkinFonts.Records(9f);
            lblValidation.Font = SkinFonts.Records(9f);
        }

        _lookups = services.Payments.LoadLookups();
        UiKit.MakeSearchable(cboAthlete);
        UiKit.Prompt(cboAthlete, "Select athlete (type to search)");
        UiKit.Prompt(cboChargeType, "Athlete first");   // fits the half-width box ("Pick the athlete payee first" was cut)
        UiKit.Bind(cboDiscount, ListOption.WithAll(_lookups.PromoOptions(AppClock.Today), "No discount"), null);   // until an athlete is picked
        UiKit.Bind(cboMethod, ListOption.FromCodes(PaymentMethods.All, m => m), PaymentMethods.Cash);
        dtpPaymentDate.MaxDate = DateTime.Today;
        dtpPaymentDate.Value = DateTime.Today;   // when the cash was actually received; editable
        dtpPaymentDate.ValueChanged += (_, _) => { DescribeCharge(); UpdateAmounts(); };
        lblRecordedBy.Text = $"Recorded by {services.Session.FullName}";
        _started = true;
    }

    /// <summary>
    /// Starts a payment: a new one (no athlete), one for an athlete (optionally preselecting a charge
    /// type), or one of their open charges. Also picks up athletes enrolled since the last one.
    /// </summary>
    internal void Begin(Guid? athleteId = null, string? chargeType = null, Guid? chargeId = null)
    {
        if (!_started) return;
        _preferredChargeType = chargeType;
        _preferredChargeId = chargeId;
        _contextLoaded = false;
        _ = numTendered.Value;   // takes in anything typed, so the reset below always lands
        numTendered.Value = 0;
        UiKit.Select(cboDiscount, null);
        UiKit.Select(cboMethod, PaymentMethods.Cash);
        dtpPaymentDate.MaxDate = DateTime.Today;
        dtpPaymentDate.Value = DateTime.Today;
        _quiet = true;
        try
        {
            // The list is filled again only when it changed (someone enrolled meanwhile); otherwise the athlete
            // is simply picked (speed, 2026-12-07: clicking an unpaid row refilled every name each time).
            var athletes = _services.Athletes.AthleteOptions();
            if (SameItems(cboAthlete, athletes)) UiKit.Select(cboAthlete, athleteId);
            else UiKit.Bind(cboAthlete, athletes, athleteId);
        }
        finally { _quiet = false; }
        LoadContext();
    }

    /// <summary>The box already lists exactly these options, in this order.</summary>
    private static bool SameItems(ComboBox combo, List<ListOption> options)
    {
        if (combo.Items.Count != options.Count) return false;
        for (var i = 0; i < options.Count; i++)
            if (!Equals(combo.Items[i], options[i])) return false;
        return true;
    }

    /// <summary>
    /// Paying a fee of one athlete (an event's Pay button): the athlete payee is shown but can't be changed
    /// (Angga, 2026-11-30). The service checks the charge belongs to the athlete anyway.
    /// </summary>
    internal void LockAthlete()
    {
        // A plain list, then disabled: it looks like the other fixed fields (a disabled typing box shows white).
        var keep = cboAthlete.SelectedItem;
        _quiet = true;
        try
        {
            cboAthlete.DropDownStyle = ComboBoxStyle.DropDownList;
            if (keep is not null) cboAthlete.SelectedItem = keep;
        }
        finally { _quiet = false; }
        cboAthlete.Enabled = false;
    }

    /// <summary>A charge of this athlete was voided or refunded elsewhere: if the counter holds them, it starts over with them.</summary>
    internal void Forget(Guid athleteId)
    {
        if (_contextLoaded && _contextFor == athleteId) Begin(athleteId);
    }

    /// <summary>Puts the cursor where the next thing is typed: the amount tendered, or the athlete.</summary>
    internal void FocusInput()
    {
        if (UiKit.SelectedGuid(cboAthlete) is null) cboAthlete.Focus();
        else
        {
            numTendered.Focus();
            numTendered.Select(0, numTendered.Text.Length);
        }
    }

    private bool IsNewCharge => cboCharge.SelectedItem is ListOption { Value: null };

    private ChargeTypeOption? SelectedType =>
        _context?.ChargeTypes.FirstOrDefault(t => t.Key == UiKit.SelectedCode(cboChargeType));

    /// <summary>The open charge chosen in "Pay for" (null for a new charge).</summary>
    private OpenChargeItem? OpenCharge =>
        UiKit.Selected(cboCharge)?.Value is Guid id ? _context?.OpenCharges.FirstOrDefault(c => c.ChargeId == id) : null;

    private void btnNew_Click(object? sender, EventArgs e)
    {
        Begin();
        cboAthlete.Focus();
    }

    private void cboAthlete_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_quiet) LoadContext();
    }

    private void LoadContext()
    {
        if (!_started) return;
        var athleteId = UiKit.SelectedGuid(cboAthlete);
        if (_contextLoaded && athleteId == _contextFor) return;
        _contextLoaded = true;
        _contextFor = athleteId;
        _context = athleteId is { } id && _services.Payments.GetContext(id) is { Succeeded: true } r ? r.Value : null;

        // "Pay for": a new charge, or one of the athlete's open (unpaid / overdue) charges.
        var payFor = new List<ListOption> { new(null, "New charge") };
        if (_context is not null)
            payFor.AddRange(_context.OpenCharges.Select(c => new ListOption(c.ChargeId, "Open charge: " + c.Label)));
        var preselect = _preferredChargeId is { } pc && _context?.OpenCharges.Any(c => c.ChargeId == pc) == true ? (object)pc : null;

        // One option per membership plan (current plan first) and per fee; preselect the requested type.
        _types = _context?.ChargeTypes.Select(t => new ListOption(t.Key, t.Label)).ToList() ?? new();
        _typeKey = _context?.ChargeTypes.FirstOrDefault(t => t.ChargeType == (_preferredChargeType ?? ChargeTypes.Membership))?.Key;

        _quiet = true;
        try
        {
            UiKit.Bind(cboCharge, payFor, preselect);
            if (cboCharge.SelectedIndex < 0) cboCharge.SelectedIndex = 0;
        }
        finally { _quiet = false; }
        ApplyChargeMode();
    }

    private void cboCharge_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (!_quiet) ApplyChargeMode();
    }

    private void cboChargeType_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (_quiet) return;
        if (IsNewCharge) _typeKey = UiKit.SelectedCode(cboChargeType);
        PriceCharge();
    }

    /// <summary>
    /// New charge: type / price / discount are editable, from the club's list. An open charge: they show
    /// the charge's own type and amount, fixed (its amount was set when the charge was raised).
    /// </summary>
    private void ApplyChargeMode()
    {
        var isNew = IsNewCharge;
        cboChargeType.Enabled = numPrice.Enabled = cboDiscount.Enabled = isNew;
        if (!isNew) UiKit.Select(cboDiscount, null);
        _quiet = true;
        try
        {
            if (isNew)
            {
                UiKit.Bind(cboChargeType, _types, _typeKey);
                if (cboChargeType.SelectedIndex < 0 && cboChargeType.Items.Count > 0) cboChargeType.SelectedIndex = 0;
            }
            else
            {
                var own = new List<ListOption>();
                if (OpenCharge is { } open) own.Add(new ListOption(OpenChargeType, open.Kind));
                UiKit.Bind(cboChargeType, own, OpenChargeType);
            }
        }
        finally { _quiet = false; }
        PriceCharge();
    }

    /// <summary>Pre-fills the club's price for the chosen type (staff may still edit it); an open charge shows its own amount.</summary>
    /// <summary>
    /// The discounts this athlete may use on the chosen charge (QA round, 2026-12-16): promos for everyone and those a
    /// running campaign sent them, minus once-per-person promos already used; membership-only promos for memberships.
    /// The choice is kept when it is still allowed. The save checks it again.
    /// </summary>
    private void OfferDiscounts()
    {
        var keep = UiKit.SelectedGuid(cboDiscount);
        var choices = _context is { } c
            ? OfferChoice.For(c.Offers, membershipCharge: SelectedType?.ChargeType == ChargeTypes.Membership)
            : ListOption.WithAll(_lookups.PromoOptions(AppClock.Today), "No discount");
        var quiet = _quiet;
        _quiet = true;
        try
        {
            if (!SameItems(cboDiscount, choices)) UiKit.Bind(cboDiscount, choices, keep);
            if (cboDiscount.SelectedIndex < 0) UiKit.Select(cboDiscount, null);
        }
        finally { _quiet = quiet; }
    }

    private void PriceCharge()
    {
        OfferDiscounts();
        var price = IsNewCharge ? SelectedType?.Price : OpenCharge?.Amount;
        numPrice.Value = price is { } p ? Math.Min(Math.Max(p, 0), numPrice.Maximum) : 0;
        DescribeCharge();
        UpdateAmounts();
    }

    private void DescribeCharge()
    {
        var text = "";
        _paying = false;
        _overdue = false;
        if (_context is null)
        {
            if (UiKit.SelectedGuid(cboAthlete) is null) text = "New payment: choose the athlete payee to see their open charges and the club's prices.";
        }
        else if (!IsNewCharge)
        {
            var open = OpenCharge;
            _paying = true;
            _overdue = open?.IsOverdue == true;
            text = "Paying an open charge: " + (open?.For ?? "") + (_overdue ? " (overdue)" : "");
        }
        else if (SelectedType is { } type)
        {
            if (type.Price is null)
                text = type.ChargeType == ChargeTypes.Membership
                    ? $"The {type.PlanName} plan has no price yet. An Admin sets it in Business Management → Catalog."
                    : $"No club price is set for this charge yet — enter the price.";
            else if (type.ChargeType == ChargeTypes.Membership && type.DurationMonths is { } months)
            {
                var (start, end) = MembershipRules.RenewalPeriod(_context.MembershipExpiry, UiKit.ToDateOnly(dtpPaymentDate), months);
                text = $"Renewal on the {type.PlanName} plan: covers {start:MMM d, yyyy} – {end:MMM d, yyyy} " +
                       (_context.MembershipExpiry > UiKit.ToDateOnly(dtpPaymentDate) ? "(added after the current expiry)" : "(starts on the received-at date)") +
                       (type.IsCurrentPlan || _context.MembershipPlanName is null ? "." : $". The athlete switches from {_context.MembershipPlanName} to {type.PlanName}.");
            }
            else
                text = "Price pre-filled from the club's price list — edit it if this charge differs.";
        }
        lblAutoFill.Text = text;
        lblAutoFill.Invalidate();
    }

    private void Amounts_Changed(object? sender, EventArgs e) => UpdateAmounts();

    private void Amount_KeyUp(object? sender, KeyEventArgs e) => UpdateAmounts();

    /// <summary>At the counter, Enter on the amount tendered saves (the dialog's Enter already does).</summary>
    private void numTendered_KeyDown(object? sender, KeyEventArgs e)
    {
        if (_dialogMode || e.KeyCode != Keys.Enter) return;
        e.SuppressKeyPress = true;
        UpdateAmounts();
        if (btnSave.Enabled) btnSave.PerformClick();
    }

    /// <summary>NumericUpDown only commits Value on leave — read the typed text for live updates.</summary>
    private static decimal LiveValue(NumericUpDown n) =>
        decimal.TryParse(n.Text, NumberStyles.Number, CultureInfo.CurrentCulture, out var v) ? v : n.Value;

    private decimal AmountDue()
    {
        if (IsNewCharge) return PaymentService.Quote(LiveValue(numPrice), UiKit.SelectedGuid(cboDiscount), _lookups).AmountDue;
        var chargeId = UiKit.Selected(cboCharge)?.Value as Guid?;
        return _context?.OpenCharges.FirstOrDefault(c => c.ChargeId == chargeId)?.Amount ?? 0;
    }

    private void UpdateAmounts()
    {
        if (!_started) return;
        var due = AmountDue();
        var tendered = LiveValue(numTendered);
        lblDueValue.Text = AppClock.FormatMoney(due);
        lblChangeValue.Text = AppClock.FormatMoney(Math.Max(0, PaymentRules.ComputeChange(due, tendered)));

        var noAthlete = UiKit.SelectedGuid(cboAthlete) is null;
        var problem = "";
        if (noAthlete) problem = "Select the athlete payee.";
        else if (due <= 0) problem = IsNewCharge ? "Enter the price of the charge." : "";
        else if (tendered > 0 && !PaymentRules.IsFullySettled(due, tendered))
            problem = $"Amount tendered is {AppClock.FormatMoney(due - tendered)} short. Partial payments are not allowed.";
        lblValidation.Text = problem;
        lblValidation.ForeColor = noAthlete ? UiKit.Muted : UiKit.Danger;   // an empty counter is not an error

        btnSave.Enabled = !noAthlete && due > 0 && PaymentRules.IsFullySettled(due, tendered);
    }

    private void btnSave_Click(object? sender, EventArgs e)
    {
        var owner = FindForm()!;
        var isNew = IsNewCharge;
        if (!LateEntry.Ask(owner, _services, UiKit.ToDateOnly(dtpPaymentDate), out var lateReason)) return;
        var result = _services.Payments.RecordPayment(new PaymentFormModel
        {
            AthleteId = UiKit.SelectedGuid(cboAthlete),
            ExistingChargeId = isNew ? null : UiKit.Selected(cboCharge)?.Value as Guid?,
            NewChargeType = isNew ? SelectedType?.ChargeType : null,
            MembershipPlanId = isNew ? SelectedType?.PlanId : null,
            NewChargeAmount = isNew ? LiveValue(numPrice) : null,
            PromoId = isNew ? UiKit.SelectedGuid(cboDiscount) : null,
            PaymentMethod = UiKit.SelectedCode(cboMethod),
            AmountTendered = LiveValue(numTendered),
            PaymentDate = UiKit.ToDateOnly(dtpPaymentDate),
            LateReason = lateReason
        });
        if (!UiKit.Check(owner, result)) return;

        var r = result.Value!;
        UiKit.ShowInfo(owner,
            $"Payment saved.\n\nAmount due: {AppClock.FormatMoney(r.AmountDue)}\nTendered: {AppClock.FormatMoney(r.AmountTendered)}\nChange due: {AppClock.FormatMoney(r.ChangeGiven)}" +
            (r.MembershipExtendedTo is { } until ? $"\n\nMembership extended to {until:MMM d, yyyy}." : "") +
            (r.PlanChangedTo is { } plan ? $"\nPlan changed to {plan}." : ""),
            "Payment recorded");
        Saved?.Invoke(this, EventArgs.Empty);
    }

    // ---- The banner -------------------------------------------------------------------------

    /// <summary>A carved strip: sage with a sage dot while an open charge is paid (a clay dot when it is overdue).</summary>
    private void PaintBanner(object? sender, PaintEventArgs e)
    {
        var c = lblAutoFill;
        var g = e.Graphics;
        var rect = new Rectangle(0, 0, c.Width, c.Height);
        Skin.Backdrop(c, g, rect);
        if (c.Text.Length == 0) return;
        var look = Look.Current;
        var s = Skin.Scale(c);
        var radius = 14 * s;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        if (_paying) Depth.Face(g, rect, radius, look.RowSelA, look.RowSelB);
        else Painters.Fill(g, rect, radius, look.Surface);
        Depth.Inner(g, rect, radius, look.InsetSm, s);
        var x = (int)Math.Round(14 * s);
        if (_paying)
        {
            var d = 8 * s;
            using var dot = new SolidBrush(_overdue ? look.Clay : look.Sage);
            g.FillEllipse(dot, x, (c.Height - d) / 2f, d, d);
            x += (int)Math.Round(d + 10 * s);
        }
        const TextFormatFlags flags = TextFormatFlags.Left | TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis;
        var width = Math.Max(10, c.Width - x - (int)Math.Round(12 * s));
        var height = Math.Min(c.Height, TextRenderer.MeasureText(g, c.Text, c.Font, new Size(width, int.MaxValue), flags).Height);
        var area = new Rectangle(x, (c.Height - height) / 2, width, height);
        TextRenderer.DrawText(g, c.Text, c.Font, area, _paying ? look.Ink : look.Ink2, flags);
    }
}
