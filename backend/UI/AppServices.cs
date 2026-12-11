using NTA.APPLICATION.Common;
using NTA.APPLICATION.Services;
using NTA.APPLICATION.Sync;
using NTA_CRMS.Infrastructure;

namespace NTA_CRMS.UI;

/// <summary>
/// Composition root for one signed-in session at one workstation. Screens receive this and call
/// services; they never create DbContexts or touch entities directly.
/// </summary>
internal sealed class AppServices
{
    public AppServices(Workstation workstation, UserSession session)
    {
        Workstation = workstation;
        Session = session;
        var databases = workstation.Databases;
        CloudSync = workstation.Sync;
        Leads = new LeadService(databases, session);
        Trials = new TrialService(databases, session);
        Emails = new EmailQueueService(databases, session);
        Athletes = new AthleteService(databases, session);
        Attendance = new AttendanceService(databases, session);
        Payments = new PaymentService(databases, session);
        Feedback = new FeedbackService(databases, session);
        Dashboard = new DashboardService(databases, session);
        AthleteRecords = new AthleteRecordService(databases, session);
        Operations = new OperationsService(databases, session);
        AuditLogs = new AuditLogService(databases, session);
        People = new PeopleService(databases, session);
        Catalog = new CatalogService(databases, session);
        Configuration = new ConfigurationService(databases, session);
        Revenue = new RevenueService(databases, session);
        PromotionTests = new PromotionTestService(databases, session);
        Tournaments = new TournamentService(databases, session);
        Refunds = new RefundService(databases, session);
        Retention = new RetentionService(databases, session);
        Insights = new RetentionInsightsService(databases, session);
        Campaigns = new CampaignService(databases, session);
        Inventory = new InventoryService(databases, session);
        Reports = new ReportService(databases, session);
        EmailSender = new EmailSendingService(databases, session, workstation.Cloud, workstation.Licences);
        Branches = new BranchManagementService(databases, session, workstation.Cloud, workstation.Licences);
        Photos = new PhotoService(databases, session, workstation.Cloud, workstation.Licences);
    }

    public Workstation Workstation { get; }
    public UserSession Session { get; }
    public CloudSyncService CloudSync { get; }
    public LeadService Leads { get; }
    public TrialService Trials { get; }
    public EmailQueueService Emails { get; }
    public AthleteService Athletes { get; }
    public AttendanceService Attendance { get; }
    public PaymentService Payments { get; }
    public FeedbackService Feedback { get; }
    public DashboardService Dashboard { get; }
    public AthleteRecordService AthleteRecords { get; }
    public OperationsService Operations { get; }
    public AuditLogService AuditLogs { get; }
    public PeopleService People { get; }
    public CatalogService Catalog { get; }
    public ConfigurationService Configuration { get; }
    public RevenueService Revenue { get; }
    public PromotionTestService PromotionTests { get; }
    public TournamentService Tournaments { get; }
    public RefundService Refunds { get; }
    public RetentionService Retention { get; }
    public RetentionInsightsService Insights { get; }
    public CampaignService Campaigns { get; }
    public InventoryService Inventory { get; }
    public ReportService Reports { get; }
    public EmailSendingService EmailSender { get; }
    public BranchManagementService Branches { get; }
    public PhotoService Photos { get; }
}
