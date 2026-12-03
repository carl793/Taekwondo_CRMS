using NTA_CRMS.UI;
using NTA_CRMS.UI.Theme;

namespace NTA_CRMS.Dialogs;

/// <summary>
/// Record payment (spec 4.2) as a dialog, for the screens that take one payment and go back: the
/// promotion-test and tournament "Pay" buttons. It holds the same payment counter the Payments tab
/// keeps open (<see cref="Views.Payments.PaymentCounter"/>): the same fields, calculations and checks.
/// </summary>
public partial class RecordPaymentForm : Form
{
    private RecordPaymentForm(AppServices services, Guid? athleteId, string? chargeType, Guid? chargeId)
    {
        InitializeComponent();
        Skin.Attach(this);
        counter.Start(services, dialogMode: true);
        counter.Begin(athleteId, chargeType, chargeId);
        if (athleteId is not null && chargeId is not null) counter.LockAthlete();   // this athlete's fee: the payee is fixed
        AcceptButton = counter.SaveButton;
        CancelButton = counter.CloseButton;
        counter.Saved += (_, _) =>
        {
            DialogResult = DialogResult.OK;
            Close();
        };
        Shown += (_, _) => counter.FocusInput();
    }

    /// <summary>Returns true if a payment was saved. Optionally preselects athlete, charge type or an open charge.</summary>
    internal static bool Open(IWin32Window owner, AppServices services, Guid? athleteId = null, string? chargeType = null, Guid? chargeId = null)
    {
        using var form = new RecordPaymentForm(services, athleteId, chargeType, chargeId);
        return form.ShowDialog(owner) == DialogResult.OK;
    }
}
