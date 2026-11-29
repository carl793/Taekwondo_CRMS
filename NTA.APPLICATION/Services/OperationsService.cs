using NTA.APPLICATION.Common;
using NTA.APPLICATION.Models;
using NTA.DOMAIN.Common;
using NTA.DOMAIN.Licensing;
using NTA.INFRASTRUCTURE.data;

namespace NTA.APPLICATION.Services;

/// <summary>
/// Business Management → Operations: the Admin's two work queues in one place — denied
/// check-ins not yet overridden, and feedback still open. The actions themselves (override,
/// review, resolve) run through AttendanceService and FeedbackService, so the rules are shared.
/// </summary>
public sealed class OperationsService : ServiceBase
{
    public OperationsService(CrmsDatabases databases, UserSession session) : base(databases, session) { }

    /// <summary>Pending override requests (however old) and open feedback.</summary>
    public OperationsQueue Queue()
    {
        if (!CanReadAsAdmin(Features.Operations)) return new OperationsQueue();
        var denied = new AttendanceService(Databases, Session)
            .List(new AttendanceFilter { Status = AttendanceDisplayStatuses.OverridePending })
            .Where(r => r.OverrideRequested)
            .ToList();
        var open = new FeedbackService(Databases, Session)
            .List(new FeedbackFilter())
            .Where(f => f.IsOpen)
            .ToList();
        return new OperationsQueue { DeniedCheckIns = denied, OpenFeedback = open };
    }
}
