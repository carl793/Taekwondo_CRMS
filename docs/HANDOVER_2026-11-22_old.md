> **SUPERSEDED on 2026-11-24 by docs/HANDOVER.md.** Kept only for history. It contains errors (for example the suggested PDF and chart libraries, and "belts are edit-only").

# NTA Athlete CRMS: Handover for a fresh session

**Status date:** 2026-11-22. This marks the end of Lab 1 (Basic tier) and its review rounds. Angga confirmed there are no open issues.

**Reader:** a new assistant session continuing with Lab 2 (Standard) and Lab 3 (Premium + branches). Read this whole file before doing anything.

**Companion docs:**
- `docs/Implementation_Plan_v2.md`: step table and status.
- `docs/System_Guide_v2.html`: the plain-language guide for Angga, also a private artifact at https://claude.ai/artifact/2SDpsYT1MQmfK881u6zvRR.
- `docs/Setup_Guide_v2.html`: servers, cloud DBs and secrets, also at https://claude.ai/artifact/L6AVk3kdN2UZESjjXzE6mP.

`docs/NTA_CRMS_System_Guide.md` is **outdated**: it describes v1, the dropped Tenant-Shared design. Ignore it.

Repo root: `C:\Users\63960\source\repos\`. It is **not a git repository**. Never commit, push or `git init` unless Angga asks.

---

## 0. Rules of engagement (how Angga wants the work done)

- **Accuracy and logic first.** He says "no hallucinations" and "ensure strong logic".
  - Verify claims against the code and the data before stating them.
  - When he reports a bug, look at the actual DB rows first. Example: "denied shows as allowed" turned out to be two athletes with the same name.
- **Guides must be click-by-click**: exact window, field, button and path. Markdown tables in .md files render badly for him, so give guides as **HTML pages**. Chat tables are fine.
- **Report fully after each build round.** List every decided adjustment, then confirm the existing flows still work (sync, navigation, locks, demo data) with **test counts**. Run the end-to-end harness and the UI probe (section 11).
- **Live tenant data:** any change to demo rows in tenant DBs needs his explicit OK first. Announce destructive or cloud-facing steps before running them.
- **Design latitude:** he allows adjustments "as long as the schema/architecture supports it". Report them.
- **Secrets:**
  - Never print secret values. Connection strings live only in User Secrets id `nta-crms-dev`.
  - He sets cloud passwords himself, through `set-cloud-secrets.cmd`.
  - Don't repeat personal details seen in screenshots.
- **Visuals:** no colour-coded statuses. Use plain text and grey chips. Colour only on buttons and dashboard cards. Grid headers have no selection highlight.
- **Sync is a manual button.** Never add timers or background polling.
- **Closed topics, don't raise again:**
  - Tenant B's Main branch is named "Kiazen TKD Main" on purpose (the club is "Kaizen"). It's not a typo.
  - Demo athletes' gender/name mismatches: deferred by Angga.
- **Open offers:** list repeated unanswered offers once at the end of a reply. Don't nag.
- He presents each lab for grading, about every 2 weeks, and checks every flow by hand.

## 1. The product in one paragraph

A WinForms CRMS for taekwondo clubs, built as a multi-tenant SaaS.
- **The same app on every PC.** Every club (tenant) installs the same desktop app (`backend`, NTA_CRMS).
- **Offline first.** Each branch PC has its own local SQL Server database and works offline.
- **Manual backup.** A **Sync to cloud** button pushes changes through **NTA.API** to the club's single cloud database (MonsterASP), which holds all of that club's branches.
- **Provider side.** The provider (Angga as super admin) runs the **Provider Console** (NTA.PROVIDER) on a **Master** DB, local plus cloud copy. Master holds tenants, subscriptions, branches, per-branch keys, tiers, features and tier→feature switches.
- **What each person sees** is decided by three locks: **tier** (plan), **branch type** (Main or not) and **role**.
- **Tiers (monthly):** Basic ₱0, Standard ₱999, Premium ₱2,799.
- **Demo mapping:** Tenant A = Basic (Lab 1), B = Standard (Lab 2), C = Premium with Main + 1 branch (Lab 3).

## 2. Environment (Angga's machine)

**Hardware:** Windows 11, about 8 GB RAM, often under 1 GB free. .NET 10, SQL Server 2025 Express, SSMS 21/22, Visual Studio. Claude's shell is **not elevated**, so it cannot start or stop services.

**Solution:** `backend/backend.slnx`, with six projects. Section 4 covers them.

**Local SQL instances** (Startup = Manual, max server memory **512 MB each**; 160 MB caused error 701, so never go below 512):

| Instance | Database |
|---|---|
| `.\NTA_MASTER` | `NTA_Master` (also hosts the test harnesses' throwaway `NTA_T_*` DBs) |
| `.\NTA_TENANTA` | `NTA_TenantA_Main` |
| `.\NTA_TENANTB` | `NTA_TenantB_Main` |
| `.\NTA_TENANTC` | `NTA_TenantC_Main` (Lab 3 Branch 2 will be a second DB here) |

`.\SQLEXPRESS` exists, is stopped and set to Manual; its old NTA DBs were deleted.

**Cloud (MonsterASP, EU, free tier, remote access enabled):**

| Cloud DB | Number |
|---|---|
| master_nta | (number in the MonsterASP panel) |
| tenanta_nta | (number in the MonsterASP panel) |
| tenantb_nta | (number in the MonsterASP panel) |
| tenantc_nta | (number in the MonsterASP panel) |

SSMS Registered Servers are organised in groups CloudDB and LocalDB.

**User Secrets** (id `nta-crms-dev`, file `%APPDATA%\Microsoft\UserSecrets\nta-crms-dev\secrets.json`). Key names only; never print the values.
- `ConnectionStrings:MasterLocal`, `ConnectionStrings:MasterCloud`, `ConnectionStrings:CloudTenantA|B|C`.
- `Workstations:0..2:Name` = "Tenant A - Main" / "Tenant B - Main" / "Tenant C - Main" (ASCII hyphen). Each has `Workstations:N:ConnectionString`; local strings use Connect Timeout=60.
- `Seed:DemoData` = true; `Seed:DevUserPassword` (the dev logins' password).
- `Sync:ApiBaseUrl` = http://localhost:5088.

**Tenants in Master** (all paid until 2027-01-01):

| Code | Club | Plan | Main branch |
|---|---|---|---|
| TENANT-A | Hwarang | Basic | "Main Branch" |
| TENANT-B | Kaizen | Standard | "Kiazen TKD Main" |
| TENANT-C | Katma | Premium | "RCG Katma Main" |

**Dev logins** (per tenant DB, password = `Seed:DevUserPassword`): `admin@nta.local`, `manager@nta.local`, `desk@nta.local`, `desk2@nta.local`.

**Run scripts (repo root):**
- `run-nta.cmd`: Release build of the solution, then starts the API on :5088 in a minimised window, then the CRMS app.
- `run-provider.cmd`: Release build and start of the Provider Console.
- `set-cloud-secrets.cmd` with `tools/set-cloud-secrets.ps1`: pastes cloud strings with hidden input, tests the connection, writes secrets.json directly with a backup.

**Tools:**
- `tools/fix-sql-memory.cmd`: one-time, self-elevating.
- `tools/clean-demo-data.ps1`: dry run by default; `-Apply` writes; backups go to `tools/backups/`.
- `tools/dev/`: test harnesses and designer generators (section 11).

## 3. Architecture v2 (accepted 2026-11-21)

**Superseded, never reintroduce:** the Tenant-Shared DB, the old DBs NTA_Dev_TenantShared / NTA_Dev_Branch_Main / NTA_MasterCRM, the old cloud db80650/51/52, and "multi-branch deferred". The files "NTA_CRMS_ERD (6).md" and "System Archiecture.drawio" are outdated. An **ERD v6** still has to be written.

### 3.1 Databases

- **A branch is exactly one DB**, with the full identical schema for every tier. The tier never changes the schema: upgrading flips switches, downgrading hides tabs and keeps the data.
- **One cloud DB per tenant** holds ALL of that tenant's branches. Rows are told apart by `BranchId`.
- **Master:** local (the source of truth, written by the Provider Console) plus a cloud copy, which NTA.API reads.

### 3.2 Ownership: the single-writer rule

The markers live in `NTA.DOMAIN/Entities/common/ISyncable.cs`.
- **`IMainOwned`** (club-wide, base class `ClubEntity`): written **only at the Main branch**. Other branches hold read-only copies.
  - Tables: Users, Branches, MembershipPlans, Promos, ChargeFees, BeltRanks, AgeCategories, WeightCategories, InquiryReasonTypes, RiskRuleConfigs, EmailTemplateConfigs, TenantAuditLogs.
- **`IBranchOwned`** (day-to-day, base class `BranchEntity`): written only by the branch in `BranchId`. `BranchId` is stamped automatically on insert and never edited.
  - Tables: Leads, TrialSessions, EmailLogs, Athletes, AttendanceRecords, Charges, Payments, FeedbackComplaints, AuditLogs, BeltPromotionRecords, TournamentEvents, TournamentRosters, RetentionFlags, EquipmentItems, EquipmentMovements.
- **Local-only:** the table `BranchLicenses` (branch identity, cached licence, DPAPI-protected key) and the column `User.LastLoginAt` (marked `[LocalOnly]`).
- **Enforced twice:**
  1. By `NTA.INFRASTRUCTURE/data/AuditSaveChangesInterceptor.cs` on every normal save. It also stamps BranchId and CreatedAt/UpdatedAt, and turns deletes into soft deletes.
  2. Server-side in `SyncEngine.Apply`. The API builds the writer from the key, never from the request.
- Catalog entries are switched off (IsActive), never deleted. Users with `BranchId = null` (Admins) can sign in at any branch.

### 3.3 Sync (manual)

**Pushing (works today):**
- `CloudSyncService.PushAsync` reads changed rows per table, parents first, through `SyncEngine.ReadChanges`. A row is pending when `SyncedAt IS NULL OR UpdatedAt > SyncedAt`.
- It posts one table per request to `POST api/sync/push` with header `X-Sync-Key`.
- The API applies the rows with an upsert by primary key, last write wins on UpdatedAt, plus the single-writer checks. The client then runs `MarkSynced`, which sets `SyncedAt = UpdatedAt` only for rows not edited since they were read, using raw SQL so UpdatedAt isn't bumped.
- Soft deletes travel like edits. Sync is schema-driven from the EF model: new tables and columns sync with no new mapping code.
- What gets pushed: Main pushes club-wide tables plus its own records. A non-main branch pushes only its own records (`SyncEngine` "tables this database pushes").

**Download (not built, Lab 3):** non-main branches must receive Main's club-wide rows from the cloud. There is **no pull endpoint yet**.

**Out-of-date cloud schema:** the API checks for pending cloud migrations, cached per connection string in a static `ConcurrentDictionary`. If any are pending it returns **409** with "Provider Console → Tenants → this club → Apply cloud schema". Nothing is lost; rows stay pending.

### 3.4 Licence, activation, sign-in

- **Branch key.** There is one key per branch. It serves as activation key, sync key and licence key. Issuing a new key revokes the old one. Master stores only its SHA-256 (`CompanySyncCredential.ApiKeyHash`); the PC stores the key DPAPI-encrypted in `BranchLicenses.ProtectedSyncKey`.
- **Activation** (`LicenceService`, `ActivationForm`): the key is checked through `GET api/licence`. The licence is saved locally, and Main gets default catalogs and dev users.
  - **A non-main key is refused on purpose** (`LicenceService`, the `!answer.IsMainBranch` guard) until Branch Management and download exist (Lab 3).
- **Sign-in:** first refresh the licence online (bounded wait; offline keeps the cached copy), then check the password against the branch's own `Users` table. Passwords are PBKDF2-SHA256 with 210,000 iterations (`Security/PasswordHasher.cs`).
- **Cached licence:** `BranchLicense` holds Tier, SubscriptionEndDate, IsSuspended, GrantedFeatures, BasicFeatures and MaxBranches. Because the rules use this cache, they work offline, and a lapse takes effect on schedule.
- **Lapse policy ("downgrade, not shutdown"):**
  - 14 days of grace after the end date, with everything working and a renew notice.
  - After that the tenant falls to Basic. Main keeps full Basic; Standard and Premium tabs become read-only; non-main branches become read-only.
  - A suspended tenant or deactivated branch gets read-only everywhere, but backups are still accepted. Only revoked keys get 401.
  - Renewal restores everything at the next sign-in.
- **Downgrade guard:** a downgrade is refused while active branches exceed the new tier's limit. Premium's MaxBranches is null (unlimited) until Angga sets a number.

### 3.5 The API (NTA.API, ASP.NET)

- Only two routes: `GET api/licence` and `POST api/sync/push`.
- `BranchKeyAuthenticator` turns the `X-Sync-Key` header into a company and branch, matching hash to hash against the cloud Master.
- The tenant cloud DB is found through `CompanyDatabase.CredentialKey`, the name of a connection string held in the API's own configuration. Cloud DB passwords live only there.
- **The desktop app never connects to cloud SQL directly.** The Provider Console writes the cloud Master directly, owner to owner.

### 3.6 Workstation profiles (demo on one laptop)

- Each `Workstations:N` profile = its own local server, DB, key and licence. The login dropdown appears only when there is more than one profile.
- **Start-up per workstation** (`backend/Infrastructure/Workstation.cs`, in the background while the login screen is shown):
  1. Migrate the DB.
  2. Read the identity and licence.
  3. At Main: insert-if-missing default catalogs.
  4. Seed demo data if `Seed:DemoData` is set and the DB is empty.
  5. Warm up the screens' queries.
- Lab 3 adds `Workstations:3` = "Tenant C - Branch 2", a second DB on `.\NTA_TENANTC`.

## 4. The six projects and their folders

Dependency direction: `backend` and `NTA.PROVIDER` → `NTA.APPLICATION` → `NTA.INFRASTRUCTURE` → `NTA.DOMAIN`. `NTA.API` → `NTA.INFRASTRUCTURE` + `NTA.DOMAIN`; it does not use APPLICATION. **Forms never touch DbContexts.** Logic lives in services; role checks live in services; audit rows are saved in the same unit of work.

**NTA.DOMAIN**: entities, constants, pure rules. No database.
- `Entities/master/*`: Company, CompanyDatabase, CompanySubscription, BranchDirectory, CompanySyncCredential, SystemLog, TierDefinition, Feature, TierFeature. Base class `MasterEntity : ISyncable`.
- `Entities/club/ClubEntities.cs`: `ClubEntity : IMainOwned` plus the 12 club-wide tables.
- `Entities/branch/BranchEntities.cs`: `BranchEntity : IBranchOwned` plus the 15 day-to-day tables. `AttendanceRecord.LetIn` is computed, not stored.
- `Entities/branch/BranchLicense.cs`.
- `Entities/common/`:
  - `DomainConstants.cs`: every status, role and type (section 6.3).
  - `Clock.cs`: a shared clock that the demo seeder can freeze.
  - `ISyncable.cs`: the markers plus `[LocalOnly]`.
  - `SubscriptionTiers.cs`.
- `Licensing/Features.cs`: the 22 feature codes (section 5).
- `Licensing/Entitlements.cs`: `Access(licence, feature, isMain, today)` returns Full / ReadOnly / None, plus `Status`.
- `Services/OperationalRules.cs`: MembershipRules (ComputeExpiry, RenewalPeriod, EffectiveStatus), PricingRules (Discount, IsPromoAvailable), PaymentRules (ComputeChange, IsFullySettled), ChargeRules (IsOverdue, DisplayStatus), CheckInRules (Evaluate, DisplayStatus), LeadRules, trial overdue.
- `Services/AthleteRules.cs`: categories, guardian for minors, validation.

**NTA.INFRASTRUCTURE**
- `data/BranchDbContext.cs`: all 28 branch tables with lengths, indexes and check constraints.
- `data/MasterCrmDbContext.cs`: the Master tables plus ASP.NET Identity tables, which hold the Provider super-admin accounts (local Master only, never synced).
- `data/AuditSaveChangesInterceptor.cs`.
- `data/CrmsDatabases.cs`: short-lived contexts that know their branch identity. `Branch()` is a normal context; the sync context has no interceptor; `Migrate()`.
- `data/CrmsDbContextFactory.cs`: `EnableRetryOnFailure(3, 2s)`. **User transactions must run inside `db.Database.CreateExecutionStrategy().Execute(...)`.**
- `data/ModelBuilderConventions.cs`: soft-delete query filter on ISyncable, etc.
- `sync/SyncEngine.cs`, `sync/SyncContracts.cs`.
- `Migrations/Branch`, `Migrations/Master`: section 7.

**NTA.APPLICATION**
- `Services/`, one per area:
  - Data collection: Lead, Trial, EmailQueue, EmailAutomation, EmailTemplates, Athlete (+ RegistrationPayment, AthleteFormMapper), Attendance, Payment, Feedback.
  - Records and overview: Dashboard, AthleteRecord, Revenue.
  - Business Management: Operations, AuditLog, People, Catalog, Configuration.
  - Sign-in and base: Auth, and `ServiceBase`, with `CanRead`, `DenyWrite`, `Deny(role)`, `CanReadAsAdmin`, `DenyAdminWrite`, `Audit` (branch AuditLogs) and `ClubAudit` (TenantAuditLogs).
- `Models/`: LeadModels, AthleteModels, PaymentFeedbackModels, BusinessModels. These hold filters, list rows (`[Browsable(false)]` hides columns; `[DisplayName]` sets headers) and form models.
- `Common/`:
  - `UserSession.cs`: user, branch, licence; `CanRead`, `CanWrite`, `HasAtLeast`.
  - `OperationResult.cs`.
  - `ListOption.cs`: `ListOption(Value, Label)` plus the **`Labels`** class, which holds every human-readable label.
  - `AppClock.cs`: FormatMoney ₱, FormatDate "MMM d, yyyy", StartOfDayUtc, ToLocalDate.
- `Licensing/LicenceService.cs`, `Cloud/CloudApi.cs` (the only HTTP client), `Sync/CloudSyncService.cs`.
- `Lookups/TenantLookups.cs`: catalogs and staff loaded once per call; `FeeFor`, `Plan`, `PlanName`, `UserName`.
- `Seeding/ClubCatalogSeeder.cs`, `Seeding/DemoDataSeeder.cs`.
- `Provider/`: TenantAdminService, LibraryService, MasterSeeder, MasterSyncService, ProviderAuthService, MasterDatabases, ProviderModels.

**backend (NTA_CRMS, net10.0-windows WinForms)**
- `Program.cs`, `LoginForm.cs` (workstation dropdown), `MainForm.cs` (sidebar, `_routes`, `ApplyLock`, `OpenFeature`, sync button, licence notice).
- `Views/ModuleView.cs`: `ModuleTab(Caption, Feature, Create, MinimumRole)`. A tab with no screen yet shows `ComingSoonTab`.
- `Views/<Module>/<Tab>.cs` (+ `.Designer.cs`):
  - Dashboard/DashboardTab.
  - Leads/{LeadsTab, TrialBookingsTab, EmailsTab}.
  - Athletes/{RegistrationTab, AttendanceTab}.
  - Payments/{PaymentsTab, FeedbackTab}.
  - Development/AthleteRecordsTab.
  - Business/{OperationsTab, RevenueTab, CatalogTab, ConfigurationTab, PeopleTab, AuditLogsTab}.
- `Dialogs/`: ActivationForm, AthleteEditForm, AthleteProfileForm, AutomaticEmailForm, CatalogItemForm, CheckInForm, DateTimePromptForm, EmailReviewForm, LeadEditForm, LogFeedbackForm, OverrideReviewForm, PasswordResetForm, ReasonPromptForm, RecordPaymentForm, ResolveFeedbackForm, StaffEditForm.
- `UI/`:
  - `UiKit.cs`: palette; StyleGrid; Primary / Secondary / DangerButton; Bind / Select / Selected (which refuses an ambiguous typed label); ActionColumn; CheckedDate.
  - `DataTabBase.cs`: `Activate` → `InitializeFilters` once → `RefreshData`; `LoadAsync` runs off the UI thread and discards superseded loads; `Loading` guard; debounced search.
  - `AppServices.cs`: one instance of each service per session. `SyncCoordinator.cs`, `Warmup.cs`.
- `Infrastructure/`: `AppConfig.cs` (appsettings.json → appsettings.Local.json → User Secrets), `Workstation.cs`, `DpapiProtector.cs`.

**NTA.API**: `Program.cs`, `BranchKeyAuthenticator.cs`, `Controllers/LicenceController.cs`, `Controllers/SyncController.cs`.

**NTA.PROVIDER**
- `ProviderMainForm`: pages Library and Tenants, plus "Sync Master to cloud".
- `Views/LibraryView`: tiers, prices, branch limits, feature switches, Save tier.
- `Views/TenantsView`:
  - Tenant: New tenant, Change plan / renew, Suspend, Apply cloud schema.
  - Branch: Add branch, Deactivate branch.
  - Key: Issue new key, Revoke key.
- `Dialogs/`: NewTenantForm, SubscriptionForm, AddBranchForm, KeyIssuedForm.
- `Program.cs` migrates the local Master and runs `MasterSeeder` in the background behind the login.
- Not built yet: a Provider dashboard/BI page (tenants per tier, revenue, sync health from SystemLog).

## 5. Feature catalog and locks

There is one code per **tab**. The defaults come from `Features.cs`; the Library in Master is the source of truth afterwards. A new code reaches Master at the next Provider start-up (insert-if-missing), then reaches clubs after "Sync Master to cloud" at their next online sign-in.

| Code | Module | Tab | Min tier | Main-only |
|---|---|---|---|---|
| DASH.Dashboard | Dashboard | Dashboard | Basic | |
| LEADS.Leads | Leads & Inquiries | Leads | Basic | |
| LEADS.Trials | Leads & Inquiries | Trial Bookings | Basic | |
| LEADS.Emails | Leads & Inquiries | Emails | Basic | |
| ATH.Registration | Athletes | Registration | Basic | |
| ATH.Attendance | Athletes | Attendance | Basic | |
| PAY.Payments | Payments & Feedback | Payments | Basic | |
| PAY.Feedback | Payments & Feedback | Feedback & Complaints | Basic | |
| DEV.AthleteRecords | Development & Retention | Athlete Records | Basic | |
| DEV.PromotionTests | Development & Retention | Promotion Tests | Standard | |
| DEV.Tournaments | Development & Retention | Tournament Rosters | Standard | |
| DEV.Retention | Development & Retention | At-Risk & Retention | Standard | |
| DEV.Inventory | Development & Retention | Inventory | Standard | |
| BIZ.Operations | Business Management | Operations | Basic | |
| BIZ.Revenue | Business Management | Revenue | Basic | |
| BIZ.Catalog | Business Management | Catalog | Basic | yes |
| BIZ.Configuration | Business Management | Configuration | Basic | yes |
| BIZ.People | Business Management | People | Basic | yes |
| BIZ.AuditLogs | Business Management | Audit Logs | Basic | |
| BIZ.Branches | Business Management | Branch Management | Premium | yes |
| RPT.Reports | Reports | Reports | Standard | |
| RPT.Consolidation | Reports | Branch Consolidation | Premium | yes |

**The three locks:**
1. **Tier.** The Master switches, through the cached licence.
2. **Branch type.** Main-only features are hidden at other branches.
3. **Role.** `UserRoles.Rank`: DeskStaff 1 < Manager 2 < Admin 3. Admin includes Manager, and Manager includes DeskStaff.

Notes:
- Business Management is **Admin-only**: each of its tabs has `MinimumRole = Admin`, and the whole module is hidden from other roles.
- **Services re-check all locks.** Never rely on the menu alone.
- Menu behaviour: a module the tier excludes shows **locked**; a module blocked by branch or role is **hidden**; inside a module, tabs the person can't read are not shown.
- Reports (Standard) has no screen yet, so it shows as locked or "coming soon".

## 6. Database schema (branch DB)

Common columns:
- Every synced table: Guid PK, `CreatedAt`, `UpdatedAt`, `IsDeleted` (soft delete with a global query filter) and `SyncedAt`.
- Branch-owned tables also have `BranchId`.
- Decimals are (10,2). DateOnly is used for dates; DateTime is UTC.

### 6.1 Club-wide (Main writes)

- **User**: UserId, BranchId?, FullName, Email (unique, lowercased), PasswordHash, Role, IsActive, LastLoginAt [LocalOnly].
- **Branch**: BranchId, BranchName, Address?, IsMainBranch, IsActive.
- **MembershipPlan**: PlanId, Name, Price? (null until set), DurationMonths, IsActive.
- **Promo**: PromoId, Name, DiscountType (Percentage | FixedAmount), DiscountValue, ValidFrom?, ValidTo?, IsActive.
- **ChargeFee**: ChargeFeeId, ChargeType, Amount, IsActive. One per non-membership charge type.
- **BeltRank**: BeltRankId, Name, SortOrder (unique), RequiredSessions? (for Standard promotion eligibility).
- **AgeCategory**: Id, Name, MinAge, MaxAge. **WeightCategory**: Id, Name, MinWeight, MaxWeight (2 decimals, up to 999). Ranges may not overlap.
- **InquiryReasonType**: Id, Name, SortOrder, IsActive. "Other" is protected.
- **RiskRuleConfig**: RuleId, RuleType (= trigger kind; the index is non-unique), ThresholdValue (days).
- **EmailTemplateConfig**: TemplateId, TemplateType (a unique code, built-in or `Custom-xxxxxxxx`), Name?, IsActive (default true), TriggerRuleId? → its own RiskRuleConfig, Subject?, Body? (null = built-in default wording).
- **TenantAuditLog**: the club-wide audit (staff, catalog, configuration changes), written at Main.

### 6.2 Day-to-day (each branch writes its own)

- **Lead**: LeadId, FirstName, LastName, GuardianName?, ContactNumber?, Email?, Source, InquiryReasonId, InterestNotes?, Status, AssignedTo, ConvertedAthleteId?.
- **TrialSession**: TrialId, LeadId, ScheduledAt, Status, Notes?, BookedBy, RescheduledFromId?.
- **EmailLog**: EmailId, RecipientType (Lead | Athlete), RecipientId (polymorphic, not a FK), TemplateType, Status, Subject?, Body?, ReviewedBy?, SentAt?. Drafts are **never sent automatically**.
- **Athlete**:
  - Identity: AthleteId, FirstName, LastName, Birthdate, Gender, WeightKg, Specialization (Sparring | Poomsae | Both).
  - Contact: ContactNumber?, Email?, Address?, EmergencyContact?, GuardianName?, GuardianContactNumber?, EmailOptIn.
  - Classification: BeltRankId, WeightCategoryId?, AgeCategoryId?.
  - Membership: MembershipPlanId?, EnrollmentDate, MembershipStartDate?, MembershipExpiryDate?, MembershipStatus, LastPromotionDate?.
- **AttendanceRecord**:
  - AttendanceId, AthleteId, CheckInDateTime (UTC).
  - Status = the **system verdict** (Allowed | Denied), never changed. DenialReason?, RecordedBy.
  - Override columns: OverrideStatus? (Requested | Approved | Rejected), OverrideRequestedBy?, OverrideRequestNote? (250 chars), OverrideBy? (the deciding Admin), OverrideReason? (the Admin's reason).
- **Charge**:
  - ChargeId, AthleteId, ChargeType (Membership | WalkIn | PromotionTest | Tournament), Amount (net of discount), DiscountAmount, PromoId?.
  - Status is stored as Unpaid | Paid | Void. Overdue is derived: Unpaid and DueDate < today.
  - DueDate?: for membership charges, this is the **period start**.
  - MembershipPlanId? (the plan the period was bought on), StandardPrice? (the catalog price when raised).
- **Payment**: PaymentId, ChargeId, AmountDue, AmountTendered, ChangeGiven, PaymentMethod (Cash | Other), PaymentDate ("received at"), RecordedBy, IsVoided, VoidReason?, VoidedBy?.
  - A filtered unique index allows only **one live payment per charge**. There is an index on PaymentDate.
- **FeedbackComplaint**: FeedbackId, AthleteId? (null = anonymous), SubjectStaffId (never an Admin), Type, Description, Status, RecordedBy, ResolvedBy? (Admin), ResolutionNotes?, ResolvedAt?.
- **AuditLog**: AuditId, UserId, ActionType, EntityAffected, EntityId, Details? (1000 chars), Timestamp.
- **Standard tables** (exist, no screens yet):
  - **BeltPromotionRecord**: PromotionId, AthleteId, FromBeltRankId, ToBeltRankId, PromotionDate, RecordedBy.
  - **TournamentEvent**: TournamentId, Name, EventDate.
  - **TournamentRoster**: RosterId, TournamentId, AthleteId, FeeChargeId → Charge. Unique (TournamentId, AthleteId). PaymentStatus is derived from the fee charge.
  - **RetentionFlag**: FlagId, AthleteId, FlagReason, Status (Open | ActionTaken), ActionBy?, ActionNotes? (required when ActionTaken).
  - **EquipmentItem**: ItemId, ItemName, Category?, ReorderThreshold. **EquipmentMovement**: MovementId, ItemId, MovementType (In | Discard | Adjustment | Correction), Quantity (signed), Reason?, MovementDate, RecordedBy. Stock = the sum of movements.
- **BranchLicense** (local only): BranchLicenseId, CompanyId, CompanyCode, CompanyName, BranchId, BranchName, IsMainBranch, Tier, SubscriptionEndDate?, IsSuspended, GrantedFeatures (CSV), BasicFeatures (CSV), MaxBranches?, ProtectedSyncKey, ActivatedAt, RefreshedAt.

### 6.3 Constants (`DomainConstants.cs`)

- Roles DeskStaff/Manager/Admin; Genders Male/Female; Specializations Sparring/Poomsae/Both.
- MembershipStatuses: Active/Expired/Suspended.
  - Effective status: Suspended wins; otherwise Active only while **expiry > today**, so a membership is Expired ON its expiry date.
- LeadSources Facebook/Instagram/Telegram/WalkIn/Other; LeadStatuses New/Contacted/FollowUp/Converted/Lost.
- TrialStatuses Scheduled/Attended/NoShow/Rescheduled/Cancelled.
- EmailRecipientTypes Lead/Athlete; EmailStatuses Draft-PendingReview/Approved/Sent/Discarded.
- EmailTemplateTypes: LeadFollowUp, MembershipRenewal, AtRiskCheckIn, PromotionEligibility, TournamentReminder, TrialReminder, TrialNoShowFollowUp, AbsenceFollowUp.
- AttendanceStatuses Allowed/Denied. **AttendanceDisplayStatuses** (display only): Allowed / "Allowed (override)" / "Override pending" / Denied. OverrideStatuses Requested/Approved/Rejected.
- DenialReasons ExpiredMembership/UnpaidBalance/Both.
- ChargeTypes Membership/WalkIn/PromotionTest/Tournament; ChargeStatuses Unpaid/Paid/Void (+ display-only Overdue); PromoDiscountTypes Percentage/FixedAmount; PaymentMethods Cash/Other.
- FeedbackTypes Complaint/Suggestion/Compliment; FeedbackStatuses Pending/UnderReview/Resolved/Dismissed.
- RetentionFlagStatuses Open/ActionTaken; EquipmentMovementTypes In/Discard/Adjustment/Correction.
- RiskRuleTypes: TrialReminderLeadDays, TrialNoShowFollowUp, MembershipExpiringDays, NoAttendanceDays.
- AuditActions: Create, Update, ConvertLead, CheckInOverride (= override approved), PaymentVoid, ChargeVoid, FeedbackResolve, MembershipSuspend, MembershipReinstate, Activate, Deactivate, PasswordReset, OverrideRequest, OverrideReject, PriceChange, PaymentRecord.

### 6.4 Master DB

| Table | Fields |
|---|---|
| Company | CompanyId, CompanyCode, CompanyName, ContactEmail, IsActive |
| CompanyDatabase | ServerName, DatabaseName, **CredentialKey** (the name of the API config connection string, e.g. CloudTenantA), IsActive |
| CompanySubscription | Tier, MonthlyPrice (agreed at the start), StartDate, EndDate? (null = open-ended), IsActive (one active at a time) |
| BranchDirectory | BranchId, CompanyId, CompanyDatabaseId, BranchName, Address?, IsMainBranch, IsActive |
| CompanySyncCredential | CompanyId, BranchId, ApiKeyHash (SHA-256), KeyHint, IssuedAt, RevokedAt?, IsActive |
| SystemLog | CompanyId?, BranchId?, LogType, Status, Details?, Timestamp |
| TierDefinition | Tier, DisplayName, MonthlyPrice, MaxBranches?, Description?, SortOrder |
| Feature | Code, Module, Name, Description?, MainOnly, SortOrder |
| TierFeature | TierDefinitionId, FeatureId, IsEnabled |

The Identity tables in the local Master hold the super admins (local only).

## 7. Migrations

**Branch migrations:**
1. `20261121051548_InitialBranch`.
2. `20261122081759_AddEmailTemplateText`: Subject and Body on templates.
3. `20261122102105_OverrideRequestsAndEmailAutomation`:
   - Drops the unique RuleType index and adds Name and IsActive.
   - Adds the override request columns.
   - Backfill: OverrideBy set → Approved; only OverrideReason → Requested.
4. `20261122112643_RevenueTracking`:
   - Adds Charges.MembershipPlanId and StandardPrice, plus an index on Payments.PaymentDate.
   - Backfill: MembershipPlanId = the athlete's plan if its price equals the list price; else the only plan with that price; else the athlete's plan.

**Master migrations:** `20261121051555_InitialMaster`.

**How to add one:** run in `NTA.INFRASTRUCTURE`:

```
dotnet ef migrations add <Name> --context BranchDbContext --output-dir Migrations/Branch
```

The design-time factory never connects. For Master use `--context MasterCrmDbContext --output-dir Migrations/Master`.

**Rollout:**
- Local DBs migrate when their workstation opens.
- Each tenant cloud DB: Provider → Tenants → club → **Apply cloud schema**.
- The cloud Master is migrated by "Sync Master to cloud" (`cloud.Database.Migrate()`).
- Backfill SQL inside migrations runs identically on local and cloud, so no re-sync is needed.

**Current state (last checked 2026-11-22):** Tenant A and B local DBs are at RevenueTracking. Tenant C local was still at InitialBranch; it migrates the first time "Tenant C - Main" is opened. All three cloud DBs were reported working by Angga after the latest build.

## 8. Flows and routing

- **Screen → data.** A Tab or Dialog calls `AppServices.<Service>.<Method>`. The service checks the locks, validates and computes, then opens `Databases.Branch()` (a short-lived context) and calls SaveChanges. The interceptor stamps and guards; audit rows are written in the same save. The service returns a model or an `OperationResult`, and the grid binds it (`[Browsable(false)]` hides columns).
- **Navigation.** `MainForm._routes` maps sidebar buttons to `ModuleRoute(title, subtitle, tabs)`. `ApplyLock` decides between open, locked and hidden. `ModuleView` builds the TabControl from the tabs `VisibleTo(session)`. `DataTabBase.Activate` runs on every selection. `OpenFeature(code)` is used by dashboard cards and shortcuts.
- **Sign-in:** LoginForm → Workstation start-up → licence refresh (`GET api/licence`) or the cached copy → `AuthService.Login` → `UserSession` → `AppServices` → `MainForm`. At sign-in and when the Emails tab opens, `EmailAutomationService.GenerateDue` drafts due emails.
- **Sync:** Sync button → `SyncCoordinator` → `CloudSyncService.PushAsync` → for each table, `POST api/sync/push` → API: authenticate key → check the cloud schema (409 if stale) → `SyncEngine.Apply` → client `MarkSynced`. Pending count is shown once at start-up; there are no timers.
- **Provider:** edits go to the local Master; "Sync Master to cloud" pushes to the cloud Master through `MasterSyncService`, using the generic `SyncEngine`.

## 9. Business logic (as built, with decisions)

### 9.1 Leads, trials, emails
- A lead with a trial appears in BOTH Leads (Trial column) and Trial Bookings. After **Add lead**, the Leads tab clears every filter (status badge, search, source, reason, assignee) and selects the new row, so it can't be hidden. After an edit, the filters stay and the edited row stays selected. The footer says when filters hide rows (2026-11-23).
- Trial booking is inline on the Lead form. Lead → athlete conversion: `LeadService.ConvertToAthlete` uses `AthleteFormMapper` and `RegistrationPayment` (the first payment), sets the lead to Converted, and audits ConvertLead.
- Trial reminders, no-show follow-ups and other drafts come from the automatic-email engine. **Drafts only**: staff review, edit, approve, mark sent or discard them in Leads → Emails (`EmailQueueService`).
- **Automatic emails** (Configuration tab, Main-only, Admin):
  - Each email = an `EmailTemplateConfig` plus its own `RiskRuleConfig` trigger.
  - Trigger kinds (`EmailTemplates.Kinds`):

    | Kind | Days | Default |
    |---|---|---|
    | TrialReminderLeadDays | 1–14 before the trial | |
    | TrialNoShowFollowUp | an event, drafted when the trial is marked No-Show | |
    | MembershipExpiringDays | 1–60 | 3 |
    | NoAttendanceDays | 1–90 | 7 |

  - Built-in emails: TrialReminder, TrialNoShowFollowUp, MembershipRenewal, AbsenceFollowUp.
  - Admins add "Custom-xxxxxxxx" emails. Nothing is deleted, only switched on or off.
  - Default wording is stored as null, so it follows product updates.
  - Placeholders include {FirstName}, {LastName}, {ClubName}, {ExpiryDate}, {DaysLeft}, {PlanName}, {DaysAbsent} and trial values.
  - De-duplication: per booking; per membership period, using MembershipStartDate (a renewal moves it, which allows the next reminder); per absence, nothing drafted since the last let-in.
  - Athlete recipients need an Email and EmailOptIn. `ClubCatalogSeeder` links templates to rules at every Main start-up.
  - Standard kinds (at-risk, promotion eligibility, tournament reminder) come in Lab 2.

### 9.2 Registration and athletes
- **`AthleteFormMapper.Apply`:**
  - Derives the age and weight categories.
  - Requires a guardian under 18.
  - A new athlete can't be put on an inactive plan.
  - **Expiry = start + plan months, recomputed only when the athlete is new, or the start date or plan changed.** An edit such as a phone number keeps the paid expiry.
- **`RegistrationPayment`:** Quote = list price, promo discount and amount due. Payment must be in full, or "collect later" creates an Unpaid charge. The charge records MembershipPlanId and StandardPrice. The payment writes a PaymentRecord audit.
- **Athlete identity:**
  - Never look an athlete up by display name.
  - `AthleteService.AthleteOptions()` gives same-name athletes unique labels: "(enrolled <date> · …last4)".
  - `UiKit.Selected` returns null for an ambiguous typed label.
  - `CheckInForm` records `_previewFor`, the evaluated athlete's id.
- Suspend and reinstate are audited. Editing an existing athlete needs Manager or above.

### 9.3 Attendance (check-in)
- **Verdict:** `CheckInRules.Evaluate`. Membership Active and no overdue unpaid charge → Allowed; otherwise Denied with ExpiredMembership, UnpaidBalance or Both. It is re-evaluated at save time, and the time is always "now".
- **Once a day** (Angga, 2026-11-22; clubs train every day):
  - An athlete is **let in** (Allowed or Approved override) at most once per local calendar day. A second check-in is refused and records nothing.
  - A denied entry is not a check-in: the athlete may try again, for example after renewing.
  - The rule is enforced inside an execution-strategy transaction, with an `UPDLOCK, HOLDLOCK` range lock on the athlete's day (`AttendanceService.LetInOn`). Two desks at once yield exactly one check-in.
- **Override workflow:**
  - **Any role** may "Request override..." on a Denied entry: once per entry, never for a day the athlete was already let in, and only **one waiting request per athlete per day**.
  - **Admin only** reviews it (Operations tab or the Attendance "Review" link; `OverrideReviewForm`, reason required): Approve lets the athlete in, Reject keeps them out.
  - Approval is refused if the athlete was already let in that day ("Reject this request instead").
  - The stored Status stays Denied. `LetIn = Allowed || OverrideStatus == Approved`.
- **Displayed status** (`CheckInRules.DisplayStatus`), used in the Attendance list and filter, the dashboard's recent list and the profile history: "Allowed", "Allowed (override)", "Override pending", "Denied" (rejected or no request). The Operations queue filters on "Override pending".
- **CheckInForm:**
  - Preview first, with a neutral callout ("Entry will be ALLOWED — membership active (expires X)").
  - Allowed → "Check in". Denied → "Record denied entry" (danger style) plus "Request override...".
  - Already let in today → blocked, with "Already checked in today — not recorded again".
  - An earlier denied attempt today is shown as a note, including any waiting request.
- **Attendance tab:**
  - Table view: the status filter uses the displayed statuses, and the date filters apply. The footer shows the denied, by-override and pending counts.
  - Cards view: the status filter means **membership** status, and the date filters are hidden. You can check in from a card.

### 9.4 Payments
- **Charges:** each charge is paid **in full** in one payment; there are no partial payments. The service computes the amount due, the discount and the change; the form's figures are never trusted. Promos must be active and valid today.
- **Charge types a NEW charge may use** (`PaymentService.ChargeableTypes`):
  - Membership and WalkIn always.
  - PromotionTest needs `CanWrite(DEV.PromotionTests)`; Tournament needs `CanWrite(DEV.Tournaments)`.
  - **Open charges of any type can always be paid.** The filter also lists types already on record, so data is kept after a downgrade.
- **Renewal on any plan** (2026-11-22):
  - The form lists one option per active plan, plus the current plan even if it has been switched off. Option key `Membership:{planId}`; current plan first; others say "(switch from X)".
  - `PaymentFormModel.MembershipPlanId` chooses the plan.
  - Period = `MembershipRules.RenewalPeriod`: it **stacks onto an active membership** (start = current expiry) or starts on the received-at date after a lapse.
  - Afterwards the athlete's **start, plan and expiry describe the latest paid period**. A plan switch updates `Athlete.MembershipPlanId`, so the next renewal defaults to it.
  - The profile shows "until X (renewed ahead: the <plan> period starts Y)".
- **Price edits:** the price is editable by all roles (tournament fees vary). A price different from the catalog's (`StandardPrice`) writes **AuditLog PriceChange** and is flagged on Revenue.
- **Every payment writes AuditLog PaymentRecord** ("Payment recorded"): enrollment, conversion, renewal, fee or open charge. Details hold the label, amount, method, received date, tendered/change, period and plan change. Payments made before 2026-11-22 were not back-filled.
- **Void payment** (Admin, reason): the payment is kept with IsVoided; the charge returns to Unpaid; audited.
- **Void charge** (Admin; Unpaid charges only; raised in error): Status becomes Void. If it was the latest membership charge, the athlete returns to the **previous period's start and plan**, with expiry = min(voided period start, previous start + previous plan months). Audited.
- **Payments tab:** filters for status, type, date range (payment date for paid charges, otherwise due date) and search. The footer totals the filtered rows (Paid; open with overdue).

### 9.5 Revenue (Business Management, BIZ.Revenue, Basic, Admin, not Main-only)
- `RevenueService` is read-only; every figure comes from Charge and Payment.
  - **Collected** = AmountDue of live payments by PaymentDate (cash basis); change handed back is never revenue.
  - **Discounts** = the promo discounts; list price = collected + discounts.
  - **Voided** payments are listed and totalled separately, never counted.
  - **Price changes** = charges whose list price ≠ StandardPrice.
  - **Unpaid now** = every open charge as of today; only the type filter applies.
- **Tab:** 5 tiles; filters for period presets, received from/to, charge type, payment type and recorded by.
  - Views: by type and plan, month, day, payment type, staff, or Transactions (voids included; notes for void reason, price change, promo, "entered later").
  - The header says income only: revenue, not profit, since expenses aren't recorded.
- **Dashboard:** Admins also get "Collected this month" (opens Revenue) and "Unpaid balances" (opens Payments). More than 4 cards wrap into rows of 3.
- **Athlete profile:** shows "Paid to date".
- Lab 2 Reports should reuse RevenueService. Premium consolidation adds a branch filter.

### 9.6 Dashboard and athlete records
- **Dashboard:**
  - 4 cards: Today's check-ins (distinct athletes let in today; the note shows pending requests or the denied count), Pending leads, Active athletes (with "expire within 7 days"), Open feedback.
  - Plus the 2 Admin money cards and the 12 most recent check-ins.
  - Cards are clickable and have an attention colour; those colours are allowed.
- **Athlete Records:** table and cards views, filters, opens `AthleteProfileForm`.
- **Athlete profile tabs:**
  - Overview: Personal; Membership with "Paid period"; Classification; Payments (balance due, paid to date, last payment).
  - Attendance: the latest 10, with displayed statuses.
  - Development history: on Basic, the promotion and tournament history show "not available in the Basic plan".

### 9.7 Business Management (Admin-only module)
- **Operations:** pending override requests of any age, with a Review dialog, plus open feedback.
- **Catalog** (Main-only, ClubAudit): one editor dialog, `CatalogItemForm`, for 7 lists.
  - Plans, promos, fees and inquiry reasons are switched on/off, never deleted. Belts and age/weight categories are edit-only.
  - No overlapping ranges. A range change re-classifies the branch's athletes.
  - The last active plan and "Other" are protected.
  - Fees are edit-only (one per charge type) and are listed only for the plan's features; Basic shows Walk-in only.
  - Belt order must be unique. Weights use 2 decimals up to 999 (the seeded "Heavy" class is 74.01–999).
  - The layout is driven by a `_shown` set, because Control.Visible reads false before the form is shown.
- **Configuration** (Main-only): the automatic emails (9.1).
- **People** (Main-only, ClubAudit):
  - Email must be unique (lowercased); passwords need at least 8 characters.
  - You can't deactivate or demote yourself, and the last active Admin is protected.
  - Password reset is audited.
- **Audit Logs:** at Main it merges AuditLogs and TenantAuditLogs; a non-main branch sees only its own. Filters for date, user, action, scope and search; at most 1000 rows; record names are humanized.

### 9.8 Feedback
Feedback types: Complaint, Suggestion or Compliment. The subject staff member is never an Admin; anonymous is allowed. Closing an entry requires resolution notes, and resolving is Admin-only.

## 10. Seeding and demo data

- **`MasterSeeder`** runs at Provider start-up and inserts what's missing: the tiers (Basic ₱0 / 1 branch, Standard ₱999 / 1, Premium ₱2,799 / unlimited) and the feature rows, whose metadata mirrors the code. TierFeature defaults are insert-if-missing, so the Provider's later edits are never overwritten.
- **`ClubCatalogSeeder`** runs at Main and inserts what's missing:
  - Plans: Monthly ₱1,200 / 1 month, Quarterly ₱3,300 / 3, Semi-Annual ₱6,000 / 6, Annual ₱10,800 / 12.
  - Fees: WalkIn ₱250, PromotionTest ₱850, Tournament ₱1,500.
  - Belts, age and weight categories, inquiry reasons, the risk rules and email templates, and the template↔rule links.
  - Dev users, only when `Seed:DevUserPassword` is set.
- **`DemoDataSeeder`** runs on an empty Main DB when `Seed:DemoData` is true. It records **200 transactions** over 90 days, all **through the real services**, with a frozen `Clock`:
  - 40 leads (24 with trials), 16 walk-in registrations, conversions and renewals.
  - 6 fee slots. On Basic, the promotion-test and tournament slots become walk-ins.
  - 14 feedback entries; check-ins topped up to reach exactly 200.
  - Full names are unique, gender follows the first name, athletes with an email get EmailOptIn.
  - The service refuses same-day double check-ins.
- **Cleanup done on 2026-11-22**, with `tools/clean-demo-data.ps1 -Apply` (cloud first, then local; UpdatedAt untouched):
  - Removed Tenant A's 3 PromotionTest charges and 1 Tournament charge plus their 4 payments. Basic never included them.
  - Removed seeded same-day duplicate let-ins: A 5, B 4, C 7.
  - Opted in seeded athletes with an email: A 5, B 7, C 10.
  - Rows staff created after the seed were left alone ("seeded" = CreatedAt ≤ ActivatedAt + 5 min).
  - Backups are in `tools/backups/20261122-201622-demo-cleanup/`.
  - Demo transaction counts are now A 191, B 196, C 193. A top-up back to 200 was offered and not yet answered.

## 11. Testing (run after every change)

The sources are in **`tools/dev/`**. They were copied from the session scratchpad and are not part of the solution.

**End-to-end harness** (`tools/dev/e2e-harness`, 266 checks, all passing on 2026-11-22):
- Throwaway DBs `NTA_T_*` on `.\NTA_MASTER`, created and dropped by the harness. It starts the real **NTA.API Debug DLL** on :5099, so build the solution in **Debug** first.
- Sections:
  1. Provider: Master, library, admin.
  2. Onboard a Premium tenant with 2 branches.
  3. Sync Master to cloud.
  4. Start the API.
  5. Main workstation: activation and locks.
  6. Record data and sync.
  7. Edits and soft deletes.
  8. The single-writer rule.
  9. Plan changes, downgrade guard, lapse.
  10. Offline cached licence.
  11. Demo data (Standard); 11b demo data on a Basic licence.
  12. Pure entitlement rules.
  13. Lab 1 Basic screens through their services.
  14. Lab 1 sync plus the out-of-date cloud schema message.
  15. Revenue.
  16. Override display, renewal on another plan, payment audit, void restore.
- Run:

  ```
  cd tools\dev\e2e-harness && dotnet build-server shutdown && dotnet run
  ```

  It takes 5–10 minutes. Its connection strings use `Command Timeout=300` because the PC is slow under load.
- **Don't insert rows directly in harness tests.** Go through the services: direct inserts bypass the rules. This happened once with a check-in insert.

**UI probe** (`tools/dev/ui-probe`, 20 checks, all passing):
- Constructs every form off-screen for Basic, Standard and Premium: tabs bind, Desk Staff can't see Business Management, the dialogs fill.
- Build the apps first:

  ```
  dotnet build backend\NTA_CRMS.csproj -c Release -o tools\dev\ui-probe\out\desk
  dotnet build NTA.PROVIDER\NTA.PROVIDER.csproj -c Release -o tools\dev\ui-probe\out\provider
  ```

- Then run `dotnet run` in `tools\dev\ui-probe`. It takes about 7 minutes.

**Designer generators** (`tools/dev/designer-generators`, Python): these emit `.Designer.cs` files from compact layout specs.
- `designer_gen.py` is the emitter; `lab1_ui.py` / `lab1_ui2.py` / `rev_ui.py` / `provider_ui.py` hold the screens.
- Use them only for NEW screens. **Never regenerate a file Angga may have edited in the Visual Studio designer.**
- Dock order: the last control added with Dock=Top ends up topmost.

**Builds:**
- Always run `dotnet build-server shutdown` afterwards (RAM).
- If the CRMS app or the Provider is running, the repo `bin` is locked: build to another `-o` folder.
- Target: 0 warnings, 0 errors.

## 12. Gotchas

- **Shell:**
  - Bash heredocs FAIL on non-ASCII (—, →, ₱, ·, ✔). Write Python patch scripts to files with the Write tool, then run them.
  - Python strings holding Windows paths need raw strings, or use the Edit tool.
  - PowerShell: assign SqlConnectionStringBuilder properties through `.psbase`. `sqlcmd -s " | "` (a multi-character separator) breaks argument parsing.
- **WinForms:**
  - After code sets `CurrentCell`, SelectionChanged fires with the OLD CurrentRow. Use `CurrentCellChanged` and explicit ids.
  - `Control.Visible` is false before a form is shown; track intended visibility separately.
  - Initialize a form's state BEFORE binding a preselected value. This was the CheckInForm fix.
  - A `Shown` helper hides `Form.Shown` (CS0108).
- **EF:**
  - The retrying execution strategy forbids bare `BeginTransaction`; wrap it in `CreateExecutionStrategy().Execute`.
  - Guid keys are generated at `Add`, so audit rows can reference them before SaveChanges.
  - A global soft-delete filter applies; sync uses `IgnoreQueryFilters`.
- **SQL:**
  - Each instance needs at least 512 MB.
  - Starting or stopping services needs admin; the user does it, or a self-elevating script.
  - In SSMS, start queries with `USE NTA_TenantX_Main;`, or they run against master.
- **Dates:** a membership is Expired ON its expiry date. Local day = `AppClock.ToLocalDate(utc)`. Use the frozen `Clock` in the seeder.

## 13. What's next

**Lab 2 (Standard; demo tenant B Kaizen):** mostly screens and services on existing tables.
- **Promotion Tests:**
  - Needs a new branch entity **PromotionTestEvent**: event date, fee, participants and results (to decide).
  - Its fee becomes a PromotionTest charge. A passed result writes BeltPromotionRecord and updates the belt and LastPromotionDate.
  - Eligibility uses `BeltRank.RequiredSessions`: let-in check-ins since the last promotion.
  - This means one migration.
- **Tournament Rosters:** tables exist. Decide the per-event entrance fee; today the price comes from ChargeFee and is editable. Adding an athlete creates the fee charge (`FeeChargeId`).
- **At-Risk & Retention:** RetentionFlag plus risk rules (absence and expiry thresholds). ActionTaken requires notes.
- **Inventory:** items, signed movements and reorder thresholds. The mock has a "Low stock alerts" dashboard card for Manager and above.
- **Reports:** KPIs, 6 graphs (per the mock: allowed check-ins, membership status, collected payments, outstanding charges, lead pipeline, at-risk flags) and PDF/XLSX export.
  - **Pick the libraries first:** WinForms charting isn't built into .NET 10. Candidates: ScottPlot (MIT), ClosedXML (MIT), QuestPDF (community licence) or PdfSharp. Check the licences with Angga.
  - Reuse RevenueService.
- Standard email trigger kinds: AtRiskCheckIn, PromotionEligibility, TournamentReminder.
- Mock references: `c:\Users\63960\Desktop\CRMS_MOCK\` (html + js/app.js; the content is rendered by JS).

**Lab 3 (Premium; demo tenant C Katma, Main + Branch 2):** the foundation is designed for it, but three pieces of plumbing must be built first.
1. **Download sync:** a new API route returning Main-owned rows (users, catalogs, configuration, branch list) since a token, and a client step at non-main branches that applies them with the no-interceptor sync context.
2. **Non-main activation:** remove the `LicenceService` guard once download exists. First activation downloads everything Main-owned, then the branch works offline.
3. **Consolidated reports and branch filter** (Main only): Main's local DB has only its own rows, so it needs an API read route aggregating from the tenant cloud DB, or downloads of other branches' rows as read-only copies. **Decide with Angga.**

Plus:
- The **Branch Management** screen (BIZ.Branches, Main-only, Admin) and its relation to Master's BranchDirectory and keys. Agreed flow: the Main admin clicks Add Branch, the app checks the tier's branch limit, the API registers the branch in Master and returns a one-time activation key.
  - Today the Provider's "Add branch…" and "Issue new key…" already do the Master side.
  - **The live creation is NOT demoed:** Tenant C's Branch 2 is pre-created for the presentation, and Angga explains how it works.
- The `Workstations:3` "Tenant C - Branch 2" profile, with a second DB on `.\NTA_TENANTC`.
- Optional: the Provider dashboard.

**Docs still pending:** ERD v6 covering every table above, including the override columns, EmailTemplateConfig Name/IsActive/Subject/Body, the non-unique RiskRuleConfig.RuleType and Charge.MembershipPlanId/StandardPrice.

**Recipe for any new screen:**
1. Add a feature code in `Features.cs`.
2. Add any entity (`BranchEntity` or `ClubEntity`), its `BranchDbContext` settings and a migration.
3. Add models in `NTA.APPLICATION/Models`.
4. Add a service: inherit `ServiceBase`, check `CanRead` / `DenyWrite` / role first, audit in the same save.
5. Add a UserControl in `backend/Views/<Module>` inheriting `DataTabBase`, styled with UiKit.
6. Register the service in `AppServices`, and replace the `null` factory in `MainForm._routes`.
7. Add harness checks and run both test suites.

## 14. Decision log

| Date | Decision |
|---|---|
| 2026-11-17/18 | Master keeps "Company" naming. Secrets only in User Secrets. Layering forms → services → DbContexts. Sync only via NTA.API with a hashed key; manual button. Designer WinForms with UiKit accepted by the professor. |
| 2026-11-21 | Architecture v2: no Tenant-Shared; branch = 1 DB; one cloud DB per tenant; BranchId; single writer; workstation profiles; Provider Console as 6th project; tiers and prices; per-tab feature locks; downgrade-not-shutdown; per-branch keys; start fresh (old DBs wiped). |
| 2026-11-21 | 200 demo transactions per tenant (not 200 athletes); seeder runs through the services. |
| 2026-11-22 | Setup done: 4 local instances, 4 MonsterASP DBs, tenants A/B/C activated and synced. Instances capped at 512 MB. |
| 2026-11-22 | Lab 1 Basic built: Dashboard, Athlete Records, Business Management (Admin-only). Basic profile omits development history. |
| 2026-11-22 | Review 1: neutral status colours; catalog editor fixes; dashboard counts only let-ins. |
| 2026-11-22 | Review 2: override = request → Admin review (no instant let-in); same-name athlete fix; automatic emails with customizable triggers (expiry, absence, trials) as Basic features; custom emails. |
| 2026-11-22 | Revenue (Step 9b), Basic tier: BIZ.Revenue tab, dashboard money cards, Payments totals, profile paid-to-date; tier leak fixed (Basic charges only membership and walk-in); RevenueTracking migration; PriceChange audit. |
| 2026-11-22 | Once-a-day check-in; seeded athletes opted in to email; demo cleanup (Tenant A tier integrity, duplicate let-ins); Kaizen branch name is intentional; gender corrections deferred. |
| 2026-11-22 | Review 3: approved overrides display as "Allowed (override)"; renewal on any plan, stacked, switches the plan; every payment audited; void restores the previous period; edits keep the paid expiry. |
| 2026-11-22 | System Guide v2 (HTML) and this handover written; test harness, UI probe and generators preserved in `tools/dev/`. |
