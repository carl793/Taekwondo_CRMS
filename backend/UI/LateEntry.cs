using NTA.APPLICATION.Common;
using NTA.APPLICATION.Services;
using NTA_CRMS.Dialogs;

namespace NTA_CRMS.UI;

/// <summary>
/// A payment received more than 7 days ago needs an Admin and a reason. Asks an Admin for the
/// reason before saving; anyone else gets the service's explanation when they save.
/// </summary>
internal static class LateEntry
{
    /// <summary>False = the Admin cancelled. <paramref name="reason"/> is null when none is needed.</summary>
    public static bool Ask(IWin32Window owner, AppServices services, DateOnly receivedOn, out string? reason)
    {
        reason = null;
        if (receivedOn >= AppClock.Today.AddDays(-PaymentService.LateDays) || !services.Session.IsAdmin) return true;
        reason = ReasonPromptForm.Ask(owner, "Payment recorded late",
            $"This payment was received on {AppClock.FormatDate(receivedOn)}, more than {PaymentService.LateDays} days ago, so it changes a past period's revenue. " +
            "Reason * (e.g. paper receipts entered after a power outage)", "Record it");
        return reason is not null;
    }
}
