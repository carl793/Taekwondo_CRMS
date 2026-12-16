# NTA Athlete CRMS: handover

**Written:** 2026-11-24 against a fresh read of the code, and updated the same day after Lab 2 was built. This replaces the 2026-11-22 handover.
**Reader:** a new assistant session: Lab 2 review fixes, then Lab 3 (Premium, demo Tenant C).
**Repo root:** `C:\Users\63960\source\repos\` (not a git repository).

How to read it:
- Part 1 is the two-minute version. Read it before anything else.
- Parts 2 to 7 explain the system as it is built today.
- Part 8 lists the defects found on 2026-11-24 and what became of each one.
- Part 9 is the Lab 2 specification. **Lab 2 is built; 9.15 says what was built and where it differs from the spec.** Where they disagree, 9.15 wins.
- Parts 10 to 14 are Lab 3, testing, gotchas, decisions and a glossary.

Labels used in this file:
- **[DECIDED]** Angga confirmed it. Build it this way.
- **[PROPOSED]** My design, not confirmed. Mention it to Angga before building it.
- **[CODE]** Verified by reading the source on 2026-11-24.

Other docs: `docs/Implementation_Plan_v2.md` (step status), `docs/System_Guide_v2.html` (plain-language guide), `docs/Setup_Guide_v2.html` (servers and secrets). Ignore `docs/NTA_CRMS_System_Guide.md` (old design) and `docs/HANDOVER_2026-11-22_old.md` (superseded; it has errors).

---

## Part 1. Two-minute version

**What it is.** A WinForms CRM for taekwondo clubs, sold as a subscription. Every club ("tenant") installs the same desktop app. Each branch has its own local SQL Server database and works offline. A manual button backs it up, through a small web API, to one cloud database per club. The provider (Angga) manages clubs, plans and keys in a separate Provider Console backed by a Master database.

**Where we are.** Lab 1 (Basic tier, Tenant A) was presented and approved with perfect ratings. **Lab 2 (Standard) was built on 2026-11-24** and passes every test (Part 11). Waiting on Angga: the demo reset, Apply cloud schema, the mail account, and their own click-through (9.16).

**What Lab 2 is.** The five Standard-tier areas for Tenant B, plus a real email pipeline:
1. Promotion Tests
2. Tournament Rosters
3. At-Risk & Retention
4. Inventory
5. Reports
6. Email: stronger triggers, and real sending after staff review

**Eight decisions already made by Angga on 2026-11-24 [DECIDED]:**
1. **Event fees:** adding athletes to an event automatically raises one unpaid fee per athlete, linked to that event. Staff collect it in Payments, or tick many athletes on the event screen and record all payments in one form.
2. **Unpaid event fees** never block daily check-in. They block the event: no test result and no place on the submitted roster, unless a Manager allows it with a written reason (audited).
3. **Email** is sent by NTA.API through one Gmail account with an App Password kept only in the API's secrets. The club's name is the sender name; replies go to the club's email.
4. **Promotion tests:** the form lists athletes with enough sessions. A Manager may add others with a written reason. A failed athlete keeps their sessions.
5. **Tournaments:** one roster entry per athlete, one fee.
6. **Divisions:** add a competition level to each belt, and an optional gender to each weight class. Both are editable in the Catalog.
7. **Reports:** the updated six graphs (9.10), not the original mock's six.
8. **Demo emails:** redirect every email on the demo PC to one test inbox, and change the seeded demo addresses in Tenants A, B and C to `@example.com` with a tool that backs up first.

**Before changing anything:**
1. Run the baseline tests (Part 11): 281 end-to-end, 228 Lab 2 and 24 UI checks must pass.
2. Real email: the safety rules exist (9.7) and fail closed, but the old demo athletes and leads still have realistic `first.last@gmail.com` addresses until the demo reset has run (9.16). Never set `Email:AllowRealRecipients`.

**Ten rules you must not break:**
1. Screens never touch the database. Screen → service → DbContext.
2. Every service method checks the three locks (plan, branch type, role) itself. Hiding a button is not security.
3. One writer per row: Main writes club-wide tables; each branch writes its own day-to-day rows.
4. The plan never changes the schema. Every database has every table.
5. Nothing that syncs is hard-deleted. Use `IsDeleted`, `IsActive` or a status.
6. Audit rows are saved in the same `SaveChanges` as the change they describe.
7. Sync is a manual button. No timers, no background polling.
8. The desktop app reaches the cloud only through NTA.API. Cloud passwords and the mail password live only in the API's configuration.
9. Emails are drafted by the system and sent only after a person presses a button. Never auto-send.
10. Payments are record-only, always in full, one live payment per charge.

---

## Part 2. How to work with Angga

- Accuracy and logic come before speed. Verify in code and data before claiming anything. If a bug is reported, look at the actual rows first.
- Give setup or testing steps click by click: exact window, button, field and path. Long guides go in HTML, because Markdown tables in `.md` files read badly for them. Chat tables are fine.
- After each build round, list every change and adjustment, and confirm the existing flows still work, with test counts.
- Ask before changing live tenant data (local or cloud). Announce cloud-facing or destructive steps first.
- Never print secret values. Angga pastes passwords personally (`set-cloud-secrets.cmd` hides the input). Don't repeat personal details seen in screenshots or data.
- Plain visuals: statuses are plain text or grey chips. Colour only on buttons and dashboard cards. (Charts in Reports will need colour; propose a restrained palette first.)
- Do not commit, push or `git init` unless asked.
- Use "Angga" or "they" for the user.
- Closed topic, don't raise: Tenant B's Main branch is named "Kiazen TKD Main" on purpose.
- They present each lab for grading and check every flow by hand.

---

## Part 3. Architecture

### 3.1 The whole system

```
PROVIDER SIDE (Angga)                         CLUB SIDE (demo: all clubs on one laptop)

Provider Console (NTA.PROVIDER)               CRMS desktop app (backend, NTA_CRMS.exe)
      |                                             |  services in NTA.APPLICATION
      v                                             v
Master LOCAL                                  Branch DB LOCAL
.\NTA_MASTER -> NTA_Master                    .\NTA_TENANTA -> NTA_TenantA_Main   (Basic)
      |                                       .\NTA_TENANTB -> NTA_TenantB_Main   (Standard)
      | button "Sync Master to cloud"         .\NTA_TENANTC -> NTA_TenantC_Main   (Premium)
      v (direct, owner to owner)                    |
Master CLOUD                                        | button "Sync to cloud"
master_nta                                          v  HTTP + header X-Sync-Key
      ^                                       NTA.API (http://localhost:5088 in the demo)
      |  reads keys, branches, plans                |
      +---------------------------------------------+  picks the club's cloud DB
                                                    v
                                              Club CLOUD DB (one per club, all its branches)
                                              tenanta_nta
                                              tenantb_nta
                                              tenantc_nta
```

- Local SQL: four SQL Server 2025 Express named instances, startup Manual, **512 MB max memory each** (160 MB caused error 701). Starting or stopping them needs admin rights; the assistant's shell is not elevated. On 2026-11-24 all four were stopped.
- Cloud SQL: four MonsterASP databases, EU, free tier, remote access on. Their numbers are in the MonsterASP panel and in User Secrets, and are kept out of this repository (it is public).
- SSMS Registered Servers: groups CloudDB and LocalDB. Queries must start with `USE NTA_TenantX_Main;`.

### 3.2 The ideas that decide the direction of the build

| Idea | What it means in practice |
|---|---|
| Offline first | The branch's local DB is the source of truth. Everything must work without internet, except activation, licence refresh, sync and sending email. |
| One app, one schema | A plan upgrade flips switches in Master. A downgrade hides tabs and keeps every row. |
| A branch = one database | `BranchDbContext` holds all 31 tables: 12 club-wide, 18 day-to-day, 1 local-only. |
| Single writer | No two places edit the same row, so sync never merges conflicts. |
| BranchId | Stamped automatically on every day-to-day row. It makes a club's cloud DB separable by branch, and Lab 3 consolidation possible. |
| Locks in services | A UI bug can never grant access. |
| Human in the loop | The system detects and drafts; a person decides (emails, overrides, retention, voids). |
| Derived, not stored | Change, overdue, payment status of an event entry, stock on hand, effective membership status and displayed attendance status are computed. |

### 3.3 Tenants

| Tenant | Club | Plan | Main branch | Lab |
|---|---|---|---|---|
| TENANT-A | Hwarang | Basic (₱0) | Main Branch | 1, done |
| TENANT-B | Kaizen | Standard (₱999) | Kiazen TKD Main | 2, built |
| TENANT-C | Katma | Premium (₱2,799) | RCG Katma Main | **3, next** |

Paid until 2027-01-01. Dev logins in every tenant DB: `admin@`, `manager@`, `desk@`, `desk2@nta.local`. The password is the User Secret `Seed:DevUserPassword`.

### 3.4 Workstation switcher

A workstation is "this PC's branch database". A real club PC has one. The demo laptop lists three in User Secrets (`Workstations:0..2`, each with Name and ConnectionString), so the login form shows a dropdown. Each has its own database, key, licence and staff. `backend/Program.cs` creates one `Workstation` object per profile and keeps it for the whole run.

Start-up of a workstation (`backend/Infrastructure/Workstation.cs`, in the background during login): migrate the DB → turn AUTO_CLOSE off → load the cached licence → at Main, seed the catalogs (each list once, see D1) → seed demo data if the DB is empty and `Seed:DemoData` is true → refresh the athletes' age categories (D6, best effort) → warm up queries.

---

## Part 4. Keys, licence and cloud sync

### 4.1 The branch key

- Format: `nta_` + 32 random bytes, URL-safe Base64 (`SyncKeys.Generate`, `NTA.INFRASTRUCTURE/sync/SyncContracts.cs`).
- Issued in Provider → Tenants → Issue new key. Shown **once**. Issuing a new key revokes the branch's previous keys.
- Master stores only the SHA-256 hash and the last 4 characters as a hint (`CompanySyncCredential`).
- The club PC stores the key encrypted with Windows DPAPI in `BranchLicenses.ProtectedSyncKey`. A database copied to another Windows account cannot decrypt it.
- One key does three jobs: activation, licence refresh and sync. It travels in the header `X-Sync-Key`.
- `BranchKeyAuthenticator` (API) hashes the header and finds the active, unrevoked credential in the **cloud** Master. Company and branch come from that record, never from the request body, so a branch can only ever act as itself.
- A change made in the Provider Console reaches the API only after **Sync Master to cloud**.

### 4.2 Activation (once per install)

`LicenceService.ActivateAsync`: refuses an empty key, a missing API address, or a DB that is already activated. It calls `GET api/licence`. **It refuses a non-Main key on purpose**: additional branches need the Lab 3 download step. On success it saves `BranchLicenses`, sets the branch identity, and seeds catalogs (and dev users if configured).

### 4.3 Licence refresh (every sign-in)

`LoginForm` → `Workstation.RefreshLicenceAsync` (8-second limit) → `GET api/licence` → cached in `BranchLicenses`: plan, end date, suspended flag, granted features, Basic fallback features, branch limit. Offline or refused: the cached copy stays in force.

`Entitlements.Access(licence, feature, isMain, today)` returns **Full, ReadOnly or None**:
- Unknown feature, or Main-only feature at another branch → None.
- Active, or within 14 days after the end date (grace) → Full if granted, else None.
- Suspended → ReadOnly if granted.
- Lapsed (after grace) → Basic features stay Full at Main; paid features become ReadOnly; other branches become ReadOnly. Nothing is deleted.

### 4.4 Push (Sync to cloud), step by step

1. `SyncCoordinator` (button) → `CloudSyncService.PushAsync`. Not configured, offline or not activated → a clear state, nothing lost.
2. Tables are visited parents first (`SyncEngine.TablesInDependencyOrder`, from foreign keys). A non-Main branch skips `IMainOwned` tables.
3. Pending rows: `SyncedAt IS NULL OR UpdatedAt > SyncedAt`, soft-deleted rows included, ordered by `CreatedAt`, 500 per batch (the API accepts at most 1000).
4. `POST api/sync/push` with one table's rows. Columns are taken from the EF model, so **new tables and columns sync with no extra code**. Columns marked `[LocalOnly]` are skipped.
5. API checks: key valid; the club has an active cloud DB; its connection string exists under `CompanyDatabase.CredentialKey`; **the cloud schema is up to date** (else 409 "Apply cloud schema", nothing lost).
6. `SyncEngine.Apply`: upsert by primary key in one transaction. Club-wide rows only from Main. Day-to-day rows must carry the caller's BranchId, on the incoming **and** the stored row. An incoming row older than the stored one (`UpdatedAt`) is skipped.
7. The client marks rows synced (`SyncedAt = UpdatedAt`) only if they were not edited since they were read.
8. Applied, rejected and failed pushes are logged in the **cloud** Master's `SystemLogs` (Master sync is one-way, so the local Master and the Provider Console do not receive them). A suspended club can still back up; only a missing, unknown or revoked key gets 401.

Every synced entity needs a single Guid primary key. There is **no download route yet** (Lab 3).

### 4.5 Save interceptor (`AuditSaveChangesInterceptor`)

On every normal save: enforces the single-writer rule (throws `SingleWriterViolationException`), stamps `BranchId` on new rows, stamps CreatedAt and UpdatedAt from the shared `Clock`, and turns deletes into `IsDeleted = true`. Sync contexts skip it.

### 4.6 Schema changes

1. Change the entity (`NTA.DOMAIN/Entities`) and its settings (`BranchDbContext.cs`).
2. In `NTA.INFRASTRUCTURE`: `dotnet ef migrations add <Name> --context BranchDbContext --output-dir Migrations/Branch`.
3. Local DBs migrate when their workstation opens.
4. Cloud DBs: Provider → Tenants → club → **Apply cloud schema** (A, B and C).
5. Backfill SQL inside a migration runs the same on local and cloud, so no re-sync is needed.

Migrations so far: InitialBranch, AddEmailTemplateText, OverrideRequestsAndEmailAutomation, RevenueTracking, **Lab2StandardTier** (`20261124094047`), **MembershipPeriodsAndEventLinks** (`20261129003154`, audit fixes, with a backfill) (Branch); InitialMaster (Master). State on 2026-11-24 (read-only check): A, B and C are at RevenueTracking, local **and** cloud, until the new app opens each workstation and Angga applies the cloud schema. Rehearsed on a populated Lab 1 database for all three plans: every row and peso survives.

---

## Part 5. Access: plans, features, roles

Feature codes (`NTA.DOMAIN/Licensing/Features.cs`), one per tab. Master's Library holds the real switches.

| Code | Tab | Lowest plan | Main-only | Screen today |
|---|---|---|---|---|
| DASH.Dashboard | Dashboard | Basic | | built |
| LEADS.Leads, LEADS.Trials, LEADS.Emails | Leads, Trial Bookings, Emails | Basic | | built |
| ATH.Registration, ATH.Attendance | Registration, Attendance | Basic | | built |
| PAY.Payments, PAY.Feedback | Payments, Feedback & Complaints | Basic | | built |
| DEV.AthleteRecords | Athlete Records | Basic | | built |
| DEV.PromotionTests | Promotion Tests | Standard | | built (Manager+) |
| DEV.Tournaments | Tournament Rosters | Standard | | built (Manager+) |
| DEV.Retention | At-Risk & Retention | Standard | | built (Manager+) |
| DEV.Inventory | Inventory | Standard | | built (Manager+) |
| BIZ.Operations, BIZ.Revenue, BIZ.AuditLogs | Operations, Revenue, Audit Logs | Basic | | built |
| BIZ.Catalog, BIZ.Configuration, BIZ.People | Catalog, Configuration, People | Basic | yes | built |
| BIZ.Branches | Branch Management | Premium | yes | Lab 3 |
| RPT.Reports | Reports | Standard | | built (Admin) |
| RPT.Consolidation | Branch Consolidation | Premium | yes | Lab 3 |

**All Lab 2 feature codes already exist, so Lab 2 needs no Master or Provider change** beyond Apply cloud schema.

Roles: DeskStaff < Manager < Admin (each includes the one before).
- The four new Development tabs need a Manager (`MinimumRole = Manager`, and every service checks it). Desk Staff still open Athlete Records read-only.
- Admin only, inside those tabs: waive a fee, refund, correct a result, reopen a submitted roster, cancel an event after its start, correct a belt. Cancel a membership (athlete profile) is Admin only too.
- Business Management is Admin-only.
- Role rules in services: edit an athlete = Manager; suspend or reinstate, void payment or charge, review overrides, resolve feedback, all Business Management writes = Admin.

Service guards (`ServiceBase`): `CanRead(feature)`, `DenyWrite(feature)`, `Deny(role, action)`, `CanReadAsAdmin(feature)`, `DenyAdminWrite(feature, action)`, `CanReadAsManager(feature)`, `DenyManagerWrite(feature, action)`, `InTransaction(db, work)` (execution strategy + locks), `Audit(...)` (branch log), `ClubAudit(...)` (club-wide log, Main only).

Menu (`backend/MainForm.cs`, `_routes`): each tab is `ModuleTab(Caption, Feature, Create, MinimumRole)`. `Create = null` shows "coming soon". A read-only tab gets "(read-only)" in its caption.

---

## Part 6. Projects, files and schema

### 6.1 Projects

Dependencies: `backend`, `NTA.PROVIDER` → `NTA.APPLICATION` → `NTA.INFRASTRUCTURE` → `NTA.DOMAIN`. `NTA.API` → INFRASTRUCTURE + DOMAIN only. `NTA.DOCUMENTS` (new in Lab 2) → APPLICATION; only `backend` uses it.

- **NTA.DOMAIN**: entities, `DomainConstants.cs` (every status, type, role, audit action), `Features.cs`, `Entitlements.cs`, pure rules in `Services/OperationalRules.cs` (Membership, Pricing, Charge, CheckIn, Lead, Trial, Feedback rules, and for Lab 2 Event, Division, Refund, Retention and Stock rules) and `AthleteRules.cs` (age, guardian, categories, **`GetPromotionProgress`**, PaymentRules).
- **NTA.INFRASTRUCTURE**: `data/BranchDbContext.cs`, `MasterCrmDbContext.cs`, interceptor, `CrmsDatabases.cs`, `CrmsDbContextFactory.cs`, `sync/SyncEngine.cs`, migrations.
- **NTA.APPLICATION**: `Services/` (one per area), `Models/`, `Common/` (`UserSession`, `OperationResult`, `ListOption` + `Labels`, `AppClock`), `Lookups/TenantLookups.cs`, `Licensing/`, `Cloud/CloudApi.cs`, `Sync/`, `Seeding/`, `Provider/`.
- **backend**: `MainForm.cs`, `LoginForm.cs`, `Views/<Module>/<Tab>.cs`, `Dialogs/`, `UI/` (`UiKit`, `DataTabBase`, `AppServices`, `SyncCoordinator`), `Infrastructure/`.
- **NTA.DOCUMENTS**: `ChartRenderer.cs` (ScottPlot PNGs + hover areas), `Exports.cs` (roster, test list and report to PDF and XLSX). Kept apart so the Provider and the API don't carry charting libraries.
- **NTA.API**: `LicenceController`, `SyncController`, `EmailController` (`POST api/email/send`), `EmailSettings`, `BranchKeyAuthenticator`, `Program.cs`. Uses User Secrets id `nta-crms-dev`, like the other apps.
- **NTA.PROVIDER**: `ProviderMainForm` (Library, Tenants, Sync Master to cloud), `Views/`, `Dialogs/`. Logic is in `NTA.APPLICATION/Provider/`. Super-admin accounts are ASP.NET Identity users in the local Master, never synced. There is no Provider dashboard yet.

### 6.2 Tables (branch database)

Every synced table has a Guid key, `CreatedAt`, `UpdatedAt`, `IsDeleted`, `SyncedAt`. Day-to-day tables also have `BranchId`. Money is decimal(10,2). Dates are DateOnly; timestamps are UTC.

Club-wide (Main writes): User, Branch, MembershipPlan (Name, Price?, DurationMonths, IsActive), Promo, ChargeFee (WalkIn 250, PromotionTest 850, Tournament 1500 by default), **BeltRank** (Name unique, **SortOrder unique**, RequiredSessions?, CompetitionLevel?), AgeCategory (Name, MinAge, MaxAge), WeightCategory (Name + Gender unique, MinWeight, MaxWeight, Gender?), InquiryReasonType, RiskRuleConfig (RuleType, Name?, ThresholdValue, IsActive), EmailTemplateConfig (TemplateType unique, Name?, IsActive, TriggerRuleId?, Subject?, Body?), TenantAuditLog.

Day-to-day (each branch writes its own): Lead, TrialSession, EmailLog, Athlete, AttendanceRecord, Charge, Payment, **Refund** (new), FeedbackComplaint, AuditLog, and the Standard tables (the Lab 2 columns are listed in 9.2; **PromotionTestEvent** and **PromotionTestParticipant** are new):
- **BeltPromotionRecord**: AthleteId, FromBeltRankId, ToBeltRankId (check: must differ), PromotionDate, RecordedBy.
- **TournamentEvent**: Name (200), EventDate.
- **TournamentRoster**: TournamentId, AthleteId, FeeChargeId (nullable, unique where set). Unique (TournamentId, AthleteId) where not deleted.
- **RetentionFlag**: AthleteId, FlagReason (text 500), Status, ActionBy?, ActionNotes? (check: required when ActionTaken).
- **EquipmentItem** (ItemName, Category?, ReorderThreshold) and **EquipmentMovement** (type In/Discard/Adjustment/Correction, signed non-zero Quantity, Reason?, MovementDate, RecordedBy).

Local-only: BranchLicense; column `User.LastLoginAt`.

Constraints that shape Lab 2:
- `CK_EmailLogs_Status` allows Draft-PendingReview, Approved, Sending, Sent, Failed, Discarded.
- `CK_Charges_ChargeType` allows Membership, WalkIn, PromotionTest, Tournament.
- One live payment per charge: unique index on Payments.ChargeId where not voided and not deleted.
- Cross-catalog ids on day-to-day rows (belt, categories, plan, staff) are plain Guids, not foreign keys. Validate them in services.

Seeded belts (SortOrder, sessions at this rank before testing for the next): White 1/20, Yellow 2/25, Orange 3/25, Green 4/30, Blue 5/30, Brown 6/35, Red 7/40, Black 8/none.
Seeded ages: Kids 4–7, Juniors 8–12, Teens 13–17, Adults 18–39, Masters 40–99.
Seeded weights (kg, no gender): Fin 0–45, Fly –51, Bantam –55, Feather –59, Light –63, Welter –68, Middle –74, Heavy 74.01–999. Angga says the seeded catalogs are placeholders, not final.

---

## Part 7. Screens as built: rules, validation and what they touch

**Sign in.** Email and password against the branch's own Users (PBKDF2). Same message for unknown email and wrong password. Refused: deactivated account, no role, or an account tied to another branch. A null branch on a user means "any branch".

**Dashboard.** Cards: check-ins today (distinct athletes let in), pending leads, active athletes, open feedback; Admin also sees collected this month and unpaid balances; from Standard a Manager or Admin sees at-risk athletes, ready to test, next event and low stock. Cards open their module. Latest 12 check-ins.

**Leads.** Required: first and last name, contact number **or** email, source, inquiry reason ("Other" needs notes), assigned active staff. Status New/Contacted/Follow-up/Lost; Converted is set only by Convert. A converted lead is read-only. Inline trial booking: future date, one active trial per lead. After Add lead, filters clear and the new row is selected. Convert → athlete form pre-filled; saving creates athlete + membership charge + payment, sets the lead to Converted, audits both.

**Trial Bookings.** Outcomes (Attended, No-Show, Cancel, Reschedule) only on Scheduled trials. No-Show drafts a follow-up email. Reschedule adds a new row linked to the old one. "Overdue" is display only.

**Emails.** Opening it runs the drafting engine. Draft → edit and Approve → **Send** (through NTA.API, one at a time or every approved one) or Mark as sent by hand; or Discard. All of it is audited. A failed send can be retried. Nothing is ever sent without a person's click (9.15).

**Registration.** Age and weight category are derived, never chosen. Guardian name and contact are required under 18. Plan must have a price. Discount must be valid today. Pay now in full, or leave an unpaid charge. Edit = Manager; Suspend = Admin with a reason. Expiry is recomputed only for a new athlete, or when start or plan changed.

**Attendance.** Verdict: membership Active and no overdue unpaid charge → Allowed, else Denied with the reason. Re-evaluated at save. **Once a day** per athlete, enforced with a range lock (two desks at once give one check-in). Event fees never deny a check-in (D3). A denied entry is not a check-in. Override: anyone requests, Admin approves or rejects with a reason; one waiting request per athlete per day. Shown as Allowed, Allowed (override), Override pending, Denied; the stored verdict never changes.

**Payments.** Full payment only; change computed by the service. New charges: membership on any active plan (stacks onto an active membership and switches the plan) and walk-in. Promotion and tournament fees are raised only by enlisting an athlete, never by hand. Open charges can always be paid. A price different from the catalog is audited (PriceChange). Every payment is audited (PaymentRecord). Void payment and Void charge are Admin with a reason; voiding the latest membership charge restores the previous period. **Void = it was recorded by mistake. Refund (Admin) = the money was really taken and is given back**; see 9.15.

**Feedback.** About an active Desk Staff or Manager, never an Admin. Anyone logs; Admin moves Pending → Under Review with a note (who and when are recorded, audited) or closes with required notes.

**Athlete Records.** List, cards, full profile (overview, attendance, development history). On Basic the development history says "not available".

**Business Management (Admin).** Operations (override requests, open feedback). Revenue (collected = live payments by date received; discounts, voids, price changes, unpaid now; five breakdowns and every transaction). Catalog (Main-only): plans, promos, fees and inquiry reasons can be switched off; belts and categories can be **added and edited** but not switched off; fees can't be added; belt order unique; ranges can't overlap; a range change re-classifies athletes. Configuration (Main-only): automatic emails. People (Main-only): unique email, password of 8+, can't lock yourself out, last active Admin protected. Audit Logs: branch + club-wide at Main.

**What updates what**

| Event | Effects |
|---|---|
| Lead converted | Athlete, membership charge, payment, lead status, audit ×2, revenue, dashboard |
| Payment recorded | Charge Paid, membership start/plan/expiry (if renewal), revenue, dashboard, profile, next check-in verdict, audit |
| Check-in let in | Dashboard count, profile sessions, absence emails reset, (Lab 2) promotion progress and retention recovery |
| Catalog range changed | Athletes re-classified, audit |
| Plan switched in Provider | After Sync Master and the next sign-in: tabs appear, hide or turn read-only |

---

## Part 8. Defects and traps found on 2026-11-24 [CODE]

**Status after Lab 2: D1–D14, D16 and D17 are fixed in code; D2, D15 and D16 also need the demo reset (9.16) to reach the existing tenants.** D1, D3, D4, D5 and D7 were **reproduced** through the real services on a throwaway LocalDB database: `tools/dev/defect-repro` (`dotnet run`; needs no SQL instance or admin rights). Re-run it after each fix; it prints the expected value. On 2026-11-24 all five print the fixed value.

Fix first:
- **D1. Renaming a default catalog entry breaks start-up.** `ClubCatalogSeeder` inserts any default whose name is missing, every time Main opens. If an Admin renames "White" to "White Belt", the next start tries to insert "White" again with SortOrder 1, which is unique in the database, so start-up fails. Renamed plans, categories, promos and reasons would be silently re-added. Reproduced: after the rename the login screen says "This branch database could not be opened", because start-up fails on `IX_BeltRanks_SortOrder`; renaming the plan "Monthly" silently adds a second "Monthly". **FIXED in code 2026-11-24:** the six renameable lists (belts, ages, weights, inquiry reasons, plans, promos) are seeded once, only while the list has never had a row (soft-deleted rows count). Fees, email templates and triggers have fixed codes nobody can rename, so they are still topped up by code; the code is their "seed once" marker. A, B and C were checked (read-only) on 2026-11-24: no duplicates.
- **D2. Demo email addresses look real. FIXED in the seeder (`@example.com`); existing rows go with the demo reset.** The seeder builds `first.last@gmail.com` for leads and athletes (`DemoDataSeeder.cs` lines 159 and 222), and they are opted in to email. See 9.7 for the required safety.

Fixed as part of Lab 2 (text below is the original finding):
- **D3. Overdue event fees deny class check-in (reproduced).** `AttendanceService.LoadState` counts every overdue unpaid charge. Decision 2 changes this.
- **D4. Expiry reminders can repeat (reproduced: 3 sign-ins, 3 drafts).** De-duplication uses `MembershipStartDate`. A renewal paid ahead puts that date in the future, so if the trigger's days exceed the days left, a new draft is created at every sign-in. Fix with a source key (9.7).
- **D5. Several PCs signing in together draft the same email (reproduced: 6 sign-ins, 5 drafts).** There is no unique key on EmailLogs.
- **D6. Age categories go stale.** `Athlete.AgeCategoryId` changes only when the athlete is saved or a range changes, so a birthday doesn't move anyone. Lists and the Registration filter show the stale value. Derive age live wherever it matters, and refresh stored values at start-up.
- **D7. Belts can be edited freely (reproduced: White to Black).** A Manager can pick any belt in the athlete form. No promotion record is written and the audit entry has no details. Lab 2 must control this (9.5).
- **D8. Roster fee rules.** `TournamentRoster.FeeChargeId` is required, so a free event is impossible.
- **D9. Next belt is not SortOrder + 1.** Orders may have gaps (1–99). Always take the smallest SortOrder greater than the current one. (The mock uses +1; don't copy it.)
- **D10. `AthleteRules.GetPromotionProgress` says "Allowed" records.** The rest of the app treats an approved override as let in. Count let-ins.
- **D11. Emails: no address check or audit** on approve, send or discard. Lead drafts are created even when the lead has no email.
- **D12. "Under Review" in Feedback records nothing** (who, when, why) and is not audited; logging feedback is not audited either. Angga said yes on 2026-11-24; built.
- **D13.** Comment in `BranchDbContext` says once-a-day check-in is "not confirmed". It is confirmed and enforced in the service.
- **D14.** Four email templates exist in every club with no trigger, so they are dormant: LeadFollowUp, AtRiskCheckIn, PromotionEligibility, TournamentReminder. The seeder links them automatically once they get built-in kinds.
- **D15.** Tenants B and C each have 3 promotion-test and 1 tournament charge that belong to no event (as of 2026-11-22). They are valid history. Screens must cope with fee charges that have no event.

- **D16. The demo data can't show promotion eligibility.** The generator makes about 74 check-ins for 29 athletes (2 to 3 each), but the lowest requirement is 20 sessions, so nobody would be eligible in a Tenant B demo. Confirm on B's rows when its instance is up, then settle with Angga (9.14, 11).
- **D17. Empty competition levels block every roster.** The new `BeltRank.CompetitionLevel` starts null on the existing belts, and a missing level blocks submission (9.6). Needs a starting mapping (9.14, 12).

---

## Part 9. Lab 2 specification

> Built on 2026-11-24. Read **9.15** for what exists and where it differs; 9.1 to 9.13 are kept as the reasoning behind it.

### 9.0 What Angga asked for (2026-11-24), and where it is answered

1. **Promotion test events.** Select many eligible students at once, and record many pass/fail results at once, instead of one form per student. Belt progression follows the catalog order and must update everywhere, including the player's promotion history. See 9.4 and 9.5.
2. **Tournament rosters.** Enlist many students in one form. Export the official roster to PDF and XLSX for organizers. Derive the full competition class from raw age, gender, weight and belt. Matchmaking is out of scope; the job ends when a valid roster is submitted. See 9.4 and 9.6.
3. **Fees.** One payment per entry. Events are managed in Development & Retention, payments in Payments, and the event's payment status updates by itself. Angga's concern (3.1): two modules and one-by-one payment entry is extra work. See 9.3: one linked charge, payable from either place, plus bulk collect.
4. **Email and retention.** Decide what is tracked, what triggers a draft, and how drafts are made, reviewed and really sent. Cover attendance, expiry, event reminders, payment reminders, results and onboarding, with a free sending service. See 9.7 and 9.8.
5. **Reports.** Six graphs and KPIs that include everything above. See 9.10.

Angga expects to discuss niche and edge cases with you while building. Raise the questions in 9.14 early.

References:
- The HTML mock, `C:/Users/63960/Desktop/CRMS_MOCK/js/app.js` (renderDevelopment, showPromotionEventProposal, showPromotionResultsProposal, showRosterModal, showRetentionModal, showStockModal, renderReports). It is a guide, not a contract.
- `C:/Users/63960/Downloads/NTA_CRMS_ProjectBrief_ClaudeCode.md`, sections 5 and 7: the original role and business rules. Its architecture sections are outdated.

### 9.1 Scope and order of work

Suggested order, each step tested before the next:
0. Baseline: start the four SQL instances (Angga), run both test suites, fix D1.
1. Email safety (9.7): redirect setting design, demo address tool, seeder uses `@example.com`.
2. Migration **`Lab2Events`** (9.2) and the shared event-fee rules (9.3), including D3.
3. Promotion Tests (9.5).
4. Tournament Rosters and exports (9.6).
5. Migration **`Lab2Communication`** and the email pipeline (9.7).
6. At-Risk & Retention (9.8).
7. Inventory (9.9).
8. Reports (9.10) and dashboard cards (9.11).
9. Demo data for Tenant B through the services (ask first), docs, ERD v6.

Two migrations in total keep "Apply cloud schema" to two rounds for A, B and C. Ask Angga about every **[PROPOSED]** item before building it.

### 9.2 Schema changes

**Club-wide (Main writes)**
- `BeltRank.CompetitionLevel` nvarchar(30) null. Values from a constant list: Novice, Intermediate, Advanced **[PROPOSED list]**. Null = not set. Editable in the Catalog belt form. **[DECIDED: the column]**
- `WeightCategory.Gender` nvarchar(10) null (Male, Female, null = everyone). Unique index becomes (Name, Gender). The overlap rule applies only between classes whose genders can meet (null meets both). `DeriveWeightCategoryId` takes the gender and prefers a gender-specific class. **[DECIDED: the column]**

**Day-to-day, new tables** (all inherit `BranchEntity`)
- `PromotionTestEvent`: PromotionTestId, Name (150), EventDate, StartTime?, Venue? (200), FeeAmount ≥ 0, PaymentDueDate?, Status (Open, Completed, Cancelled), Notes?, CreatedBy, CompletedBy?, CompletedAt?, CancelReason?.
- `PromotionTestParticipant`: ParticipantId, PromotionTestId, AthleteId, FromBeltRankId, TargetBeltRankId, SessionsAtEnlist, RequiredAtEnlist, ExceptionReason? (set when enlisted without enough sessions), FeeChargeId? (unique where not null), UnpaidAllowedBy?, UnpaidReason?, Result (Pending, Passed, Failed, Absent, Withdrawn), ResultNotes?, ResultBy?, ResultAt?, PromotionId? → BeltPromotionRecord. Unique (PromotionTestId, AthleteId) where not deleted. Re-enlisting a withdrawn athlete reuses the row.

**Day-to-day, changed tables**
- `BeltPromotionRecord`: + PromotionTestId? , SessionsCompleted?, IsReversed (default false), ReversedBy?, ReverseReason?.
- `TournamentEvent`: + Venue?, StartTime?, Organizer?, RegistrationDeadline?, FeeAmount ≥ 0, Status (Open, Submitted, Completed, Cancelled), Notes?, CreatedBy, SubmittedBy?, SubmittedAt?, CancelReason?.
- `TournamentRoster`: FeeChargeId becomes **nullable** (unique where not null); + Discipline (Sparring, Poomsae, Both), Status (Listed, Withdrawn), UnpaidAllowedBy?, UnpaidReason?, and the **snapshot written at submission**: AgeAtEvent?, WeightKg?, Gender?, AgeCategoryName?, WeightCategoryName?, BeltRankName?, CompetitionLevel?, DivisionText? (200). No tenant had roster rows on 2026-11-22, so the change is safe; check again before migrating.
- `Charge`: + Description nvarchar(200) null, e.g. "Tournament: Davao Open". Shown in Payments, receipts, revenue and audit.
- `Payment`: + BatchId Guid null, shared by payments recorded together.
- `EmailLog`: + ToAddress?, SourceKey? (150), ApprovedAt?, SentBy?, SendAttempts (default 0), LastError? (500), ProviderMessageId?; status check adds **Sending** and **Failed**; unique index (TemplateType, RecipientType, RecipientId, SourceKey) where SourceKey is not null, regardless of status, so a discarded draft is not re-created.
- `RetentionFlag`: + ReasonCode (MissedAttendance, ExpiredMembership, Both), OpenedOn, EpisodeKey (100), ResolvedAt?, ResolvedBy?, Outcome?; status adds Resolved and Dismissed; unique (AthleteId, EpisodeKey) where not deleted.

Keep the `IsDeleted` filter in unique indexes, and test "remove then re-add before syncing".

### 9.3 Event fees: one charge per entry is the only source of payment truth

Answer to Angga's topics 3 and 3.1. **Event screens stay in Development & Retention; money stays in Payments; the link is the entry's `FeeChargeId`.**

Flow **[DECIDED]**:
1. Enlisting an athlete raises one Charge in the same transaction: type PromotionTest or Tournament, Amount = event fee, StandardPrice = event fee, DueDate = payment due date or else event date, Description = event name, Status Unpaid. A fee of 0 raises no charge ("No fee").
2. The event list shows payment status **read from the charge**: No fee, Unpaid, Overdue, Paid, Waived. Nothing is copied, so it can never disagree with Payments.
3. Collecting, three ways, all through `PaymentService`:
   - Payments → Pay on the open charge (already works; show the Description in the label).
   - Event screen → Pay on one row: opens `RecordPaymentForm` with that charge preselected (`RecordPaymentForm.Open(owner, services, athleteId, chargeId: ...)` already supports this).
   - Event screen → **Collect fees…**: tick many unpaid athletes, choose payment type and date received, enter one total tendered.
4. Bulk collect: one transaction creating one Payment per charge with the same BatchId. No partials: total tendered ≥ total due. Each payment's tendered equals its due, except the last, which carries the extra and the change, so tendered − change = due on every row. One PaymentRecord audit per payment. If any charge was just paid elsewhere, the unique index fails the whole batch; tell the user who.

Rules:
- **Remove PromotionTest and Tournament from "new charge"** in `PaymentService.ChargeableTypes` for every plan; these fees now come only from events. This changes tests (harness section 15) and `DemoDataSeeder.Fee()`.
- `AttendanceService.LoadState`: overdue event fees no longer deny check-in **[DECIDED]**. Membership and walk-in charges still do.
- Withdraw: an unpaid charge is voided automatically with the reason. A paid entry stays paid; only an Admin can refund (void payment, then void charge) **[PROPOSED]**.
- `PaymentService.VoidCharge` refuses a fee that belongs to an active entry ("Withdraw the athlete from the event instead").
- Waive a fee: Admin, reason required, charge becomes Void, entry shows Waived, audited **[PROPOSED]**.
- The event fee can be changed only while nobody has paid; unpaid charges are updated and audited **[PROPOSED]**.
- Cancelling an event voids all unpaid fees and lists paid ones for refund decisions.
- Unpaid exception **[DECIDED]**: Manager or Admin, reason required, stored on the entry, audited. Without it, an unpaid athlete can't get a result or be in the submitted roster.
- Balance due, unpaid balances and revenue keep counting event fees. Add a Revenue view "By event" **[PROPOSED]**.

### 9.4 Shared one-to-many picker (used by tests, rosters and bulk collect)

A `UserControl` (`backend/UI/AthletePicker`) with a checkbox grid, search, filters, "Select all shown", "Clear", and a live "12 selected".
- Keep the selection in a `HashSet<Guid>`, so it survives filtering and reloading. Never select by name.
- Commit checkbox edits immediately (`CurrentCellDirtyStateChanged` → `CommitEdit`), or the count lags.
- Services take a list of ids and are **all-or-nothing**: validate every row, return problems per athlete so the grid can show them, save in one transaction.
- Re-validate on save; the list may be stale.

### 9.5 Promotion Tests

**Eligibility (one query for all athletes, no per-row queries):**
- Sessions = distinct local days let in (Allowed, or approved override) **after** LastPromotionDate, or from EnrollmentDate if never promoted.
- Required = current belt's RequiredSessions. Null (top belt) → never eligible.
- Next belt = smallest SortOrder greater than the current one (D9).
- Eligible = sessions ≥ required, next belt exists, membership effectively Active, not already in another open test.
- Display is capped ("20/20", never "26/20"). The count never expires on its own. A promotion resets it because LastPromotionDate moves.

**Create event:** name, date, time, venue, fee (default from the Catalog's promotion-test fee), payment due date, then the picker with eligible athletes listed (current belt → next belt, sessions 22/20, membership). "Show everyone" reveals the rest; enlisting one of them needs a reason **[DECIDED]**. Saving creates event + participants + fee charges + audit in one transaction. More athletes can be added later while the event is Open.

**Event screen:** events on the left (Open, Completed, Cancelled), participants on the right: athlete, belt → next, sessions, payment, result. Buttons: Add athletes, Collect fees, Record results, Withdraw, Cancel event, Export list.

**Record results (one form for everyone):** Passed, Failed or Absent per row, "Mark all passed", live totals. Only on or after the event date. Every participant needs a result. Unpaid rows need the Manager exception. Save once:
- Lock the event row (UPDLOCK, HOLDLOCK) inside `CreateExecutionStrategy().Execute`; refuse if already Completed, so two Managers can't finalize twice.
- Re-check that each passed athlete's belt is still FromBeltRankId; otherwise list who changed and stop.
- **Passed:** `Athlete.BeltRankId = TargetBeltRankId`, `LastPromotionDate = event date`, insert BeltPromotionRecord (from, to, event date, PromotionTestId, sessions), link it, audit, draft the congratulation email.
- **Failed or Absent:** result and audit only. Sessions are kept **[DECIDED]**, so they appear for the next test.
- Event becomes Completed.

**Ripple:** lists, cards, profile, filters and reports read `Athlete.BeltRankId`, so they update by themselves. Extend the profile's Development history: promotions with event and result, including failed attempts. Session progress restarts at 0 for promoted athletes.

**Corrections (Admin, reason) [PROPOSED]:** Passed → Failed only if that is the athlete's latest promotion and their belt is still the target: restore the belt and the previous LastPromotionDate, mark the record IsReversed. Failed → Passed applies the promotion if the belt is still the "from" belt.

**Belt edits (D7) [PROPOSED]:** where the plan includes Promotion Tests, the belt is read-only for existing athletes in the edit form **and ignored by the service**. Admin gets "Correct belt…" with a reason (audited). Registration may still choose any belt (transferees). Basic keeps manual editing, with the change written into the audit details. Block changing belt order in the Catalog while an open test uses the affected belts.

### 9.6 Tournament Rosters

Scope **[DECIDED]**: the CRMS ends when a valid roster is submitted and exported. Matchmaking and running the event are out of scope.

**Create event:** name, date, time, venue, organizer, registration deadline, fee. **Add athletes** with the picker: active members only (from the mock), filters for gender, age category, belt, discipline. One entry per athlete **[DECIDED]**; discipline defaults to the athlete's specialization.

**Division, always derived, never typed:**
- Age = on the **event date** (compute live; do not use the stored AgeCategoryId, D6).
- Gender word: Men's or Women's; Boys' or Girls' under 18 **[PROPOSED]**.
- Level = the belt's CompetitionLevel; weight class by weight and gender.
- Text: `{AgeCategory} {GenderWord} {Level} - {WeightClass}`, e.g. "Adults Men's Advanced - Bantam". Poomsae-only entries omit the weight class **[PROPOSED]**.
- Anything missing (no class for that weight, no level on the belt) is listed as a problem and blocks submission.

**Roster screen:** division, payment, discipline, problems column, totals (entries, paid, unpaid, fees collected).

**Submit roster:** Manager. Checks every listed entry: complete division, paid or allowed with reason, at least one entry. Writes the snapshot columns, so later birthdays, weigh-ins or promotions never change what was submitted. Locks editing. Reopen = Admin with a reason, audited **[PROPOSED]**.

**Exports** (Part 11 lists the tested libraries):
- Official PDF and XLSX: club, branch, event, date, venue, organizer, prepared by, date; then # / Athlete / Birthdate / Age / Gender / Belt / Level / Weight / Weight class / Discipline / Division, grouped by division, with totals and a signature line.
- Before submission the file says "DRAFT, not submitted". After submission it uses the snapshot.
- Leave out phone numbers, addresses and payment status; many athletes are minors (Data Privacy Act, RA 10173). Offer a separate internal copy with payment status **[PROPOSED]**.
- File name: `{Club}-{Event}-Roster-{yyyyMMdd}`.

**Ripple:** athlete profile tournament history (event, date, division, status), payments and revenue, reports.

### 9.7 Email pipeline

**Today:** the engine drafts at sign-in and when Emails opens; staff approve; "Mark as Sent" only records. **Target:** detect → draft (no duplicates) → review → send through the API → delivery recorded.

**Safety first (build before any sending) [DECIDED]:**
- API settings (User Secrets, values set by Angga): `Email:Mode` = Disabled (default), File or Smtp; `Email:Smtp:*` (host, port 587 STARTTLS, user, app password; there is no from-name setting: the display name is always the club's name, the From address is the login); `Email:RedirectAllTo`; `Email:AllowRealRecipients` (default false).
- **Fail closed:** in Smtp mode, if AllowRealRecipients is false and RedirectAllTo is empty, refuse to send. With a redirect, the subject shows the intended recipient.
- File mode writes `.eml` files to a folder. **Tests must use File mode, never Smtp.**
- Replace demo addresses: extend the pattern of `tools/clean-demo-data.ps1` (dry run by default, backups, cloud first, exact row counts). Change only **seeded** leads and athletes (CreatedAt ≤ ActivatedAt + 5 minutes) whose address matches the seeder's `first.last@gmail.com`, to the same local part `@example.com`, in A, B and C, local and cloud. Approved by Angga on 2026-11-24; run it when the instances are up, and show the dry run first. The seeder must use `@example.com` too.

**Sending [DECIDED: Gmail via NTA.API]:**
- New route `POST api/email/send` (header X-Sync-Key). Body: EmailId, to, name, subject, text. The API decides From (its own account, display name = club name) and Reply-To (`Company.ContactEmail`). It refuses a suspended club [PROPOSED].
- **Idempotent by EmailId:** the API records the outcome in Master `SystemLogs` (type Email, EmailId, status; no addresses, no body) and answers "already sent" for a repeat.
- Limits: a daily cap per club. Personal Gmail allows about 500 a day (third-party guides; check Google's page). App Passwords need 2-Step Verification and are revoked when the account password changes.
- Strip line breaks from subject and names (header injection). Plain text body, max 4000.
- Desktop: `CloudApi.SendEmailAsync`, `EmailSendingService`. Offline → stays Approved and can be sent later. No background retry.

**States:** Draft → Approved → Sending → Sent, or Failed (reason shown, Retry), or Discarded. One click "Approve and send", plus "Send all approved" **[PROPOSED]**. Mark as Sent stays for emails sent by hand. Every step is audited (EmailApprove, EmailSend, EmailFail, EmailDiscard). If the app closes while Sending, show "unknown, check before retrying"; the API's idempotency makes a retry safe.

**Before sending, re-check:** the recipient still has an address, the athlete is still opted in, and the reason still applies (e.g. the membership was renewed since drafting). If not, warn and suggest Discard.

**De-duplication:** every draft gets a `SourceKey`; the unique index makes duplicates impossible (fixes D4 and D5). Catch the unique violation and treat it as "already drafted". Backfill is not needed: old rows keep a null key, but use the old date check once, so that existing drafts are not re-created.

**Trigger catalog** (`EmailTemplates.Kinds`; each kind declares the features it needs, recipient, day range, placeholders, default text):

| Kind | Fires when | SourceKey | Plan |
|---|---|---|---|
| TrialReminderLeadDays (exists) | N days before a trial | trial:{TrialId} | Basic |
| TrialNoShowFollowUp (exists) | trial marked No-Show | noshow:{TrialId} | Basic |
| MembershipExpiringDays (exists) | N days before expiry | expiring:{expiry date} | Basic |
| NoAttendanceDays (exists) | no let-in for N days, active member | absent:{last let-in date} | Basic |
| Welcome | athlete registered or converted | welcome:{AthleteId} | Standard [PROPOSED] |
| MembershipExpiredDays | N days after expiry, not renewed | expired:{expiry date} | Standard |
| PaymentDueDays | N days before an unpaid charge is due | due:{ChargeId} | Standard |
| PaymentOverdueDays | N days after | overdue:{ChargeId} | Standard |
| LeadFollowUpDays | lead untouched for N days | followup:{LeadId}:{status} | Standard |
| PromotionEligible | athlete reaches the required sessions | eligible:{belt}:{last promotion} | Standard |
| PromotionTestReminderDays | N days before a test, per participant | test:{ParticipantId} | Standard |
| PromotionPassed / PromotionFailed | results finalized | result:{ParticipantId} | Standard |
| TournamentReminderDays | N days before, per roster entry | tournament:{RosterId} | Standard |
| AtRiskCheckIn | a retention flag opens | flag:{FlagId} | Standard |

Basic stays exactly as graded; new kinds are Standard **[PROPOSED]**. Event kinds draft in the same transaction as the event. Day kinds run in `GenerateDue`. Skip recipients with no address (D11) and count them, so the screen can say "3 skipped: no email address". Reuse the four dormant templates (D14). Keep Configuration's preview and placeholder validation.

Minors: many athletes are under 18. Address the email to the guardian's name where one exists **[PROPOSED]**.

### 9.8 At-Risk & Retention

- **Detection** runs at sign-in and when the tab opens, like drafting (no timer). Rules are `RiskRuleConfig` rows, editable in Configuration: active member with no let-in for N days (default 14), and membership expired N days ago without renewal (default 7) **[PROPOSED defaults]**. These are separate from email triggers.
- One flag per athlete per **episode**. EpisodeKey = last let-in date, or expiry date. Both conditions → one flag with reason Both. Suspended athletes and open event participants who still attend are not flagged for attendance.
- **Auto-resolve:** when the athlete is let in again, or renews, the flag becomes Resolved with the outcome Returned or Renewed. This gives the recovery rate.
- **Log action:** Manager; notes required → ActionTaken. Dismiss needs a reason. Every change is audited. A person always decides; nothing is automatic except closing on recovery.
- Opening a flag drafts the AtRiskCheckIn email (once, by SourceKey). The tab links to that draft and to the athlete's profile.
- Screen: athlete, reason, last check-in, days absent, expiry, status, age of flag, last action. Filters. Counts by reason.

### 9.9 Inventory

Items (name, category, reorder threshold) and movements. Stock = sum of movements, never typed. In is positive, Discard negative, Adjustment and Correction signed. Reason required except for In **[PROPOSED]**. No movement may make stock negative: check under a lock, so two PCs can't both take the last item. Low stock = stock ≤ threshold. Manager or above; audited. Items are never deleted.

### 9.10 Reports

Admin only **[PROPOSED]** (it contains money, and Revenue is Admin-only). `RevenueService.Get` requires Admin; share its calculation instead of duplicating it.

Filters: period presets and custom range, compared with the previous period of equal length.

**KPIs with definitions [PROPOSED]:** collected; outstanding now (and overdue); active members today; new enrolments; renewals (paid membership charges that are not the athlete's first); renewal rate (memberships whose period ended in the range that have a later membership charge starting within 7 days); let-ins and average per active member per week; lead conversion (leads created in range that are Converted); trial show rate (Attended ÷ Attended + No-Show); at-risk open now and recovered ÷ opened; promotion pass rate (Passed ÷ Passed + Failed); tournament entries submitted. A membership period = Charge.DueDate (period start) + the plan's months.

**Six graphs [DECIDED]:** (1) revenue per month, stacked by type; (2) attendance trend, per day or week; (3) membership status today; (4) funnel: leads → trial booked → trial attended → converted; (5) at-risk opened vs recovered per month; (6) promotion results passed vs failed per test. Plus an outstanding-balance aging table (not due, 1–7, 8–30, 31+ days). Past membership status is not stored; graph 3 is "as of today".

Each graph has its data table. **Export:** PDF (KPIs, charts as images, tables) and XLSX (one sheet per table, real numbers and dates, not text). Totals must equal the Revenue tab for the same period; test that.

### 9.11 Dashboard additions
Manager and above: at-risk athletes, promotion-eligible athletes, low-stock items, next event. More than four cards already wrap into rows of three.

### 9.12 Demo data for Tenant B
B is already seeded, so anything new must be added **through the services**, after Angga says yes: one completed test (mixed results), one open test, one submitted and one open tournament, some flags and stock. The demo seeder must also create events instead of loose fee charges.

### 9.13 Acceptance checks to write (minimum)
- Enlist 12 athletes in one save → 12 participants, 12 charges, one transaction; one invalid athlete → nothing saved, problem named.
- Pay one fee in Payments → the event shows Paid. Void it → Unpaid again. Bulk-collect 5 with change → 5 payments, tendered − change = due on each, revenue up by exactly the total.
- Two PCs bulk-collect the same athlete → one succeeds, nothing half-saved.
- An overdue event fee does not deny check-in; an overdue membership charge still does.
- Results: passed → next belt by catalog order **with a gap in SortOrder**, history row, sessions restart; failed → belt and sessions unchanged; unpaid without a reason refused; second finalize refused; belt changed in between → refused by name.
- Reversal restores belt and LastPromotionDate.
- Roster: submit locks and snapshots; changing weight or belt afterwards does not change the export; missing division blocks; PDF and XLSX open and contain every entry.
- Email: no duplicates from two PCs or a renewal paid ahead; File mode writes one file per send; repeat send → "already sent"; Smtp without redirect refused; no address → skipped and counted; opted-out athlete refused at send time.
- Retention: one flag per episode; check-in closes it.
- Basic (Tenant A) shows none of this and can't call the services. A lapsed Standard club sees it read-only and can still take payments on open charges.
- New tables sync; remove-then-re-add syncs; 409 before Apply cloud schema.
- Desk Staff can't open or call the new Development services.

### 9.14 Questions, and Angga's answers (2026-11-24; no answer = the default in brackets was accepted)
1. Who may press Send? [any role that can open Emails, as today]
2. New triggers in Standard only? **Yes, Standard and Premium. Basic can only create email templates and triggers for lead concerns.**
3. Reports for Admin only? [yes]
4. Refunds for withdrawn paid athletes? **Yes, and plan cancellations too. Event fees are refundable only before the event starts; "you improve on this logic".**
5. The 4 loose fee charges in B and C: leave as history, or attach to a past demo event? **Remove, start fresh.**
6. Gender on some demo athletes doesn't match their first names. Angga deferred this in Lab 1, but it now decides Men's/Women's divisions on rosters, so mention it once. **Must match the first name, with high accuracy. All tenant records are disposable; seeders may be revised any time.**
7. Feedback "Under Review" improvement (D12). **Yes.**
8. Top up demo transactions to 200? **200 or more in total across the system, not per table.**
9. At-risk thresholds. **Editable in the Catalog: what triggers it and the value, e.g. no attendance 7 days after the last attendance, expired membership with no renewal.**
10. Athlete whose membership expires before the event? [warn, allow]
11. Demo sessions (D16): **diversify the athletes' attendance counts so the demo shows how it works.**
12. Starting competition levels (D17)? [White and Yellow Novice; Orange, Green and Blue Intermediate; Brown, Red and Black Advanced; editable in the Catalog] **Accepted.**

### 9.15 As built, and where it differs from the spec

**Schema.** One migration, `20261124094047_Lab2StandardTier`, instead of two. It backfills `BeltRanks.CompetitionLevel` by belt name. Extra to 9.2: table `Refund` (one per payment), `Charge.CancelledOn/By/Reason`, `EquipmentItem.IsActive`, `RiskRuleConfig.Name/IsActive`, review columns on `FeedbackComplaint`. A corrected result keeps its `BeltPromotionRecord` and marks it reversed (who, why).

**Services** (`NTA.APPLICATION/Services`): `PromotionTestService`, `TournamentService`, `EventFees` (shared), `RefundService`, `RetentionService`, `InventoryService`, `ReportService`, `EmailSendingService`, `SessionCounter`; models in `Models/EventModels.cs` and `Models/Lab2Models.cs`. Screens in `backend/Views/Development` and `Views/Reports`; dialogs in `backend/Dialogs`.

**Event fees.** One charge per entry (`FeeChargeId`), raised when the athlete is enlisted, in the same transaction. The entry's payment state is never stored: `EventRules.FeeState` reads the charge. States (`EventFeeStates`): No fee, Unpaid, Overdue, Paid, Waived, Refunded, Fee cancelled. Pay one by one (either screen) or **Collect fees** for many in one form (one `BatchId`, change on the total). Raising or voiding an event fee by hand in Payments is refused; withdraw or waive on the event instead.

**Who can be enlisted.** Active members only (a membership that expires before the event warns and allows it). Tests: athletes below the required sessions need a written reason. One open test per athlete.

**Refunds and cancellations.** A refund is its own row on its own date; a payment is never edited, so past revenue never changes.
- Event fee: in full, only for a withdrawn athlete or a cancelled event, and only before the event starts (date and start time). A cancelled event never took place, so its fees stay refundable. Cancelling after the start time is Admin only.
- Withdrawing without a refund keeps the fee with the club. An unpaid fee of a withdrawn athlete is voided.
- Membership: profile → Cancel membership (Admin). It ends today; a period paid ahead is refundable in full, a running one for its unused days; the Admin may give back less. "Only the renewal paid ahead" is a choice.
- Available on every plan (cancelling is a Basic need); Revenue has a Refunded tile and column, a Net, and a "By event" view from Standard.

**Promotion tests.** Create with many athletes, add more later, allow unpaid with a reason, withdraw, waive, record every result in one form (Passed, Failed, Absent), correct a result (Admin, reverses the belt), cancel, list to PDF and Excel. Passing moves to the next belt by catalog order, writes the history, and sessions restart. A failed athlete keeps belt and sessions. On Standard the belt can't be typed in the athlete form (D7); an Admin has **Correct belt** with a reason.

**Tournaments.** Create with many athletes, divisions always derived (age on the event date, gender, weight, belt level; a Poomsae-only entry has no weight class), discipline per entry, Submit (blocks on a missing division or unpaid fee not allowed; writes the snapshot), Reopen (Admin, reason), official roster to PDF (landscape) and Excel without payments or phone numbers, and an Internal copy. A submitted roster shows Completed once its date passes.

**Email.** Eleven new kinds, all from Standard: welcome, membership expired, payment due, payment overdue, lead follow-up, ready to test, before a test, passed, not passed, before a tournament, at risk (plus the four Lab 1 kinds). Basic keeps its built-in emails and can **add** lead emails only. One draft per reason through `EmailLog.SourceKey` and a unique index (D4, D5). People without an address, or opted out, are skipped and counted. A reason that no longer holds (they paid, they came back) asks before sending. The API never repeats an `EmailId`, caps each club per day, and fails closed. Basic clubs can send too: sending is not a paid feature.

**Retention.** Rules in Catalog → At-risk rules (three: no attendance 7, not renewed 7, unpaid balance 7 switched off). One live flag per athlete, one per episode; it closes by itself when the athlete checks in, renews or pays; a person logs actions or dismisses. Opening a flag drafts the at-risk email.

**Inventory.** Stock is the sum of movements, never typed and never below zero. Items switch off, never disappear.

**Reports.** KPIs with the previous equal period, six graphs with hover values, tables, PDF and Excel (8 sheets). Admin only.

**Colours.** Palette validated for colour-blind safety: teal `#0c8a6c`, amber `#d98a1f`, blue `#2a78d6`, plum `#b8518c`. Used in charts only.

**Demo seeder.** About 1,000 records through the services, deterministic per club: gender always matches the name, 0 to 57 sessions per athlete, `@example.com` addresses; from Standard also tests, tournaments, refunds, at-risk flags and stock. Basic gets none of those.

### 9.17 Audit fixes (approved by Angga 2026-11-27, built 2026-11-29)

An edge-case audit found 17 numbered problems (plus the API's per-email lock list that never shrank). All were reproduced or read in the code, fixed, and covered by tests (`tools/dev/lab2-tests` sections 22–24). Angga's choices: events may be cancelled until **3 days** after their date; payments may be entered up to **7 days** late (older: Admin + reason).

**Membership periods are records now** (migration `MembershipPeriodsAndEventLinks`). Each membership charge stores `PeriodStart`/`PeriodEnd`; the athlete's start, plan and expiry are only a copy of the latest period, rewritten by `Services/MembershipLedger.cs` after a renewal, void, cancellation or correction. A void charge bought nothing; a cancelled period ends on its cancellation date. The backfill sets every existing period from its start + plan length and makes the latest running period end at the athlete's current expiry, so nobody's dates move (rehearsed on Lab 1 data for all three plans and on Lab 2 demo data: the ledger agreed with every athlete).

| # | Problem | Fix |
|---|---|---|
| 1 | A Manager's edit of start date or plan granted unpaid time | The athlete form ignores (and greys out) plan and start for existing athletes; Admin **Correct dates…** on the profile moves the latest period (same length, no overlap, reason, audited `MembershipCorrect`) |
| 2 | Cancel/suspend ignored open test and roster entries | Cancel withdraws from open events that haven't started (unpaid fees cancelled, paid ones refunded; both optional in the dialog); suspend offers the same; Submit and Record results refuse a suspended athlete or one who left (Absent still allowed); the event screens say so |
| 3 | A cancelled unpaid period stayed owed and blocked later check-ins | Cancelled with the membership unless the Admin ticks "keep as owed" |
| 4 | Voiding the payment of a cancelled period created a debt | Refused |
| 5 | An event could be cancelled (and refunded) long after it took place | Until 3 days after its date, then refused (`EventFees.TooLateToCancel`) |
| 6 | Some mail-server errors crashed the API (500) | Every mail error becomes a readable 502 and is logged; API-wide JSON error handler |
| 7 | Refunds used the plan's current length | Use the stored period |
| 8 | An absent athlete's unpaid test fee was stuck | Admin can waive it after the test; Payments can void fees of Absent entries |
| 9 | A refund vanished from event totals when the athlete was re-added | Fee charges carry `PromotionTestId`/`TournamentId`; earlier fees still count (`EventFees.Earlier`) |
| 10 | Members who cancelled were flagged at risk | Not flagged; an open flag closes with outcome "Membership cancelled" |
| 11 | Payments could be dated any time back | Not before the charge / enrolment; more than 7 days back = Admin + reason (in the audit) |
| 12 | Daily email limit reset at 8:00 am local | Counts the club's day (`Email:UtcOffsetHours`, default 8) |
| 13 | A cut-off send could be repeated blindly | The API records "Sending" before the attempt; a cut-off attempt asks a person (409 → confirm) |
| 14 | Test files counted as sent | Logged as "Written", with their own daily count |
| 15 | Void and refund of one payment at the same moment could both succeed | The payment row is locked in both |
| 16 | Stored membership status went stale | Refreshed at start-up with the age categories |
| 17 | People gone for years stayed flagged at risk | New Catalog rule "Stop flagging after" (90 days default, 14–730) |
| 18 | The API's per-email lock list grew forever | A fixed set of 64 locks |

Deviation from the proposal: for #2 a suspended or departed athlete is **blocked** at submission and results (no Manager override), because the audited ways out already exist: reinstate (one click) or withdraw.

### 9.18 Email replies and the club's contact email (Angga, 2026-11-29)

**Decided scope [DECIDED]:** the CRMS flags athletes by the club's triggers, drafts emails, and sends only what a person reviewed and approved. It **never receives email**. Every email says "reply to" the club's contact email, so members answer in the club's own mailbox, and staff reply from there. What staff learn in that conversation is recorded on At-Risk & Retention → Log action. No inbox, threads or free-form emails inside the CRMS.

**Built (no schema change, no cloud schema step):**
- Provider Console → Tenants → **Contact email...**: `TenantAdminService.ChangeContactEmail` (valid address, at most 200 characters, provider log `ContactEmailChanged`). Clubs get it after **Sync Master to cloud**. Until then it could only be set when a club was created.
- The licence answer carries the address (`LicenceResponse.ContactEmail`, from `EmailController.ReplyAddress`, the same value the Reply-To header uses). The club PC keeps it in memory only (`LicenceService.ReplyToAddress`), from activation or sign-in, and from each send (`EmailSendResponse.ReplyTo`), so a change made while staff are signed in shows after their next send.
- Review window: a line under the recipient, "From: <club>  ·  Replies go to: <address>" (offline since start-up: "shown once this PC reaches the cloud"). The result of a send adds "Replies go to <address>."
- Tests: Lab 2 section 25 (refused addresses, trimming, provider log, old address until the Master sync, new address after it, Reply-To in the written email, a change while signed in, offline). UI probe: `dlg-email`, `dlg-email-online`, `dlg-provider-contact-email`.

**For a real deployment (NOT built; kept for later) [DECIDED: later]:** one personal Gmail is fine for the school project but not for real clubs (about 500 emails a day for the whole system, a shared reputation, tied to one person's login). Then:
- the provider gets its own domain and an email-sending service (Amazon SES, SendGrid, Brevo or Postmark) through their SMTP relay, so the MailKit code stays;
- add an `Email:FromAddress` setting, because those services' logins are not email addresses (today From = `Email:Smtp:User`);
- NTA.API runs on an online server, with the email settings in that server's configuration (`set-email-secrets.cmd` is for this PC only);
- clubs still set nothing up (no per-club mail passwords). Optional later upgrade: a club verifies its own domain so mail shows its own address.

### 9.19 UI/UX overhaul, round 1: the neumorphic skin (version 3, approved 2026-11-29)

**Decided [DECIDED]:** the look is version 3 of `docs/design/crms-redesign-v3.html` ("colour in the carving"; versions 1 and 2 are kept in the same page and as their own files). Angga's rules: designer files stay plain WinForms controls that can be dragged in Visual Studio; the look is applied at run time; layout changes (the dashboard's two card groups, the sign-in card, the main window) go in the designer files; the Provider Console is not reskinned. Fonts: Bricolage Grotesque (interface) and Atkinson Hyperlegible (tables, records, fields). Statuses are neutral sand chips; clay only marks attention (Overdue, Denied, urgent counts). Six rounds; round 1 is the skin itself plus sign-in, the main window and the Dashboard.

**The switch:** `Ui:Look` in appsettings.json, appsettings.Local.json or User Secrets: `v3` (default), `v2`, `v1` (the earlier proposals), or `classic` (no skin, the look from before the overhaul). Nothing else needs to change to switch.

**How the skin works (`backend/UI/Theme`):**
- `Look.cs`: every colour, shadow and selection style of the design page's `:root`, with the v2 and v1 values. `UiKit`'s palette (Ink, Muted, Danger, Canvas...) now returns these colours, so screens that colour a label by meaning follow the skin.
- `SkinFonts.cs`: the fonts are built into the app (`UI/Fonts`, see `FONTS.md`; OFL licences are copied next to the exe) and registered privately with GDI+ and GDI. One `PrivateFontCollection` per family: GDI+ silently refuses fonts added to a collection after one of its families gained a second style.
- `Skin.cs`: gives each control a role (Card, Layout, Button, Primary, Danger, Round, Action, Nav, Segment, Help, Title, Eyebrow, Avatar, Brand, Chip, Check, Input, Grid, Tabs). Auto rules: a designer **Panel with a border becomes a raised card**; a GroupBox is a card with its caption as a small uppercase label; other panels and user controls only lay things out; a bordered Label is a chip. Code can set a role with `Skin.SetRole`. Every form calls `Skin.Attach(this)` right after `InitializeComponent()` (the skin is applied when it loads), and controls added later are skinned as they are added.
- Painting: a window (or a raised card) "owns" the surface under it and paints the soft shadows of every raised control on it and the carved wells of its fields, through any plain layout panels in between, so a shadow can cross the edge of the panel that holds its control. Layout panels, tab pages and transparent controls repaint the owner's scene for their own area (`Skin.Backdrop`). Shadows are CSS-style box shadows rendered as blurred bitmaps (`Depth.cs`), cached by size and drawn nine-slice when long.
- Fields: text boxes, number boxes and lists lose their border and move a few pixels inside their designed rectangle, which becomes the carved well; four docked detail boxes move into a same-size panel. Combo boxes and date pickers paint their own box (`ComboSkin`, `DateSkin`); a date picker hands back to Windows while it has the keyboard focus, so the part being typed stays highlighted.
- Tables (`GridSkin.cs`): no grid lines, a hairline between rows, small uppercase headers, the selected row carved in light sage with bold text; columns named "...Status" or "Result" are drawn as chips (`GridSkin.Chips` overrides the guess).
- Tab controls (`TabStrip.cs`): the pages show as pills on a raised track and the TabControl's own headers are hidden (TCM_ADJUSTRECT). The TabControl stays the real owner of the pages (the probe and `SelectFeature` still use `tabModule`). A tab control without a designed strip gets one above it.
- Icons (`Icons.cs`): original vector icons from the design page's SVG symbols (belt mark, dashboard, leads, dobok, payments, business, chart, check, plus, search, sync, chevrons, calendar, bell, breaking boards, help, plus a mail envelope and a speech bubble).

**Screens in round 1:**
- Sign-in: one raised card with the belt mark, carved fields, one primary button; with a single workstation the picker row closes up.
- Main window: sidebar with the belt on its green tile, modules with icons, the open module carved in sage, and a club card (club, branch, plan, paid until, cloud backup line). Header: the page title (on the Dashboard a greeting by the time of day) with the **?** button beside it, Sync to cloud with the waiting count as a badge, initials, name and role, Log out. The eyebrow and subtitle above each module are gone; the module's one-line description is now the first line of its "How this page works" card, which the **?** opens. Pages add their instructions through `DataTabBase.HelpText` (the Dashboard has its own; the other pages get theirs when their round moves them off the screen).
- Dashboard: quick actions (Check in, Enroll, Add lead, Take payment; each shows only when the session can record in that module and opens that module's dialog through `DataTabBase.StartMainAction`); "Today at the club" (Check-ins today, Active members, Next event, Ready to test) and "Follow up" (Open leads, At-risk athletes, Unpaid balances, Collected this month). A card the plan or role doesn't have gives its place to Trial classes, Open feedback, Emails to review, in that order, so an Admin always sees eight (Basic: Trial classes and Open feedback in the first row, Emails to review in the second). Recent check-ins shows initials, name, time and a status chip (the denial reason appears when pointing at it). "Needs attention" lists only counts above zero: complaints waiting for an Admin, email drafts to review, stock at its reorder level, check-in overrides waiting; each line opens the module that deals with it, and a line is left out when a card already shows the same count.
- `DashboardService` additions only (no rule changed): `TrialsThisWeek`, `EmailsToReview`, `Attention`; shorter notes for the narrower cards; the check-ins note now lists denied, let in by override and requests waiting together.
- Every other screen and the 26 dialogs wear the skin already; their own layout changes (columns, button groups, instructions behind the ?) come in rounds 2 to 6 (`docs/design/crms-redesign-v3.html`, "What changes on each screen").

**Rules for new screens:** build them in the designer with plain controls; put a border on a panel to make it a card; call `Skin.Attach(this)` after `InitializeComponent()` in a new form; use `UiKit.Primary/Secondary/DangerButton` for button roles; put instructions in `HelpText`, not on the screen. The fonts were made with `tools/dev/fonts/build_fonts.py`.

### 9.20 UI/UX overhaul, rounds 2 to 6 (built 2026-11-29/30, not committed)

**Asked [DECIDED]:** Angga, 2026-11-29, after round 1: Payments must look like the version 3 mock, with the payment form always open on the right ("the counter"); stick to the version 3 proposal 1:1 from here on; enrollment becomes a two-step wizard (athlete details, then membership and payment; nothing is recorded until the payment step is saved; Cancel asks and discards); keep the trimmed tables; continue with the other rounds; do not commit. Every service rule and check is unchanged: only presentation moved, plus the read-only additions listed below.

**Shared pieces (`backend/UI`):**
- `Pills`: filter pills on a raised track (one selected), and a compact size for a graph's own filter. `PageHelp`: the "?" of a dialog opens a small card with its instructions.
- `DateRange`: one carved field with a calendar icon ("Nov 1 – Nov 30", "From Nov 1", "Any date"); clicking it opens quick ranges (This month, Last month, Last 30 days, This year) and From/To calendars. Used on Trial bookings, Attendance (last 7 days at first), Payments, Revenue, Audit logs (last 30 days at first) and Reports (both dates always set). The designer holds a plain Button named `btnDates`.
- `KpiStrip`: numbers side by side in one card, each with its label, a short note and its explanation on hover (Revenue, Reports). `KpiStrip.Even(strip, needs)` with `KpiStrip.Need(item)` gives each column what its longest value, label or note needs plus an even share of the rest; the four Reports strips share their needs, so their columns line up and "Promotion pass rate" is not cut (a window too narrow for the needs falls back to even columns).
- `UiKit.Columns` (the version 3 columns, headers and widths after each bind) and `UiKit.ShortDates` (this year's dates read "Nov 30" in narrow columns, also inside a sentence).
- The module's "How this page works" card shows the page's `HelpText` (the module's description only for a page without one) and a quieter `HelpNote`; a page refreshes it with `OnHelpChanged()` (At-risk shows the club's rules there, Catalog the open list's explanation, Revenue the chosen breakdown's). `DataTabBase.Reactivated()` runs when a tab is shown again.
- Skin: roles `Field` (a button drawn as a carved field: the date range) and `Carved` (a panel carved into its card: the counter's Amount due); `Skin.SetRole` after the first pass now also attaches the new role's painter (handlers are attached once per kind, `SkinHooks`); a button with `TextImageRelation = TextBeforeImage` draws its icon after the label (the "More ▾" buttons); `MenuSkin` draws drop-down menus; `GridSkin.ChipAttention` (clay chips decided per cell) and `GridSkin.ChipAt` (a chip after a number); bold designer inputs stay bold; designer labels in the old dark green (13, 79, 70) print as dark-sage field captions.

**Round 2: Leads & Inquiries, Athletes.** Leads (Name, Contact, Source, Status, Next trial, Assigned to, Added; status pills with counts; Open, Convert, Book trial on the selected lead), Trial bookings (Lead, When, Status, Contact, Booked by; Mark attended is the main button), Emails (Recipient with a Lead/Athlete tag, Email, Status, Drafted, Note; status pills, "To review" for drafts), Registration (Name, Belt, Plan, Enrolled, Membership, Expires; age and weight categories as filters; Open profile, Suspend/Reinstate), Attendance (Athlete, Time, Result, Note, Recorded by; Table/Cards pills). **Enrollment wizard** (`AthleteEditForm`): step 1 athlete details, Next checks them with `AthleteService.CheckDetails` (`AthleteRules.ValidateDetails`: personal and guardian rules, nothing saved); step 2 membership and payment, Complete enrollment saves everything in one transaction as before; Back keeps what was typed; Cancel asks before discarding; a half or full sage progress bar shows the step. After a Next that found problems, the problem line is checked again half a second after each change (`RecheckErrors`, the same `CheckDetails`, nothing saved, the cursor stays), so it never lists a problem that is already fixed. Step 2's pay-later box reads "Collect payment later" (the line under the card says the charge and its due date once it is ticked; the longer label did not fit the card). Check-in and Email review instructions moved behind "?", which sits in their button rows (Check in: the row moved up into the old "?" row, 330 → 292 high; Email review: Discard and Close moved right, 520 → 486 high, the warning line under the buttons stays).

**Round 3: Payments & Feedback.** Payments is a list and a counter side by side (1.55 : 1). The list: search, All/Unpaid/Paid pills (Unpaid at first), charge type, date range; Athlete, For ("Membership · Quarterly", "Promotion test · December promotion test"), Amount, Status, Due, Paid on (left out while Unpaid is chosen; who recorded a payment shows when pointing at the row); totals in the pill's words ("6 open · ₱7,700.00 · ₱1,500.00 overdue"); Void charge / Void payment and Refund (Admins) act on the selected row. Clicking an unpaid row loads it into the counter. The counter (`Views/Payments/PaymentCounter`, a user control) is exactly Record payment: Athlete payee, Pay for, Charge type, Price, Discount, Payment type, Amount tendered, Received at, Amount due (carved), Change (raised), "Recorded by", Save payment; the same calculations, checks, late-entry reason and receipt message. Paying an open charge shows a sage "Paying an open charge" strip and the charge's own type and amount; New payment starts over; Enter on the amount tendered saves. The Record payment dialog (Promotion tests and Tournaments → Pay) holds the same control. Feedback: Date, Type, About, Filed by, Status; the entry in full under the table; Under review, Resolve and Dismiss as buttons (Dismiss opens the resolve dialog on Dismissed). Log feedback's note is behind "?".

**Round 4: Development & Retention.** Athlete records (Athlete, Belt, Specialization, Category "Teens · Fin", Membership, Expires, Last check-in; Table/Cards; Open profile). Promotion tests and Tournament rosters: the event's main steps (Add athletes, Collect fees, Record results / Submit roster) with a **More** menu (Edit, the lists or roster files, Reopen roster for Admins, Cancel) and, under the table, the buttons for the selected athlete (Pay, Allow unpaid, Withdraw, Discipline; Admins: Waive fee, Refund, Correct result). Roster columns: Athlete, Belt, Division, Discipline, Payment (wide enough for the "Overdue" chip), Problems (a count chip, "2 to fix" in clay or "1 note"; pointing at it lists them). At-risk (Athlete, Reason, Days away, Flagged, Status with "No action yet" in clay, Email, Last action; last check-in and membership in the details). Inventory (Item, Category, In stock with a Reorder chip, Reorder at, Last movement; movements Date, Type, Qty, After, Reason).

**Round 5: Business Management.** Operations (override requests: Athlete, When, Reason, Requested by, with Approve and Reject as buttons asking for the reason; double-click shows the whole request; open feedback as on the Feedback tab). Revenue (the six figures in one strip, whole pesos without ".00" as on Reports; the table unchanged). Catalog (a carved section menu, the open list carved in sage; each list's explanation behind "?"). Configuration (Email, Drafted when, On/off as a switch; subject and wording in the editor). People (Name, Email, Role, Branch, Status, Last sign-in; Edit). Audit logs (When, Who, Action, Record; the details under the table).

**Round 6: Reports.** Period pills (This month, 3 months, 6 months, Year) and the date field; four strips (Money; Members; Training and growth; Retention and development), four numbers each with the note under them and the definition and the "before" value on hover; six graphs three to a row, each with its own filter: Revenue per month (charge type; one total per month on screen), Attendance (Day/Week/Month), Membership status (plan), From lead to athlete (source), At-risk athletes (reason), Promotion results (belt tested for); point at a bar to read it or show its table; unpaid balances by age at the end, the whole table across the page (no scroll bar of its own, no highlighted row). Graph colours: sage #6B7F5B, ink #2E3A2F and light sand #C2B39A (`ChartStyle.App`, transparent so the card shows through; the line graph thins its dates for the card's own width, and a transparent legend draws no shadow box). **The exports are unchanged** (`ChartStyle.Print`, the report's own graphs: the 640-pixel date thinning and the white legend stay as they were).

**Service additions (read-only, no rule changed):** `ChargeFilter.AnyOpen/AnyPaid`, `ChargeListItem.For`, `OpenChargeItem.Kind/For/IsOverdue`, `AthleteRecordItem.Category`, `AttendanceListItem.RequestedBy` shown as a column, `LeadListItem.NextTrial`, `TrialListItem.Contact`, `EmailListItem.Email`, `AthleteListItem.Plan/Enrolled`, `AthleteFilter.WeightCategoryId`, `TenantLookups.PlanFilterOptions/WeightCategoryOptions`, `ConfigurationService.ReachNote` reworded (count first), `ReportService.Graph(graph, filter, option)` with `ReportGraphs` and `AttendanceGroupings`.

**Tests:** Lab 2 tests sections 26 (the wizard's step 1 saves nothing) and 27 (the payment pills, the "For" column, every report graph's filter against the report); UI probe: the wizard, the counter inside the Record payment dialog, the More menus, and a new check that every right-anchored control follows a wider window; with `NTA_UI_SHOTS` set, a page that scrolls (Reports) also gets a picture of each further screenful (`tab-Reports-2.png`, ...), and Trial bookings gets an "All statuses" picture when nothing is scheduled; the wizard's problem line must clear once the fields are fixed; Check in is opened, pictured and checked to fit (closed with Cancel, nothing recorded); every dialog lists any control wider than the card it sits in (listed, not failed); and a step outside the checks that fails now prints "PROBE STOPPED: ..." instead of ending silently (seen once when LocalDB restarted during a run). `NTA_UI_ONLY=lab2` runs a quicker probe (no Provider Console or tier passes) while working on screens. End-to-end harness, test data only (the demo data depends on the day it is made; first seen 2026-11-30): the absence-email check picks an athlete who has not been written to about an absence yet (an earlier at-risk or absence email covers the same absence by design), and the renewal-and-void check skips the three athletes whose dates the email checks set by hand (the migration replay in section 15 keeps a hand-set expiry in the latest charge, so their periods are not plain plan lengths).

### 9.21 Check, speed and motion (2026-11-30, not committed)

**Asked [DECIDED]:** Angga, before trying the overhauled app: check every module, table, tab and input against the services; check that the skin is not heavy on speed, RAM (8 GB) or disk (the PC is nearly full); add four simple, uniform, iOS-like animations (moving between screens, pressing a button, opening a dialog, loading).

**Check:** every service change of 9.20 is read-only or a filter; the counter does what Record payment did (same model, checks, late-entry question, receipt); every button's enabled/visible rule matches the version before the overhaul, including the ones moved into the More menus; event wiring lost from the designer files belongs only to controls that were replaced. Two fixes: the enrollment form's Weight and Amount tendered had lost `ThousandsSeparator` (restored); Revenue's total row made a new bold font on every paint (one is kept now).

**Speed:** a skinned window paints each control's background again for every control inside a card, so most of the time went to drawing card shadows and faces under children that cover them. Now (pixel-for-pixel the same picture, checked with screenshots): a face is filled as a plain rectangle where only its solid middle is repainted; inset shadows are skipped beyond their reach; a card's shadow is not drawn under the card; small shapes keep one ready-made picture of all their shades (up to 32 MB); the background walk skips plain panels. A full repaint at 1366 x 768 went from about 195 ms to 35-120 ms depending on how busy the PC is (classic look: 47-63 ms); switching to a tab and loading it 395-715 ms (438-617 ms); memory after every tab 114-119 MB private (89-101 MB); no GDI or handle growth. The skin adds about 0.5 MB to the app (the fonts, embedded). The app folder is about 195 MB because chart and SQL libraries ship native files for about 15 platforms (Lab 2); building for win-x64 only would save about 150 MB per copy (not changed: Angga decides).

**Motion (`UI/Theme/Motion.cs`, `UI/Theme/Spinner.cs`):** one ease-out curve (cubic-bezier 0.2, 0.9, 0.3, 1, like iOS's default spring without a bounce) at about 60 frames a second. Moving between screens (sidebar, a module's pills, a dashboard card): a picture of the old screen covers the area while the new one paints beneath it, then fades out over 220 ms drifting up 6 px; it is a layered window on its own thread, so it keeps its pace while the new screen's data binds. Pressing a button: the face sinks about 3% and eases from raised to carved in 90 ms, back in 240 ms, its shadow fading with it (`SkinState.Press`). Opening a dialog: it fades in while rising 14 px (200 ms), then is made opaque again so its text keeps ClearType. Loading: after 180 ms, an activity indicator (12 spokes on a small raised badge) in the middle of the page, fading out as the data arrives (`DataTabBase.LoadAsync`). Off with `"Ui": { "Animations": false }`, with Windows' Animation effects off (Accessibility, Visual effects), in the classic look, and off-screen. Measured on screen (probe `NTA_UI_MOTION`): every animation at 62-65 frames a second, no gap over 25 ms; a press frame costs about 2 ms to paint.

**Tests:** UI probe 28/28; `NTA_UI_BENCH=1` (with `NTA_UI_ONLY=lab2`) measures window opening, every tab's switch and load, a full repaint, scrolling, the counter and memory (an `appsettings.Local.json` beside the probe with the classic look gives the comparison); `NTA_UI_MOTION=<folder>` shows the window on screen for about half a minute and saves picture strips of the four animations with their frame pacing. Lab 2 tests and the end-to-end harness don't touch the screens and were not affected.

### 9.22 After Angga's first run of the overhauled app (2026-11-30, not committed)

- **Errors are kept in full:** an unexpected error still shows its message, and now also goes to `%LOCALAPPDATA%\NTA_CRMS\errors.log` with where it happened (`Infrastructure/ErrorLog.cs`, kept under 1 MB). The at-risk "Log action" error Angga saw could not be reproduced (demo data, real mouse, animations on); the two actions logged on Tenant B that morning were saved and audited, so it happened after the save. Next time the log says where.
- **Paying an athlete's event fee** (Promotion tests and Tournament rosters, Pay): the athlete payee is fixed (`PaymentCounter.LockAthlete`, a plain list, disabled).
- **Submit roster** is the screen's one main button. After submitting, it asks how to save the organiser's roster: PDF, Excel or not now (a Windows task dialog); afterwards the button reads **Save roster file** and asks again. The roster PDF / Excel items left the More menu (the internal copy with fees stays). Promotion tests: Record results is the one main button (Add athletes, Collect fees are plain); Reports: Export PDF.
- **Look:** the sync button shows a cloud with an arrow; the logo is the belt alone, larger, in ink (`Look.LogoTile = false`); athlete cards (Athlete records, Attendance) are near-square and fill each row (`UI/AthleteCards.cs`); search boxes have the same well as the lists beside them (the well took the text box's height before Windows had shrunk it: `Inputs.Inset` now uses `PreferredHeight`); table headers, the selected row and chips start where WinForms draws cell text (`GridSkin.TextLeft = 3`, `TextRight = 4`); Payments filters read search, dates, charge type, then the status pills.
- **UI probe:** logs an at-risk action for real (`Answer`), pictures of the Cards views (`-cards`), and prints any unhandled error in full. 28/28 after these changes.

### 9.23 The Log action error, and the header and sidebar (2026-11-30, not committed)

- **Error "reentrant call to the SetCurrentCellAddressCore function"** (Angga's screenshot, At-Risk → Log action). Cause: after the save the list reloads; while the table is still choosing its new current row, the tab disabled the button that had the focus (Log action). Windows then moves the focus into the table, the table tries to pick a current row again inside its own change, and WinForms throws. Fix: `DataTabBase.AfterGrid(update)` runs the tab's button/details update just after the table's change (`BeginInvoke`; several changes in a row run it once). Every tab's CurrentCellChanged / SelectionChanged handler now uses it (Attendance, Registration, Audit logs, Catalog, Configuration, People, Operations ×2, Promotion tests, Tournaments, At-risk, Inventory, Emails, Leads, Trial bookings, Feedback, Payments). No service or data change: the action was always saved before the error. The probe cannot reproduce it (real focus moves need the app in the foreground), so Angga's retest is the check.
- **Sidebar:** the belt mark is larger (66×48) and "NTA" is 16 pt; the user card (initials, name, role · branch) moved from the header to the sidebar, above the club card (`pnlUser`).
- **Header:** Sync to cloud (cloud icon drawn at 24 px), a **settings** gear, Log out. The gear opens a menu with Dark mode, Larger text, Turn off animations and Simple look (no shadows), under a greyed "Settings (coming in a later update)". The items are placeholders and do nothing yet (`mnuSettings` in `MainForm.Designer.cs`).

### 9.24 Sign-in stuck on "Opening the branch database..." (2026-11-30, not committed)

- **What Angga saw:**
  - `run-nta.cmd` failed to build with MSB3027, "file is locked by .NET Host": the API window from the last run was still open.
  - Once that was fixed: two "The wait operation timed out" errors in the signed-in app (13:39 and 13:40).
  - On the next start, the sign-in stayed on "Opening the branch database..." for Tenant B.
- **Cause (from SQL Server's own records, not guessed):**
  - The 8 GB PC ran short of memory. `.\NTA_TENANTB`'s memory monitor (`sys.dm_os_ring_buffers`, RING_BUFFER_RESOURCE_MONITOR) shows it in low physical memory from 13:34 to 13:40 and from 13:42 to 13:46. It ended with error 701 "insufficient system memory" and 17300 "unable to run a new system task".
  - About 1–1.6 GB of RAM was free. Roughly in use:
    - VS Code: 2.3 GB;
    - four SQL Server instances: 1.4 GB;
    - Chrome: 0.7 GB;
    - Defender: 0.7 GB;
    - the Kilo extension: 0.5 GB;
    - Claude Code: 0.5 GB;
    - build servers left by earlier builds: an MSBuild server, six MSBuild nodes and the C# compiler server, about 0.6 GB.
  - The app code was not the cause: 10 minutes later the same Release build opened Tenant B in a few seconds.
  - The errors.log entries hold only "Win32Exception (258)", with no stack, because WinForms passes only the innermost error of background work to `Application.ThreadException`.
- **Fixes:**
  - `run-nta.cmd`:
    - stops the API it started last time (the `dotnet` running `NTA.API\bin\Release`);
    - waits for the club app to be closed (it never closes it itself);
    - closes leftover build servers (`dotnet build-server shutdown`);
    - builds with `--disable-build-servers`, so no build process stays in memory: incremental build 7.7 s, 0 left behind.
    - The file is CRLF (cmd's `goto` needs it).
  - **Sign-in (`LoginForm`):**
    - if opening takes over 15 s (`SlowStart`), the hint line says SQL Server is slow to answer and the PC may be short of memory;
    - if it fails, the button reads **Try again** and opens the workstation afresh;
    - `Program.Open` now replaces a workstation whose start-up failed, where before it kept the failed one until the app restarted.
    - The success path (licence, sign-in) is unchanged.
  - **Unexpected-error box (`Program.Describe`):** a timeout says "The database did not answer in time ..." with what to do. Other errors are shown as before.
- **Probe:**
  - New check "Sign-in: slow start says why; a failed database offers Try again, which opens it afresh". First open: a missing LocalDB instance. Try again: the real database.
  - From now on the probe runs on LocalDB (`NTA_TEST_SERVER=(localdb)\MSSQLLocalDB`). Its default is `.\NTA_MASTER`, Angga's own instance, and the 13:20–13:28 runs put their test databases there.

### 9.25 "Upcoming" wording and the Dashboard refresh icon (2026-11-30, not committed)

- **Wording:** an open promotion test or tournament now reads **Upcoming**: filters, list status, detail line and the test-list export. The stored code stays `Open`, so there's no migration and no cloud step.
  - Tests: `PromotionTestStatuses.Label`.
  - Tournaments: the display value `TournamentStatuses.Upcoming` in `EventRules.TournamentDisplay`. A past open roster still reads "Not submitted".
  - The UI probe now picks events by "Upcoming".
- **Refresh:** the Dashboard's "Refresh" pill under the date is now a small round icon (`Icons.Refresh`) just after the date, with the tooltip "Refresh the numbers". It is placed in code because the date's width changes by day (`DashboardTab.PlaceRefresh`). Designer: `btnRefresh` is 28×28; the classic look shows "⟳".
- **Tests (LocalDB):** lab2-tests 307/307, e2e 281/281, quick UI probe 9/9 (pictures checked).
- **Guide for Angga:** a private artifact, "Lab 2 Codebase Map" (https://claude.ai/artifact/TAvTgbS5tgYH6QyJf5Jb7i). It maps every Lab 2 requirement to its screen, dialogs, service, rules, tables, output and tests, and covers the email workflow, the skin at launch, validation layers, how the modules connect, likely grader questions and a study plan.

### 9.26 Reports scrolling and stronger colours (2026-12-01, not committed)

- **Reports jittered while scrolling** (Angga). Reproduced with a new probe mode, `NTA_UI_SCROLL=<folder>` (`tools/dev/ui-probe/ScrollCheck.cs`). It puts Reports on screen, scrolls with real wheel messages, and compares each moment with a full repaint.
  - **Cause:** Windows scrolls by copying the pixels already shown, then asks the moved cards to repaint later. The skin paints card shadows and faces from the window behind, so for a moment the lower cards showed twice or cut in half. Before the fix, up to 4,480 px were wrong 40 ms into a step; the settled picture was always right.
  - **Fix:** `UI/Theme/ScrollPaint.cs`. Every AutoScroll panel the skin sees (Reports, and any other scrolling page) scrolls with drawing switched off (WM_SETREDRAW), then repaints everything in view at once (RedrawWindow). After the fix: 0 px wrong at every moment, 24–57 ms per wheel step.
- **Colours looked pale on the laptop** (Angga: on a phone the v3 page was cream with clear accents; the laptop's older IPS panel showed it grey).
  - The app already used the page's exact values; the difference is the screen.
  - **New setting `Ui:Vivid`** (version 3 only; default **1.5**; 1 = exactly the design page; range 1–3). Every colour of the look gets more colour (OKLCH chroma) at the same lightness.
  - Angga found the first default, 1.9, too strong: "it should still be white but not as bland or pale". Now the near-white surfaces get only about 1.3 (surface `#E7DDCD` → `#EADDC8`), the accents the full 1.5 (sage → `#64824B`), and already-strong colours less again (clay → `#D26842`, clay text → `#96361A`). The shadows are rebuilt from the boosted colours, and the report graphs use the same boost (`Look.Charts`). Exports keep the print style.
  - Text contrast is unchanged within 0.1: muted text on the surface 5.08:1, eyebrow on the darkest face 4.57:1, clay text 5.0:1 or better.
  - Scrolling was confirmed fluid by Angga.
  - To change it, add `"Ui": { "Vivid": "1.5" }` (or any value 1–3) to `backend\appsettings.Local.json` and restart.

### 9.27 Reports: figures that open, six kinds of graph, and livelier colours (2026-12-02, not committed)

- **Every key figure opens** (Angga: "make each of the KPI cards expandable ... provide further detail breakdown").
  - Clicking a number on Reports opens a card under its row: "Collected: ₱98,584.00", its definition, and two or three sections of rows (label, value, share bar). A sage line marks the open figure. Clicking it again or "Close" closes it, and it stays open when the period changes.
  - Service: `ReportService.Breakdown(kpi, filter)` (`NTA.APPLICATION/Services/ReportBreakdowns.cs`, Admin only). It uses the same period and rules as the figure, so the parts add up to it.
  - The sections, per figure:
    - **Collected:** by what it was for, payment method, month.
    - **Refunded:** by reason, month.
    - **Net collected:** collected/refunded/net, net by month.
    - **Outstanding now:** by how late, what it is for, largest balances.
    - **Active members:** by plan, belt, age category.
    - **New enrolments:** how they came (lead source or walk-in), plan, month.
    - **Renewals:** by plan, month paid.
    - **Renewal rate:** renewed or not, by plan.
    - **Let-ins:** by weekday, age category, busiest days.
    - **Per member a week:** active members by number of visits, most regular.
    - **Lead conversion:** by source, how far leads got.
    - **Trial show rate:** trials by outcome, show rate by source.
    - **At risk now:** by status, reason, flagged longest.
    - **Recovered:** how flags ended, recovered by reason.
    - **Promotion pass rate:** by test, by belt.
    - **Tournament entries:** by tournament, discipline, level.
  - Screen: `ReportsTab` (`ToggleBreakdown`, `OpenBreakdown`), `UI/KpiStrip.cs` (click and marker), `UI/BreakdownView.cs` (the rows).
- **Six graphs, six forms** (Angga: "so the 6 graphs don't look redundant", keep one bar graph). `ReportChartKind` gains Heatmap, Donut, Funnel and Dots. The four new forms are drawn on a pixel canvas in `ChartRenderer` (exact labels and hover areas, on screen and in the PDF).
  - **Revenue:** columns (kept).
  - **Attendance:** calendar heat map, weeks across and weekdays down, darker = more let-ins. Its filter is now an age category (the day/week/month pills and `AttendanceGroupings` are gone). Days outside the period are NaN: no cell, an empty table cell, an empty Excel cell.
  - **Membership status:** donut with the total in the middle and a key with count and share.
  - **From lead to athlete:** funnel with the share of the first stage.
  - **At-risk:** two lines, flagged (clay) and recovered (sage).
  - **Promotion results:** one dot per athlete per test, passed dots then failed ones, "4 of 5".
  - The data of five graphs is unchanged (tables, exports and tests read the same values). Only attendance changed: 7 weekday series by week.
- **Colours** (Angga: 1.5 was "still too pale and lifeless, and it hurts the eye a little"; 1.9 was too strong).
  - **Strength, `Ui:Vivid`:** now 1.8. Near-white surfaces get only 40% of it, so the page stays light.
  - **New `Ui:Contrast`:** default 1.25 (1 to 2). It spreads colours away from the page's lightness: shadows, faces and selections by 25%, text and accents by a quarter of that.
  - **Result:**
    - text 10.7:1 (was 8.8:1);
    - muted text 5.95:1 (was 5.05:1);
    - small labels 5.25:1 (was 4.57:1);
    - shadows about 25% deeper;
    - sage `#587B37`, clay `#D05C31`.
  - **Revert:** `Ui:Vivid = 1` with `Ui:Contrast = 1` is exactly the design page.
  - **Angga's pick:** a comparison page of real screenshots (https://claude.ai/artifact/94iYNSK3hiJw8GsDiB8HAW: A yesterday 1.5/1, B 1.8/1.25, C 2.1/1.4) was viewed on the laptop, and Angga picked **C**. The defaults are now `Ui:Vivid = 2.1` and `Ui:Contrast = 1.4`:
    - text 11.6:1;
    - muted text 6.53:1;
    - small labels 5.67:1;
    - clay text 6.15:1;
    - surface `#EBDCC5`, sage `#4F7823`, clay `#D05320`.
- **Tests:**
  - lab2-tests: **315**. Section 16 checks the heat map adds up to the let-ins and that the six graphs are six different forms. Section 27 checks the age-category filter. New section 28: every figure opens, unknown figures and Managers are refused, and Collected, Active members, Let-ins, At risk and Lead conversion add back up.
  - UI probe: Reports clicks all 16 figures the way the mouse does; each must open its loaded breakdown, and a second click closes it.

### 9.28 Lab 2 revision: retention based on evidence (2026-12-03, branch `lab2-revision-lab3`, not committed)

The professors' one remark on Lab 2: retention actions (flags, email triggers, promos) must be based on observable data. Built as agreed in `docs/ROADMAP.md` (P1, the full version).

- **One definition everything uses:** a **leaver** is a membership period that ended (in the last 12 months, at least 7 days ago) with no new period starting within 7 days; a **stayer** renewed. `NTA.APPLICATION/Services/RetentionHistory.cs` loads the periods (from `MembershipLedger`), let-in days and unpaid record once.
- **New tab: Development & Retention → Retention Insights** (`DEV.RetentionInsights`, Standard, Manager and up). Four pills, the loop Measure → Decide → Act → Learn:
  1. **Evidence** (`RetentionInsightsService.Evidence`). For each at-risk rule and retention email, the past 12 months are replayed at several settings (the 60 days before each period ended): share of leavers it would have flagged vs share of stayers flagged for nothing, and how many days' warning. The suggestion is the setting with the biggest gap (ties: the earlier warning). Not renewed / the Expired email use how long late renewers took (75th percentile / median); Stop flagging after uses the shortest absence after which under 5% came back; the renewal reminder uses the 80th percentile of how early on-time renewers renew, + 1. Fewer than 15 leavers or stayers: "Not enough history". **Apply suggestion**: Admin at the Main branch only; sets the value (and switches an at-risk rule on); a `RuleSuggestionApplied` row in the club audit log carries the evidence text.
  2. **Opportunities** (`RetentionInsightsService.Opportunities`, worked out live, never stored): renewals due in 14 days (and who trains less), a plan renewing 15+ points less than before, a lead source converting 15+ points below the rest, members lapsed in the last 60 days, a slow month coming (needs 12 months of check-ins), 3+ flags for the same reason. Each has its numbers and a suggested response.
  3. **Campaigns** (`CampaignService`, tables `Campaigns` + `CampaignTargets`): created only from an opportunity (`CampaignForm`), its evidence frozen in `Basis`. **Start**: the baseline is fixed **like for like**: the same kind of group (lapsed like these; due soon and training less; on this plan; from this lead source; flagged for this reason) is rebuilt on four earlier dates a month apart, and what it did in the following measuring window without a campaign is counted; with 20+ people a random 20% can be held back; one email draft per reachable person goes to Leads → Emails (type "Campaign", key `campaign:{id}`), reviewed and sent by a person as always. Results are measured live (renewed / came back / converted / used the offer, by goal) and kept per person when it **ends** (by hand, or automatically once the measuring window is over). **Cancel** needs a reason and discards unsent drafts; an unsent draft of an ended campaign warns "The campaign is no longer running."
  4. **What works:** for closed flags, after each kind of action (and with none logged): how many came back, and how many were **still members 30 days after the flag closed** ("Kept"). A flag closes on a single check-in, so "came back" alone counts a last visit before leaving as a success; "Kept" is the honest measure, and the opportunities quote it.
- **New at-risk rule "Attendance dropping"** (`AtRiskAttendanceDrop`, a percent, 10–90, default 50, **off**): an active member whose last 2 weeks fall below N% of their own usual weekly rate (the up-to-8 weeks before; needs 4 weeks of history and at least 1 a week usually). The math is `RetentionRules.AttendanceRates` / `IsDrop` (domain), shared by the detector and the evidence. A drop flag that closed isn't reopened within 4 weeks.
- **Typed actions:** At-Risk → Log action now asks what was done (Phone call, Text / chat message, Email, Talked in person, Offered a promo, Changed class schedule, Other) plus notes. Each is a `RetentionActions` row; the flag's `ActionNotes` keeps the same history as text, with the kind in brackets. Reports → Recovered gains "Recovered, by action taken".
- **Migration `RetentionIntelligence`** (branch): `RetentionActions`, `Campaigns`, `CampaignTargets`. It backfills each flag's existing notes as one action of kind "Other", reusing the flag's id as the action's id, so the local and the cloud database produce the same row (no duplicate on the next push). Sync needs nothing new (generic over the model).
- **Demo data (Standard and up only):** about a year (380 days) instead of 90: members stay or leave period by period (a leaver's attendance drifts down in the last 2–5 weeks; stayers renew mostly early, some late, and now and then take a break), the holidays are quieter, Telegram leads rarely join, typed actions win some athletes back (a call or a talk in person more often than an email), and two campaigns run (one ended, one measuring). **Basic keeps the 90-day demo exactly.**
- **Tests:** lab2-tests **339** (was 315; section 2 now expects the fifth at-risk setting). New section 29 builds a club with a known history (20 leavers, 20 stayers) and checks the evidence numbers, Apply (Admin only, audited), the drop rule, typed actions, the win-back opportunity, a campaign from draft to start (4 held back, 16 drafts), live and kept results (5 of 16 vs 0% before), cancel, the Basic / Desk Staff locks, and the "by action taken" breakdown. e2e: the Standard demo is checked as a year (typed actions of 4+ kinds, one ended and one running campaign); the 90-day / 36-athlete checks moved to the Basic demo.

### 9.29 Lab 3: branches and consolidation (2026-12-03, branch `lab2-revision-lab3`, not committed)

Built in three phases, as planned in `docs/ROADMAP.md` §3 (one change from D8, below). Tests: new harness `tools/dev/lab3-tests` (**67 checks**, LocalDB, its own API on port 5097).

**Phase 1: data between branches**
- **Download route `GET api/sync/pull?entity=&sinceTicks=&skip=`** (branch key). A non-Main branch receives the club-wide tables (staff, branch list, catalogs, configuration, club audit). Main receives the other branches' day-to-day rows as read-only copies, **only** if the plan grants `RPT.Consolidation`, never its own rows. A non-Main branch asking for day-to-day rows gets 403. Soft-deleted rows travel too.
- **Change token (differs from D8):** instead of a rowversion column on ~35 tables, the cursor is the cloud's own **arrival time** (`SyncedAt`, stamped by the API's single clock), paged as (time, skip count) because a pushed batch shares one time. The stored cursor stays **2 minutes behind** the API's clock, so a push still being written is fetched again next time; saving a row twice is harmless. Same "no PC clock matters" property, no migration on every table. Cursors live in the new local-only table **`SyncCursors`** (branch migration `BranchDownload`).
- **Applying:** `BranchDownload` (`NTA.APPLICATION/Sync`) saves pages with the no-interceptor context (`SyncEngine.Apply`, last write wins), then marks them synced at their own `UpdatedAt`, so they are never pushed back even if the sender's clock was ahead.
- **Sync button = licence → push → download** (`CloudSyncService.SyncAsync`). The licence comes first so a new branch from Master reaches Main's Branch table and is backed up in the same click.
- **Branch scope (D9):** `BranchDbContext.BranchScope`. Every branch-owned table's query filter is now "not deleted AND BranchId in scope". A normal context sees only its own branch, so Main's day-to-day screens never show the copies. `CrmsDatabases.Branch(branches)` widens it for consolidated reports. Sync contexts and the cloud have no scope.
- **Non-Main activation** now works: it first downloads the club's data, and refuses ("Main hasn't backed up the club's staff accounts yet... Ask Main to click Sync to cloud") if there is no staff to sign in with. Nothing is activated on failure.
- **Branch list:** the licence answer carries the club's branches (`LicenceResponse.Branches`). Main writes them into its `Branch` table (adds, renames, switches off; never deletes); branches receive it. People can then assign staff to a new branch.
- **Demo data** at a non-Main branch: the 90-day model (the year-long one with campaigns stays at Main), with its own random seed so its people differ from Main's.

**Phase 2: branch requests (D3)**
- **Club:** Business Management → **Branch Management** (Premium, Main, Admin): pills Branches (name, address, Main or branch, status, last data received, staff) and Requests (the provider's answer). **Request a branch** (name, contact, address, reason) and **Withdraw**. Recorded in the club audit log (`BranchRequest`, `BranchRequestCancel`). Offline, the list saved at this PC is shown and requests wait.
- **API:** `GET api/branches`, `POST api/branches/requests`, `POST api/branches/requests/{id}/cancel` (`BranchesController`). Main only; the plan must grant `BIZ.Branches`; active branches + waiting requests must stay under the plan's limit; no duplicate names. Requests are written to the **cloud** Master table `BranchRequests` (Master migration `BranchRequests`). It is **cloud-only**: not a `MasterEntity`, so "Sync Master to cloud" never overwrites it.
- **Provider Console → Branch requests** (new tab, `RequestsView`, `BranchRequestService`): read from the cloud Master.
  - **Approve...** (optional note): creates the branch (the usual `AddBranch`, with the plan's limit), issues its key, publishes Master to the cloud so the key works at once, then marks the request approved. The key is shown once (`KeyIssuedForm`). If publishing fails, the branch exists locally and approving again reuses it with a fresh key.
  - **Decline...** needs a reason the club sees.
- **What a new branch gets:** every module of the plan **except** Catalog, Configuration, People (staff accounts), Branch Management and Branch Consolidation. These are `MainOnly` in the feature catalog, so `Entitlements.Access` answers None at a branch. Main decides the club's lookups; branches receive them.

**Phase 3: consolidation (D4)**
- **Reports** and **Revenue** at Main (Premium) have a **branch selector**: This branch / All branches / one branch (`ConsolidationOptions`, `ConsolidationBranches` on `ServiceBase`). `ReportFilter.Branches` and `RevenueFilter.Branches` carry the choice; `ServiceBase.ConsolidationScope` accepts it only at Main with consolidation and only for the club's branches. Elsewhere it is ignored, so a branch asking for Main's figures gets its own. Key figures, graphs, breakdowns, the aging table and the exports all follow it. A consolidated report names its branches and when their data arrived.
- **Reports → Branch Consolidation** (`ConsolidationTab`, `ReportService.Compare`): the key figures side by side, one column per branch plus All branches, with the same rules (rates worked out from all records, not averaged).

### 9.16 What Angga still has to do (click by click in `docs/Lab2_Guide.html`)

1. `reset-demo-data.cmd` (type RESET): backs up, then empties the day-to-day tables of A, B and C, cloud first. It has been dry-run on the real tenants (2026-11-24: A 347/338, B 317/317, C 321/321 rows local/cloud) and **not applied**.
2. `run-nta.cmd`, open each workstation once: schema update and fresh demo data.
3. Provider → Tenants → Apply cloud schema for A, B and C, then Sync to cloud in each.
4. After the 2026-11-29 audit fixes: open each workstation again (local migration) and **Apply cloud schema** again for A, B and C before syncing.
5. `set-email-secrets.cmd`: test files, or Gmail with one test inbox. Real sending through Gmail has **not** been tried yet (tests use File mode only).
6. After the contact-email change (9.18): close the app, the API window and the Provider Console, then start `run-nta.cmd` and `run-provider.cmd` again (no migration). To change a club's reply address: Tenants → Contact email... → Save → Sync Master to cloud.
7. After the UI overhaul's round 1 (9.19): close the app and the API window, then start `run-nta.cmd` again. No migration, no cloud schema step, no new secrets. To see the plain look from before (for comparison only), add `"Ui": { "Look": "classic" }` to `backend\appsettings.Local.json` and restart; remove it to return to version 3.
8. After rounds 2 to 6 (9.20): the same (close, then `run-nta.cmd`). No migration and no cloud step. Then open the changed designer files in Visual Studio once to check they open (list in the round 2–6 report).
9. After 9.21: the same restart. To turn the animations off: add `"Ui": { "Animations": false }` to `backend\appsettings.Local.json` (or switch off Windows' Animation effects).
10. After 9.22 and 9.23: the same restart. Then try At-Risk → Log action again, and open `MainForm` in Visual Studio's designer once.
11. From 2026-11-30 the restart is only: close the club app, then double-click `run-nta.cmd`. The script closes the old API window itself (Part 11).
12. After 9.24: the same restart. If the sign-in says "Still opening", or an error says the database did not answer in time, the PC is short of memory. Close browser tabs and editor windows you don't need. On the sign-in, click **Try again**; there's no need to restart the app.
13. After 9.28 (Lab 2 revision): close the app, the API window and the Provider Console. Then `run-provider.cmd` (its startup adds the Retention Insights feature to the Library) → **Sync Master to cloud** → Tenants → **Apply cloud schema** for A, B and C (migration `RetentionIntelligence`). Then `run-nta.cmd`, open each workstation (local migration) and sign in online once so the licence picks up the new tab. To see the year-long demo on Tenant B (and C), its demo data must be reset first (`reset-demo-data.cmd`, ask before applying: it empties the day-to-day tables).
14. After 9.29 (Lab 3), click by click. This includes step 13's cloud steps.
    1. Close the club app, the API window and the Provider Console.
    2. `run-provider.cmd` → sign in → **Sync Master to cloud**. This adds the Branch requests table to the cloud Master and publishes Retention Insights.
    3. Tenants → select each of A, B and C → **Apply cloud schema** (two branch migrations: `RetentionIntelligence`, `BranchDownload`).
    4. `run-nta.cmd` → **Tenant C - Main** → sign in as admin@nta.local → **Sync to cloud**. This backs up the club's staff and catalogs, which Branch 2 needs.
    5. Business Management → **Branch Management** → **Request a branch**: name "Branch 2" (or the real name), address, reason → **Send request**. It appears under Requests as Pending.
    6. Provider Console → **Branch requests** tab (Refresh) → select it → **Approve...** → optional note → Approve. Copy the key it shows (shown once).
    7. Club app: **Log out** → on the sign-in screen pick **Tenant C - Branch 2** (new workstation, its own database `NTA_TenantC_Branch2` on the `NTA_TENANTC` instance) → **Activate** → paste the key. It downloads the club's staff and catalogs, then (demo PC) creates 90 days of demo data for the branch.
    8. Sign in at Branch 2 as admin@nta.local (the club Admin can sign in at any branch; Main's other dev users belong to Main) → **Sync to cloud**.
    9. Log out → **Tenant C - Main** → **Sync to cloud** (receives Branch 2's records) → Reports: branch selector **All branches** / **Branch 2**; Reports → **Branch Consolidation**; Revenue: the same selector.
    - The workstation profile "Tenant C - Branch 2" was added to User Secrets on 2026-12-03 (backup: `secrets.json.before-lab3.bak` beside it). To give Branch 2 its own staff: Main → People → New → "Signs in at" Branch 2 → Sync at Main, then at Branch 2.

### 9.30 Dark mode (2026-12-06, not committed)

Main window → settings gear → **Dark mode** (an on/off switch in the menu). The whole club app (every screen, dialog, menu, table and graph, and the sign-in) changes at once with a short dissolve; nothing reloads and every screen keeps what it shows. The choice is remembered per Windows user in `%LOCALAPPDATA%\NTA_CRMS\preferences.json` (`{"theme": "dark"}`) beside errors.log, so it is never synced. The Provider Console is excluded, as from the reskin.

- **Palette** (`Look.ApplyDark`, version 3 only; `Look.CanBeDark`): warm olive-charcoal surface `#2A2F29`, faces `#353B32→#272B25`, paper text `#EAE4D3`, muted `#B5BCA8`, labels `#AFC39A`, clay text `#F0A385`, carved sage selections, and a light sage primary button `#B9CBA4→#8EA475` with deep ink text. Contrast computed: text 9.1:1 or more, muted 5.8, labels 6.1, clay 5.6, selected 5.7, primary 6.1, chips 7.7 (warning 6.3). Ui:Vivid/Ui:Contrast tune only the day look.
- **New tokens**: `Look.OnPrimary` (text and ticks on the primary/toggle faces) and `Look.Popup` (menus, drop-down lists, calendars). By day both equal Paper, so the day look is pixel-identical.
- **Switching live** (`UI/Theme/ThemeSwitch.cs`): `Look.Current` is replaced; every colour a screen was given from the old look is translated token by token (controls, grids and their styles, links, calendars, flat buttons, context menus), including the modules kept off the window; shadow caches are dropped; `ThemeSwitch.Changed` redraws the report graphs. `UiKit` colours are now properties that follow the current look.
- **Windows parts** (`NativeTheme`): dark title bars (DWM immersive dark mode; Windows 11 also gets the surface colour) and dark scroll bars (`DarkMode_Explorer`) at night; by day they are left to Windows as before. The date-range calendars are drawn unthemed in night colours; a date field keeps the skin's drawing while typed in at night (Windows' own field is always white).
- **Graphs**: a night `ChartStyle` (green `#AAC687`, paper, sand, clay, slate), checked on the dark card: marks 3.2:1 or more, pairs drawn together 7.5+ apart under protan/deutan/tritan simulation. `ChartStyle.OnMark` colours numbers on filled bars (white by day, deep ink at night).
- **Menu**: "Settings" (was "coming in a later update"); Larger text, Turn off animations and Simple look stay listed as "(coming later)" and disabled.
- **Known, left as Windows draws them**: message boxes, tooltips, the tick boxes inside tables, and a time field's up/down arrows stay light at night.
- **Tests**: UI probe `NTA_UI_THEME=dark` runs every screen and dialog at night (the probe uses its own preferences file, never the user's); new check "Dark mode switched from the settings menu and back" proves no colour of the old theme is left on any open or kept screen and that the choice is saved.
- **Product video footage**: UI probe `NTA_UI_REEL=<folder>` drives the real app (Premium, "Katma Taekwondo Club", a year of demo data) through its main flows off-screen and saves each state with control positions (`reel.json`), for the ad.

### 9.31 Athlete photo and check-in QR code (2026-12-07, not committed)

Built from ROADMAP section 4 (P3), as Angga asked on 2026-12-07: an optional athlete photo stored on Cloudinary through the API, taken with the PC's camera or picked from a file, at registration or later from the profile; and a unique check-in QR code per athlete, sent with the welcome email, scanned with the PC's camera at check-in, shown on the profile with a photo/QR switcher. Manual check-in is unchanged.

- **Schema** (branch migration `AthletePhotoAndQr`): `Athletes.PhotoUrl` (500), `PhotoPublicId` (300), `PhotoConsent` (bit), `QrToken` (40, unique where not null). No backfill in the migration on purpose: it runs on every branch database and on the cloud database, so random codes made there would differ. `AthleteQr.IssueMissing` gives codes to the branch's own athletes when the workstation opens (single writer); they reach the cloud with the next Sync like any edit. Steps after updating: open each workstation once (it migrates), then Provider Console → Tenants → **Apply cloud schema** for A, B and C (the API refuses backups to an out-of-date cloud schema and says so).
- **QR code** (`NTA.APPLICATION/Services/AthleteQr.cs`, QRCoder 1.6.0, MIT): the code says `NTA:` + 26 letters/digits (128 random bits, never the database id or a name), error correction M. Issued at the first registration (`AthleteFormMapper`, so walk-in, lead conversion and the demo seeder alike). `AthleteService.FindByQr` (only this branch's athletes, like the manual list; other text, a replaced code and another branch's code are refused in words), `QrCode` (PNG for the profile, issues a missing one), `ReplaceQr` (Manager+, reason required, audit `QrReplace`; the old code stops working at once here and elsewhere after Sync).
- **Check-in** (`CheckInForm`): **Scan QR code** opens the camera beside the form. A read code only selects the athlete, exactly like picking the name: the same evaluation, once-a-day rule, denied entry and override request, and staff still press the button. The athlete's photo (or initials) now shows beside the verdict in every check-in, so the desk sees who is using the code. The scanner stays on for the next athlete, and opens again next time if it was left on (until the app closes).
- **Camera** (`backend/UI/Camera`): OpenCvSharp4 4.10.0.20241108 + runtime.win (Apache-2.0; the runtime adds about 60 MB), DirectShow then Media Foundation, 1280 × 720 asked for. `CameraView` shows the picture mirrored but keeps and reads the true frame; ZXing.Net 0.16.9 (Apache-2.0) reads about 7 frames a second on the camera's own thread (`QrReading`); the same code is reported again only after 3 s. The camera is on only while its window or panel shows. `CameraView.Disabled` (tests and the UI probe) never opens a camera.
- **Photo** (`PhotoCaptureForm`, `PhotoImage`, `PhotoService`): Take photo or Choose file, Switch camera; kept as the centre square, 600 × 600 JPEG (q 88, about 30–80 KB), a phone picture's EXIF orientation applied. **Consent is required** (tick box: the athlete, or the guardian for a minor). Any staff member may give a photo to an athlete who has none (at registration: step 1 of the wizard, saved after the enrollment and never undoing it); replacing or removing needs a Manager or Admin (the photo is what the desk checks). Audit `PhotoAdd` / `PhotoChange` / `PhotoRemove`.
- **API** `POST api/photos` (multipart `file`) and `POST api/photos/delete` (`PhotosController`, `CloudinaryClient`, `PhotoSettings`): branch key, suspended club refused, 3 MB, JPEG/PNG judged by the first bytes, 300 uploads per club per day, a random name in `{Folder}/{club code}/athletes/` so addresses can't be guessed, deletes only inside the club's own folder. Signed upload and destroy (SHA-1 of the sorted parameters + secret; checked against Cloudinary's documented example). The provider's log keeps the outcome and the random name only.
- **Offline**: a photo taken without a connection waits in `%LOCALAPPDATA%\NTA_CRMS\photos\pending` (shown on that PC with "Uploads with the next Sync") and the **Sync** button uploads it before backing up the rows; a replaced photo that couldn't be deleted is retried there too. `photos\cache` keeps downloaded photos so profiles and check-ins show them offline.
- **Welcome email**: sent with the athlete's QR code as it is at sending time: the approved text unchanged as plain text, an HTML copy of the same text with the code under it (inline image), and the PNG as an attachment. The review window says "Sent with the athlete's check-in QR code"; the built-in welcome wording now says to show the code at the desk (a club's own wording is kept). The welcome email exists from the Standard plan (Lab 2), so a Basic club gives the code from the profile (Save QR code image...).
- **Settings** (API only, User Secrets): `Cloudinary:CloudName`, `Cloudinary:ApiKey`, `Cloudinary:ApiSecret` (or `Cloudinary:Url` / `CLOUDINARY_URL` = `cloudinary://key:secret@cloud`), `Cloudinary:Folder` (default `nta-crms`), `Photos:Mode` (`File` for tests, `Disabled`), `Photos:FileFolder`, `Photos:DailyCapPerClub`. `set-cloudinary-secrets.cmd` pastes the secret hidden and tests it with Cloudinary's ping before saving (uploads nothing). All three were in place on 2026-12-07, and a live check with the API's own code passed: ping, signed upload, download over https, signed delete (a 1 × 1 test image in `nta-crms/_connection-test`, deleted again).
- **Seeders**: the demo seeder registers through the services, so every demo athlete gets a code and the Standard/Premium demo welcome drafts go out with it. No demo photos (none would be real people). Existing tenant athletes get codes at the next start-up. `reset-demo-data` lists, in its dry run, athlete photos that stay on Cloudinary after a reset (delete the folder there if they should go).
- **Privacy note**: photos are mostly of minors. Their addresses are random but public to anyone who has one (Cloudinary "upload" delivery). A later step could switch to Cloudinary's authenticated delivery, with the API signing each address.
- **Tests**: lab2-tests section 30; `tools/dev/photo-qr-check` (QR read back from camera-like pictures, the photo crop and EXIF, the two controls); UI probe pictures `dlg-profile-qr`, `dlg-photo`, `dlg-checkin-scan` (the profile's code is read back from the window picture).

### 9.32 Speed, and what was cut off, faded or blurred (2026-12-07, not committed)

Asked by Angga after trying the photo and QR update: "optimizations and refactoring ... to improve speed", and UI fixes: "some buttons are cut off, some are faded or blurred, and some ui elements are cut off". A restore point of every uncommitted file from before this work is in `tools/backups/20261207-before-optimizations.zip` (git-ignored). Angga's screen is 1366 x 768 at 100% scaling, so nothing here is a DPI effect.

**How the problems were found.** The UI probe has a **fit check** now (`tools/dev/ui-probe/FitCheck.cs`, on by default, `NTA_UI_FIT=0` turns it off). After each tab and each dialog is drawn it prints `(fit)` lines for: every text the skin's painters had to shorten with "…" or could fit only by giving up their side room (`Painters.Misfit`, a hook that is null in the app; buttons, pills, the sidebar, titles, eyebrows, chips, table headers and chips, the skin's drop-downs); plain labels, check boxes and read-only boxes too small for their text; table columns whose values are cut (`NTA_UI_FITDEBUG=1` adds every column's width, mode, minimum and weight); controls partly covered by a sibling or reaching past their panel; and dialogs taller than a 1366 x 768 screen leaves. The probe also opens the Lab 1 dialogs now, the way staff open them (`Lab2Probe.MoreDialogs`: add/edit lead, suspend, void charge, log/resolve feedback, automatic email, add/edit staff, every catalog list's Add, correct dates, correct belt), so they are pictured and checked with the skin on. `NTA_UI_KEEPDB=1` keeps the Lab 2 database between runs (seeded once; a rerun takes minutes instead of a quarter of an hour). Time limit 20 minutes.

**Faded and blurred.**
- **Disabled controls** (`Painters.Unavailable`, `UnavailableFace`): a disabled button kept its raised face, washed with the surface colour, with its text mixed into it: 1.9:1 on a dark button (Save payment, Take photo, Use photo, Record payments) and 2 to 2.4:1 elsewhere. That read as faded and soft. Every disabled button, round button, pill, sidebar entry, drop-down, date field and spin arrow is now a flat shape lightly carved into the surface, with clear muted text: 3.5:1 by day, 6:1 at night (enabled text is 8.9:1). `Look.Mix(a, b, t)` keeps `t` of the FIRST colour.
- **Letterpress copy on small text**: version 3 drew a light copy of selected text 1 px down and right. On the sidebar, the module pills, the selected table row and the Catalog list (8.75 to 9.5 pt) it read as a blur. It is kept for text of 12 pt and more (titles, the dashboard's numbers) and dropped below that (`Painters.EmbossFrom`).
- Checked and not changed: the interface font Bricolage Grotesque has no hinting (its instances come from a variable font), Atkinson Hyperlegible has. On screen the difference is small. Hinting it would need `ttfautohint` (not installed; installing it needs Angga's OK). A probe picture set of 2026-12-07 06:08 showed the semibold text heavier than every other set before and since; it was that run, not a change.

**Cut off.** Found by the fit check at 1366 x 768:
- Payments: the totals under the list ran under **Void charge** (the label's designer width only held on the designer's panel width). `UiKit.EndBefore(label, buttons...)` keeps such a label ending before the first visible button. The counter's charge-type prompt "Pick the athlete payee first" was cut: now "Athlete first".
- Collect fees: **Record payments** was shortened: the button is 160 px wide now (Cancel moved left).
- New campaign: the second sentence ("Creating saves a draft...") was not shown at all: the label is 58 px tall, the buttons and the window 22 px lower.
- Catalog dialogs: the hint (existing entries plus the rule) was measured in the designer's font, before the skin's wider one, and lost its last line: it is measured again when the dialog loads, and what is below moves down (`CatalogItemForm.OnLoad`).
- Prompt dialogs (`ReasonPromptForm`, `DateReasonForm`, `ChoiceReasonForm`, `MoneyReasonForm`, `DateTimePromptForm`): a long question (Void charge names the charge, the athlete and what voiding does) lost its last lines. `UiKit.FitPrompt` lets the question take the lines it needs and moves everything under it, and the window's bottom, down.
- Athlete profile: a value longer than one line ("30/30 sessions toward Brown (ready to test)", payments with a refund) takes a second line instead of being cut.
- Promotion tests and Tournament rosters: the event line (date, venue, organiser, deadline, status) takes a second line when it needs one (`UiKit.GrowToFit`; "Upcoming" was cut off).
- Lead editor: the "Added ..." line sat under **Convert to athlete**. Its place was decided from `btnConvert.Visible`, which reads false until a form is shown; it follows the rule itself now. The follow-up hint has room for its third line.
- Add stock item: "Reorder when stock is at or below *" ran into "Opening stock" (and hid the *): now "Reorder when at or below *".
- Reports: when the key figures of a strip don't all fit, each column gives up the same share of what it needs (all the same width cut "Promotion pass rate" beside a short "At risk now").
- Drop-down lists open as wide as their longest choice (up to 640 px), measured when they open (`UiKit.Bind`).
- **Table columns** (`GridSkin.Fit`, every skinned table): the screens give their columns fixed shares, so a date, an amount or a status chip kept room it didn't use while names, events and notes beside it ended in "…". Each column's content is measured (header and up to 250 rows as the table shows them, in the bold of a selected row). A table where nothing is cut keeps the screen's proportions. Otherwise the columns get fixed widths: what each needs when there is room for all of it, the spare shared in the screen's proportions; if not, no column is narrower than the screen's proportions made it unless it needs less, the room the short ones give back goes first to the row's name (the first column) and then to the columns closest to fitting, and the widest text that is cut anyway (a note, a division) gives some of its room, down to 100 px or 60% of its share, so a name, a belt or a status chip shows whole. Fitted again when the data, the rows or the width change. Columns a screen draws itself keep their width (`GridSkin.Drawn`: the Configuration switch, the Inventory stock chip, the dashboard's check-ins, the Emails recipient). A table given new data makes new columns that copy the old ones' settings, so fitted columns are remembered by name. Still shortened, with the whole text when pointed at: long event names in Payments' "For", long divisions and notes in the event screens and pickers, and Retention Insights' sentences; the event lists beside the rosters have no room to spare at 1366 px.

**Speed.** Measured with the UI probe's benchmark (`NTA_UI_BENCH=1`; `NTA_UI_BENCH=warm` first runs the sign-in warm-up; each tab is now timed on its first visit and again) and a service timing harness that records every SQL command through EF's DiagnosticListener, on the Standard demo data on LocalDB, on this 8 GB PC with about 0.6 to 1 GB free:

| | Before | After |
|---|---|---|
| Main window open with the Dashboard | 2.97 s | 1.1 to 1.3 s (2.6 s with the PC short of memory) |
| Reports, first visit / back to it | 3.29 s / 1.2 to 2.1 s | 1.5 to 1.9 s / 0.74 s |
| Payments, first visit | 1.72 s | 1.28 s (again: 0.28 s) |
| Average first visit of a tab / back to it | 0.66 s / - | 0.45 to 0.48 s / 0.24 s |
| Unpaid row into the payment counter | 233 ms | 57 to 141 ms |
| Scrolling Attendance (1000 rows), per step | 29 ms (slowest 110) | 11 to 16 ms (slowest 16 to 32) |
| A full repaint of the window | 101 ms | 57 to 99 ms |
| Payments list (Unpaid, the default) / All | 165 to 180 ms / 155 to 190 ms | 27 to 35 ms / 133 to 145 ms |

- **Payments list** (`PaymentService.List`): it read whole charges, athletes, payments and refunds in three split queries. Now one query reads only the shown columns, and a status filter narrows the rows in SQL first (Unpaid and Overdue are stored Unpaid; Paid and Refunded are stored Paid). Checked identical, byte for byte, with the old code over 3,150 filter combinations (Admin and Desk Staff) and every athlete's counter context.
- **Every screen warmed while signing in** (`UI/Warmup.cs`): EF prepares each query the first time it runs (100 to 850 ms per screen; the graph drawing 1.3 s the first time). The warm-up ran only five lists; now it runs every screen's reads with each screen's starting filters, under an Admin session so the Admin-only reads are prepared too, and draws one small graph (about 3 s in the background). Reads only: nothing that writes (Retention.Refresh, Trials.DraftDue, Campaigns.Refresh, QR codes).
- **Payment counter**: clicking an unpaid row refilled the whole athlete list each time; now only when it changed.
- **Painting**: spaced capitals (eyebrows, every table header) measured each letter twice per repaint; widths are kept per font now. A table's line under each row read the next row with `Rows[i]`, which unshares it; it reads the row state instead.
- **Reports** keeps its page when the figures, graphs, graph filters, period, branches, size and colours are the same as on screen (`ReportsTab.Signature`); it used to rebuild about 150 controls and draw the six graphs again on every visit. Any difference rebuilds it as before; the exports always use the fresh report.
- Dashboard: the scheduled trials are read once for the two cards that use them.
- Not changed (measured, small or risky for the gain): the lookups each service loads (about 10 ms), Retention Insights' evidence (about 120 ms, analysis), the Emails tab drafting what became due on each visit (about 65 ms, it writes), the Payments list with All charges (the database answers in 10 to 35 ms; reading its 300 rows into the app takes about 100 ms; two plain queries joined in memory would be faster), building the Payments tab and its counter the first time (about 0.8 s of window building). Timings on this PC vary up to twofold from run to run with the free memory; the ranges above are several runs.


**Tests (2026-12-07, LocalDB):** UI probe full run 30/30 and the quick run 10/10 by day and at night (fit check on); Lab 2 tests 375/375; end-to-end 285/285 (its "status filter" check now looks back 30 days instead of 60: on some days the demo data put 1,000 allowed check-ins in 60 days, the list's cap, and the check failed though nothing was wrong); Lab 3 tests 67/67; photo and QR check 16/16. Build: 0 warnings, 0 errors.

### 9.33 Non-functional pass: robustness, growth, memory (2026-12-07, not committed)

Asked by Angga after 9.32: "i need the app to be fast and optimized. have we really done everything possible to optimize and enhance code structure and overall robustness? lets focus on non functional requirements now". The answer was no: 9.32 fixed what the screens showed and what the benchmark measured, not what happens as a club's data grows, when the PC runs short of memory, or with unusual input. Restore point of every uncommitted file from before this pass: `tools/backups/20261207-before-nfr.zip` (git-ignored).

**How it was checked.**
- The .NET analyzers for performance, reliability, security and usage, every rule on (a one-off build with `-p:AnalysisModePerformance=All` and the same for Reliability, Security and Usage): 371 findings. Most are style, or false alarms (controls are disposed by their parent; timers and tooltips disposed in a `Disposed` handler). The real ones are fixed below.
- A club after five years: `tools/dev/perf-check` seeds the Standard demo year, then `--scale=4` copies every day-to-day record four times, each copy one more year back (270 athletes, 21,000 check-ins, 1,500 charges, 650 leads, 2,700 emails, 8,000 audit rows). Every screen's service is timed with each query's time.
- SQL Server's Query Store on the test database (`--grants`): how much working memory each query asks for, and how long it waited for it.
- Before and after each change, the outputs it touches (`--dump2`: 504 lists and figures on the five-year data, Admin and Desk Staff) were compared.

**Found and fixed.**
1. **A list of more than 2,070 ids failed (EF Core 10.0.0 bug).** A query that filters on a list (`ids.Contains(x.Id)`) is sent with one SQL parameter per id. With 2,071 to 2,100 ids EF itself fails with "Attempted to divide by zero" (`SqlNullabilityProcessor`, parameter padding); from 1,300 to 2,070 ids each query takes 0.4 to 0.8 s (every list size is a new statement for SQL Server to compile). The Leads list passes the id of every lead, so a club with 2,071 or more leads could not open Leads (reproduced with the real service at 2,080 leads). Every query whose list grows with the club's data now goes through `QueryLists.WhereIn(x => x.Key, ids)` (NTA.APPLICATION/Common): up to 100 ids it sends one parameter per id as before; a longer list goes as one JSON parameter (`EF.Parameter`, read with OPENJSON): 6 to 12 ms from 1,000 to 5,000 ids. Checked at 55 list sizes from 0 to 5,000, the 2,071 to 2,100 range included: no failure, every answer the same as counting in memory. The 100-id limit is measured, not guessed: for 5 to 40 ids the per-id form needs no working memory at all (SQL Server seeks the index), while the JSON form needs 544 KB to 1 MB, which on a PC short of memory means a 25-second wait (item 3); from about 200 ids both need about 1 MB. Callers: Leads, Trial bookings, the Emails list's recipients, campaigns (names, audience, drafting), the membership ledger, the at-risk list's emails, report breakdowns, event fees, payments (collect, pay, refund), promotion tests, tournaments. There is no "not in" version: SQL Server reads NOT IN over a long JSON list row by row (0.3 s at 1,000 ids, 1.1 s at 5,000); `EventFees.Earlier` now leaves an event's current fees out in memory (an event has tens of fees). The branch scope in every query keeps EF's default. OPENJSON needs database compatibility level 130 or more; the SQL Server 2025 instances and LocalDB are at 170. The API's sync lookup (`SyncEngine.LoadTyped`, at most 1,000 rows per push, on the cloud databases) was left as it was. **Rule for new code: a list built from data goes through `WhereIn`.**
2. **Over-long text was a database error.** Lab 1's lead and athlete forms have no length limits and their services did not check lengths, so a first name of 101 characters (or a 31-character contact number, interest notes over 1,000 characters, an address over 500) ended in SQL Server's "String or binary data would be truncated" as an "Unexpected error", and errors.log received what was typed (reproduced for every lead field and for athlete registration). `AuditSaveChangesInterceptor` now checks every new or changed text against its column (the model's `HasMaxLength`) before any save and stops with `FieldTooLongException`: "First name can be at most 100 characters (150 entered). Shorten it, then save again." The app shows it as a plain warning over the same window; nothing is saved and nothing is logged. It covers every screen, the Provider Console and the API. Lab 1's rules are unchanged; services that already give a field-specific message (catalog names, campaign texts) still do, first.
3. **SQL Server's memory waits, and the two lists that asked the most.** On this 8 GB PC SQL Server reported its physical memory as low and made queries wait for working memory (wait type `RESOURCE_SEMAPHORE`): 25 s each time, SQL Server's default limit for that wait, once 203 s. Beyond the app's 30-second command timeout this is the "The wait operation timed out" of 9.24. Nearly every query asks for at least 512 KB (any sort or grouping), so this is the PC's memory, not one query; to confirm it on an instance, read `sys.dm_os_wait_stats` (RESOURCE_SEMAPHORE) and `sys.dm_os_process_memory` (`process_physical_memory_low`). The Emails list asked for the most, 21 MB on the five-year data, because it read and sorted every email's subject and full text to show recipient, type, status and date; the Leads list asked for 6.7 MB (interest notes). Both now read only the columns they show. Measured side by side on the same data: Emails 21 MB and 45 to 55 ms before, 5.3 MB and 15 to 17 ms after; Leads 6.7 MB and 19 to 23 ms before, 3 MB and 12 to 13 ms after. Same rows and values (the 504 outputs compared). Emails drafted in the same moment (one sign-in drafts them together, with one CreatedAt) are now ordered by id; SQL Server returned them in any order before, so they could swap places between refreshes.
4. **Database work on the screen's thread after a network call.** Saving or removing an athlete's photo (enrolment wizard and profile) and the licence check while signing in did their database work on the screen's thread once the cloud had answered; during a memory wait the window froze. They run in the background now, as sending email already did.
5. **Small leaks in a day-long session.** The cancel-membership dialog left a tooltip window behind each time it opened; an icon drawn for the first time left a GDI+ matrix for the finalizer; the classic look (skin off) created three fonts on every repaint of every dashboard card.
6. **Failures nobody saw.** The start-up's best-effort steps (age categories after birthdays, QR codes for older athletes) swallowed their errors; they go to errors.log now and still never stop the start. Errors of background tasks nobody waits for are logged too (`TaskScheduler.UnobservedTaskException`).
7. **About 1 check-in code in 200 could not be read by the app's own scanner.** Found when the UI probe's profile-QR check failed once. ZXing's detector misses a few data patterns, at most sizes, even in a clean image: 23 of 5,000 random codes were not read from their saved image (8 pixels per module), and such a code read at only 0 to 5 of 13 sizes. For a club of 300 athletes that is a three-in-four chance that someone's code scans only at certain distances, or not at all. (ZXing's "pure barcode" mode reads most of them, but it skips finding the code in the picture, which a camera frame needs.) `AthleteQr.NewToken` now issues a code only once it reads back with the scanner's settings (ZXing.Net 0.16.9 added to NTA.APPLICATION, the version the desktop app scans with), from its saved image and as drawn around the profile card's size (150, 168 and 188 px): 0 of 5,000 issued codes fail from the saved image. Issuing a code takes about 10 ms instead of about 1. Codes issued before this change are unchanged: replacing one changes the athlete's code, so that is Angga's decision (asked). About 1 code in 1,000 still doesn't read from a picture of the profile card at exactly 168 px though it reads saved and at other sizes; the UI probe then reads the image the card shows. `tools/dev/photo-qr-check` has a new check (every issued code reads back, 2,000 of 2,000): 17 checks.
8. **Hardening.** Windows functions load from System32 only (`DefaultDllImportSearchPaths`, against DLL planting); the cloud HTTP client renews its connections every 5 minutes, so a changed address of the cloud API is picked up without restarting the app.

**A club after five years, with these changes** (`tools/dev/perf-check --scale=4`, warm runs; 2,080 leads after the crash test topped them up). Timings on this PC swing up to twofold with free memory, so compare only figures measured side by side (items 1 and 3):

| Screen (its service) | Five-year club, warm |
|---|---|
| Leads list with the stage counts (2,080 leads) | 26 to 68 ms (before: failed at this size; 156 to 186 ms with 650 leads) |
| Emails list (2,700 emails) | 23 to 34 ms |
| Dashboard / the at-risk refresh at sign-in | 151 to 191 ms / 110 to 123 ms |
| Payments, Unpaid / All | 82 to 102 ms / 49 to 104 ms |
| Payment counter, one athlete | 49 to 69 ms |
| Attendance, last 7 days / any date | 15 to 29 ms / 51 to 58 ms |
| A promotion test with its entries / the athlete profile | 110 to 136 ms / 122 to 127 ms |
| Retention Insights' evidence | 199 to 218 ms |
| Reports, 6 months / with its six graphs drawn | 193 to 224 ms / 284 to 293 ms |
| Every other list | under 85 ms |

**Reviewed and not changed.**
- Security: passwords use PBKDF2-SHA256 with 210,000 iterations, a random salt and a constant-time comparison; branch keys are 32 random bytes of which only the SHA-256 is stored; QR tokens are 16 random bytes; the API takes the club and branch from the key, never from the request. Signing in takes a little longer for a known email than an unknown one (the hash runs only for a known email); on a desktop whose database sits on the same PC that reveals nothing the database file doesn't, so Lab 1's sign-in was left as it is.
- Sync: batches of 500, rows marked synced only after the cloud confirms, rows edited during a push stay pending, the cloud schema checked before writing.
- Growing with history but small at five years: belt-session counting reads every let-in on record (about 10 ms of SQL); Retention Insights reads the whole history by design (its evidence, about 0.2 s); drafting due emails reads every open lead with its trials (about 0.3 s at 2,080 leads, when the Emails tab opens).
- No schema change: a new index would need "Apply cloud schema" for every club before it could back up again.
- A compiled EF model or ReadyToRun: the model is built behind the sign-in screen, and a compiled model must be regenerated after every model change (forgetting gives wrong results).
- Dialogs still read their data on the screen's thread (20 to 200 ms normally; during a memory wait they freeze until SQL Server answers). Moving every dialog's loading to the background touches dialogs from Lab 1 to Lab 3; proposed, not done.

**Tests (2026-12-07, LocalDB):** Lab 2 tests 375/375; end-to-end 285/285; Lab 3 tests 67/67; photo and QR check 17/17 (new: every issued code reads back); UI probe full run 30/30 and the quick run at night 10/10, all on the final code. Earlier runs during this pass stopped or failed because of the PC's memory, not the code: "The wait operation timed out" while seeding (SQL Server waited up to 122 s for working memory), an "__EFMigrationsLock" error at start-up, and the probe's first database taking more than 30 s to create while Windows had 86% of its memory committed; each passed when rerun after LocalDB was restarted. One full run failed the profile's QR check, which led to item 7. Also run: the over-long text test (every lead field and athlete registration), `WhereIn` at 55 list sizes, the 504-output comparison, the Leads list at 2,080 leads, and 5,000 issued QR codes read back from the saved image and the profile card. Build: 0 warnings, 0 errors (app, API, Provider Console, UI probe, perf check).

### 9.34 Scan of 2026-12-11: did 9.33 work, and is the logic sound with two desks at once?

Asked by Angga: "commit. perform another scan. is the systems robustness and logic strong as of the moment? can we confirm the previous optimizations worked?" Everything up to 9.33 was committed first: `92f9636` on `lab2-revision-lab3` (not pushed).

**Analyzers again** (the same build as 9.33): DLL search paths 17 findings to 0; undisposed objects 32 to 30 (the two new ones are false alarms: the HTTP handler belongs to the app-wide client, and an icon's bitmap is returned into the icon cache); the rest are the findings reviewed in 9.33.

**9.33 confirmed on a fresh five-year database** (`tools/dev/perf-check`, 2,080 leads), on a day the PC was short of memory (seeding took 237 s instead of 89, the five-year copy 1,422 s instead of 226, every screen 2 to 3 times slower than on 2026-12-07, changed or not):
- The Leads list loads at 2,080 leads (95 to 127 ms); before 9.33 it failed at this size.
- Memory requests as in 9.33: the Emails list 5.4 MB (the old query 21.4 MB), the Leads list 3 MB (old 6.7 MB).
- That day's memory shortage showed the difference directly. In the same session the old Emails query waited 25.7 s and 45.1 s for working memory (beyond the app's 30-second limit: "The wait operation timed out"), while the new Emails and Leads queries waited 0 ms.

**Two desks at once** (new: `perf-check --two-desks`): the same action on the same record from two signed-in sessions at the same moment, 10 to 15 times each, then the database is checked.

| Action | Before | After |
|---|---|---|
| Pay the same open charge | safe: one payment, the other "just paid from another workstation" (unique index) | unchanged |
| Check in the same athlete | safe: one let-in (the day lock) | unchanged |
| Renew the same athlete's membership | both desks charged for the same period (10 of 10); the membership was extended once | both payments buy consecutive periods, as two renewals in a row do |
| Convert the same lead | 10 leads became 20 athletes | 10 converted, 10 refused: "This lead is already Converted and cannot be converted." |

Fixes: `PaymentService.RecordPayment` and `LeadService.ConvertToAthlete` now run their body (`Record`, `Convert`) inside `InTransaction` after locking the row they read first (`SELECT ... WITH (UPDLOCK, HOLDLOCK)` on the athlete or the lead), as check-in already locked the athlete's day. The second desk waits a few milliseconds for the first to commit, then reads what it wrote. No rule, message or schema changed. Checked by reading, already safe: refunds (one per payment, unique index, "just refunded from another workstation"), belt-test and tournament entries (unique index, handled), automatic emails and at-risk flags (unique index, retried). Voiding the same charge twice leaves it void once with two audit lines: harmless.

**Rule for new code:** a save that reads a value and writes something worked out from it (an expiry, a status) runs in `InTransaction` and first locks the row it reads.

**Tests (2026-12-11, LocalDB):** Lab 2 tests 375/375; end-to-end 285/285 (its first try stopped at its first step: creating its test database timed out); Lab 3 tests 67/67; photo and QR check 17/17; `perf-check --two-desks` all four actions safe. UI probe: every check passed on the final code, over two runs. The quick run passed 10/10 (demo data seeded through the locked renewals, every Lab 2 dialog). The full run passed its first 22 checks (Provider Console, the three tier passes, every Lab 1 and Lab 3 dialog) and then reached the probe's 20-minute limit while seeding the Lab 2 demo data, because the PC (up since 2026-11-21, 18.3 of 22 GB committed) was slow. Earlier attempts that day stopped while seeding: SQL Server ran on 53 to 75 MB (once error 701, "insufficient system memory") and waited up to 34 s for disk reads. Lock waits stayed under 2.5 s in every run, so the new row locks were not the cause. Build: 0 warnings, 0 errors (app, API, Provider Console, UI probe, perf check).

### 9.35 Unreadable QR codes from before 9.33 are replaced (2026-12-11)

Angga's answer to the open question of 9.33 item 7 ("RE CHECKED, EXECUTE CHANGES"): check the existing codes and replace the ones the scanner can't read.

**Read-only check of the real workstations** (SELECTs only, with the app's `AthleteQr.IsReadable`): Tenant A - Main 2 of 26 codes unreadable (Maria Soriano, Angelica Villanueva); Tenant B - Main 0 of 32; Tenant C - Main 0 of 28; Tenant C - Branch 2 not yet opened since the photo and QR update (no QrToken column yet), so its codes will all be issued checked.

**The change.** `AthleteQr.ReplaceUnreadable` runs at start-up after `IssueMissing` (Workstation.Prepare, best effort, errors to errors.log), once per branch: it checks this branch's own athletes' codes, gives each unreadable one a new, checked code, writes a "QR code replaced" audit line per athlete ("The old one could not be read by the scanner and no longer works; give the athlete the new one (profile, Save QR code image)."), and one "QR codes checked" line (`AuditActions.QrCheck`, "26 check-in QR codes checked with the scanner's reader; 2 replaced") that marks the branch as done, so later starts skip it. The lines are by "The app (automatic)": `TenantLookups.UserName(Guid.Empty)`; no account has that id. Single writer: only the owning branch replaces its athletes' codes; they reach the cloud with the next Sync. Nothing changes until Angga opens each workstation.

**What staff do:** at Tenant A, open Maria Soriano's and Angelica Villanueva's profiles and give them the new code (Save QR code image, or show the profile's QR). Their old codes didn't scan reliably anyway.

**Tests:** Lab 2 section 30 has 4 new checks (an unreadable code is replaced and a readable one kept; the audit lines; once per branch; the audit list shows "The app (automatic)"): 379/379. Lab 3 tests 67/67; end-to-end 285/285; UI probe quick run 10/10 (the app's start-up runs the new step). Build: 0 warnings, 0 errors.

### 9.36 Desk safety and responsiveness: backup reminder, unsaved changes, keys, dialogs read in the background (2026-12-11)

Asked by Angga after 9.35 was pushed ("what other optimizations can we do? list them by value and relevance"), then "implement in order based on your recommended order". The list, in that order: (1) warn when the cloud backup is old, (3) ask before unsaved changes are lost, (4) keyboard shortcuts, (2) read dialogs' data in the background, (5) a SQL Server memory step for club PCs. Not built (proposed, lower value): remembering column widths and filters per user; indexes (only together with the next schema change, because every club would have to "Apply cloud schema"); a compiled EF model / ReadyToRun (the model is built behind the sign-in, and a compiled model must be rebuilt after every model change). No schema change, no service rule changed; Lab 1 flows unchanged.

**1. Backup reminder.** Sync stays manual (Lab 2 decision). New: how long changes have waited.
- `SyncEngine.PendingSummary` / `CloudSyncService.PendingSummary()`: the pending count (exactly as `CountPending`) plus the oldest pending row's `UpdatedAt` (UTC), one query per table. `PendingChanges` (NTA.APPLICATION.Sync) words it: "Cloud backup: up to date", "Cloud backup: 12 changes not backed up", and from one day on "Not backed up for 3 days: 12 changes" (`IsOverdue`, `OverdueAfter` = 1 day).
- The sidebar line uses it at start-up; overdue prints in the warning colour; its tooltip gives the oldest change's date and time.
- Log out, the title bar's X, Alt+F4 and the taskbar's Close window (all `SC_CLOSE`, caught in `MainForm.WndProc`) ask when changes wait: Yes = back up now, then log out / close (only if the backup worked; otherwise the window stays with the usual message); No = leave (the changes stay on the PC); Cancel = stay. Not configured, nothing waiting, or a count that takes over 5 seconds: leaves at once. `Close()` from code and Windows shutting down never ask (the UI probe relies on this).

**3. Unsaved changes.** `UnsavedChanges.Guard(form)` (backend/UI): Cancel, Esc or X on a dialog whose editable values differ from when it opened asks "Close without saving? What you entered here will be lost." (No is the default). Values are compared (text boxes not read-only, combos, numbers as typed, dates, check boxes, radio buttons, list selections, editable grid cells), so typing something and deleting it again closes quietly. A dialog closed by its save (`DialogResult.OK`) never asks; neither does one closed by code or by Windows. On in 16 dialogs: lead, staff, catalog item, inventory item, event, campaign, automatic email, email review, log feedback, resolve feedback, record results, stock movement, branch request, cancel membership, collect fees, override review (one line after `Skin.Attach`). The athlete form keeps its own question; the one-field prompts (reason, date) and the payment dialog don't ask. `UnsavedChanges.Disabled` is the probe's switch (its message-box watcher answers No).

**4. Keys.** In the main window, wherever the focus is (a dialog keeps its own keys): F1 opens or closes the page's "How this page works" card; Ctrl+1 to Ctrl+9 open the sidebar's modules in order (a locked module keeps its number and stays shut); and the open tab (`DataTabBase.HandleShortcut`) takes F5 (reload), Ctrl+F (its `txtSearch`), Esc in the search box (clear it) and Ctrl+N (its Add/New button, in this order: btnNew, btnRegister, btnAddLead, btnAdd, btnLog, btnCheckIn, only while shown and enabled, so the role, plan and read-only locks apply to the key as to the button). The help card's note lists the page's keys ("Keys: F5 reloads the page · Ctrl+F goes to the search box (Esc clears it) · Ctrl+N: Add lead · F1 opens or closes this card."). Leads keeps Enter to open the selected lead.

**2. Dialogs read their data in the background.** `Opening.Load(owner, read, out value)` (backend/UI) runs the read on a background thread; within 150 ms the dialog opens as before, otherwise "Please wait / Opening..." (`OpeningForm`, designer-built, the list spinner) shows with Cancel, keeps the window behind it painted, says after 3 s that the database is slow, and closes itself when the data is there. Cancel: the dialog doesn't open and the read is dropped. An error in the read comes out as before. The dialog itself is still built on the screen's thread with the data handed in. Moved: lead (lookups + lead), athlete add / edit / convert (lookups + athlete or draft), athlete profile, check-in (athlete list), catalog item (+ the list's other entries), staff (+ branches), automatic email, inventory item (+ categories), campaign (offers), log feedback (staff + athletes), cancel membership (preview), collect fees, email review, new event (defaults + first athlete list), add athletes (first list; `AthletePicker.Setup(..., first)`). Constructors the probe calls by reflection keep their old signatures (they chain to the new ones and read the data themselves). Not moved (proposed): the payment counter's reads (they run on every athlete pick and feed Save directly; needs its own pass), the check-in preview after picking an athlete, and tab buttons that read an event's details before opening its dialog.

**5. SQL Server on a club PC.** The freezes measured in 9.33/9.34 came from SQL Server short of memory (memory waits, error 701), not from the code. For a club PC: one SQL Server Express instance (its branch database only), started automatically, with a memory cap; `tools/fix-sql-memory.cmd -Instance <name> -CapMb 1024` sets it (administrator; restarts only that instance; nothing is stopped). 1024 MB is a recommendation for an 8 GB PC (512 MB is Express's minimum and what the demo laptop's four instances use), not a measured optimum. Without arguments the script does what it did (the demo laptop's four instances at 512 MB, then stops Tenant B and C). A PC that has run for weeks with Visual Studio and browsers open (this one since 2026-11-21) should simply be restarted before a demo.

**Tests:** Lab 2 tests 385/385 (new section 31: the sidebar wording, overdue from one day, the count equals Sync's, a change three days old reads "Not backed up for 3 days", a backup clears it); end-to-end 285/285 (after a test-data fix: section 16 took the third expired athlete blindly, and on 2026-12-15's demo data the revenue checks had renewed that same athlete, so the check-in was allowed and "Only a denied check-in needs an override."; it now takes one still expired and not in today, and says when it had to skip one); Lab 3 tests 67/67; UI probe quick run 11/11 with the new check "Desk safety and speed" (a typed generic dialog asks and No keeps it open, an untouched / typed-back / saved one closes quietly; a quick read opens straight away, a 0.9 s read shows Opening... and opens, Cancel stops waiting in 0.2 s, an error in the read comes out; Ctrl+2, F1 with the keys line, Ctrl+F, Esc, F5, Ctrl+N opening Add Lead; the title bar's close asked about 7,287 changes not backed up and Cancel kept the window; Close() from code closed at once). The probe finds dialogs while skipping `OpeningForm`. Build: 0 warnings, 0 errors (the app and API).

### 9.37 Adding a branch, completed: the workstation appears, the key builds the database, the branch is set up (2026-12-15)

Asked by Angga: "lets focus on improving and completing the branch management logic". Already in place and kept: only Main asks for a branch (Branch Management); the Provider Console approves, which creates the branch and its key; the key is sent outside the app (e.g. Messenger); only Main consolidates (branch filter, combined figures); a branch sees only its own reports. Missing were (1) the sign-in list following the club's branches, (2) a database built only by the key, and (3) a set-up step with the branch's own Admin account. Angga's answers (2026-12-15): the branch creates its own Admin at its set-up (a narrow exception to "only Main writes staff"); new branches get no demo data; the workstation is named after the branch ("Tenant C - Toril"); a rehearsal reset tool. **Success means:** request → approve → "Tenant C - Toril" appears in the sign-in list by itself → its key creates its database (a key for another branch is refused first) → it has the club's set-up and zero records → nobody signs in before its Admin exists → that Admin signs in there only → Main's next Sync lists it in People; as often as wanted; Branch 2 and Labs 1-2 unchanged; a reset removes a rehearsal branch completely. No schema change (no "Apply cloud schema" needed).

**What a new branch gets, and what it is asked.** Seeded, nothing typed: the club's catalogs and settings come from Main at activation, because they are club-wide and Main's to decide (membership plans and their prices, fees, promos, belt ranks, age and weight categories, inquiry reasons, email templates, risk rules, the branch list). Payment methods and disciplines are lists built into the app. Asked at the set-up: only the branch's Admin account (name, email = sign-in name, password twice, 8+ characters). Not asked, on purpose: catalogs at a branch would compete with Main's (single writer). A brand-new club's own set-up (its Main) is not part of this.

**1. The sign-in list follows the club's branches** (`BranchWorkstations`, NTA.APPLICATION/Licensing). Demo laptop only: on when more than one workstation is configured, or with `Demo:AddApprovedBranches` = true/false. When the sign-in screen opens and whenever its list is opened (at most every 5 s, in the background), each configured workstation's saved licence is read (5 s connection limit); for every activated Main the cloud is asked with Main's own key (`GET api/branches`) which branches the club has; every active branch no configured workstation already is gets a workstation: name from Main's ("Tenant C - Main" → "Tenant C - Toril"), database on Main's instance ("NTA_TenantC_Main" → "NTA_TenantC_Toril"; letters and digits of the branch name; a name already on that SQL Server or in use gets the branch id's first 7 characters). Kept in `%LOCALAPPDATA%\NTA_CRMS\branch-workstations.json` **without connection strings** (made from Main's at run time). A branch removed from Master leaves the list on the next look; a branch later given a configured workstation is not listed twice. Real club PCs have one workstation and never look.

**2. The key builds the database.** `WorkstationProfile` has `BranchId`/`BranchName` for an added one. Picking it only checks whether its database exists (`CrmsDatabases.Exists()`, which throws when SQL Server can't be reached, so a stopped instance is never mistaken for "not created"); `Workstation.Pending` = not yet. The sign-in screen says "Toril is a new branch: not set up on this PC yet" with **Set up**. `LicenceService.ActivateAsync(key, devPw, ActivationOptions)`: checks the key with the provider; refuses a key of another branch ("This key is for … — Branch 2, not Toril … Nothing was created"); creates the database with every migration (the same schema as every branch); downloads the club's set-up; saves the licence. The activation window shows each step. A non-Main activation now requires Main's set-up in the cloud (Main's branch row, plans, belts) instead of staff accounts. An added workstation whose database holds another branch's licence refuses to open (remove it with the tool). No demo data for added workstations.

**3. The set-up (onboarding)** (`BranchOnboardingService`, `OnboardingForm`, designer-built). Required when the branch is new: not Main, no staff account has ever been homed there, no records. A branch already in use (Tenant C's Branch 2: 27 athletes, signs in with the club Admin) is never asked. Until then `AuthService.Login` refuses everyone at that branch ("This branch is new and not set up yet…"), and the sign-in screen shows **Set up branch** instead of Sign in; after activation the set-up opens by itself. Page 1: what arrived from Main (counts) and the built-in lists, "Records: none yet". Page 2: the Admin account. Create: the password is hashed on the branch PC; `POST api/onboarding/admin` (new `OnboardingController`) decides everything from the key: the branch, role Admin, home = that branch; refused for Main, for a switched-off club or branch, for an email the club already uses, and once any account has ever been homed at the branch (the door closes for good; after that Main manages its staff in People). It also writes the branch's own row into the club's cloud branch list if Main hasn't synced it yet (from Master, same id/name/address). The same account id on a retry returns the account (a lost answer can't make a second one). Then the branch downloads it at once; its audit log notes the set-up. The sign-in screen fills in the new email.

**4. Main takes the account in.** `BranchDownload.AdoptBranchStaffAsync`, at Main's Sync after the download: staff accounts in the cloud that Main doesn't have, homed at another branch Main knows, are written into Main's User table (marked synced); from then on Main is their single writer (People: roles, password resets, more staff for that branch). Read whole each time (the staff list is small; no cursor, so one held back because its branch isn't listed yet or its email is used is taken on a later Sync). The Sync message says "1 new branch staff account(s) added to People".

**5. Rehearsal reset** (development only): `remove-demo-branch.cmd Toril` (club TENANT-C by default; another: `remove-demo-branch.cmd "Name" TENANT-B`; no argument lists the added workstations). Shows what it would remove; asks for the branch name again. Refused for a Main branch, for a branch with a configured workstation (Branch 2), for one not in the list while a configured workstation can't be read, and while the CRMS app or the Provider Console is open (it never closes them). Removes, hard: from the cloud and local Master the branch's keys, its branch entry and the approved request that made it; from the club's cloud database and Main's local database its records, staff and branch row; from the club's other branch databases on this PC their copies of its staff and branch row (else the same email would clash at their next download); its own database (dropped) and its list entry. Safe to run again. Core: `tools/dev/remove-demo-branch/DemoBranchRemover.cs` (also compiled into the Lab 3 tests).

**The demo, click by click.** Tenant C - Main → sign in (Admin) → Branch Management → Request a branch ("Toril", reason) → Provider Console → Branch requests → Approve → copy the key (the "Messenger" step) → log out of Main → the sign-in list shows "Tenant C - Toril" → pick it → Set up → paste the key → the steps run → Activated → the set-up opens: what arrived from Main → Next → the Admin account → Create account → sign in as Toril's Admin (an empty branch, its own reports only) → log out → Tenant C - Main → Sync → People lists Toril's Admin ("Signs in at Toril"); Reports' branch filter offers Toril. Again with another name, or `remove-demo-branch.cmd Toril` (apps closed) and the same again.

**Tests:** Lab 3 tests 154/154 (was 67): Branch 2 is now set up before anyone signs in there; new sections 12-14: names; three rounds (Toril, Calinan, Mintal) of request → approve → the workstation appears with its database not created → another branch's key refused before anything is created → its key creates and activates it (steps shown) → the club's set-up, zero records → set-up required, even the club Admin refused → short / mismatched password, an email Main uses refused → Admin created, again harmless, a second one refused by the cloud, Main can't use the set-up door → the Admin signs in there only (People locked) → audit log → Main's Sync takes it into People ("Signs in at Toril"), it can't sign in at Main → Main resets its password and the branch gets it → its first athlete reaches Main's consolidated copy; the reset (Main and Branch 2 refused; the plan; every copy gone, including Branch 2's; Main's Sync doesn't bring it back); Toril again with the same database name and email, and Branch 2's next download takes the new account without a clash. Lab 2 tests 385/385 and end-to-end 285/285 (unchanged: Labs 1-2 untouched). UI probe: new check "New branch (9.37)" (picked without creating its database; Set up on the sign-in screen with Sign in off; the activation window names the branch; the set-up window's two pages fit; an empty account is refused in the window; pictures login-new-branch, dlg-activate-new-branch, dlg-onboarding-1/-2); quick run 12/12 (the first run's fit check caught the set-up's list cut at the bottom, 190 of 176 px; the window grew 28 px). Build: 0 errors.

**Documentation (2026-12-15, asked by Angga):** [docs/Branching_Guide.md](Branching_Guide.md) explains the whole flow (rules, sequence diagram, every check, where it is in the code, a one-minute explanation) with 31 pictures in docs/branch-flow/, taken from the real windows by the UI probe's new mode `NTA_UI_BRANCHFLOW=<folder>` (tools/dev/ui-probe/BranchFlowShots.cs: throwaway NTA_T_BF_* databases on LocalDB and the Debug API on port 5098, all removed at the end; message boxes are pictured too, MessageBoxWatch.NextShot). The pictures showed the "Request a branch" window's intro cut after two lines: the label got a third line and the fields moved down 18 px (designer only). ERD for draw.io: docs/erd/NTA_CRMS_ERD.drawio (File > Open, or Extras > Edit Diagram and paste) and docs/erd/*.mmd (Arrange > Insert > Advanced > Mermaid), regenerated from the code with tools/dev/erd-generator.

### 9.38 QA round: validation, PDF-only locked reports, ten-row pages, offers and campaigns for chosen people, findings from the report (2026-12-16)

Asked by Angga after the Lab 3 QA. Schema change: migration `20261215205426_OffersAndAudiences` (Promo: Kind, Eligibility, MembershipOnly, OncePerPerson; Campaign: AudienceRule, AudienceText, FindingCode). **Cloud databases need Provider → Tenants → each club → Apply cloud schema (A, B, C).**

**1. Validation, every form** (`NTA.DOMAIN/Services/InputRules.cs`, used by the services; the forms show the same words before saving through `InputGuard`). Names: letters with spaces, hyphens, apostrophes and periods, no numbers or symbols. Email: name@domain.ending, misspelled big providers and ".con" caught with the likely address. Contact numbers: 7-15 digits, + only first. Emergency contact: a name and a number of 7+ digits. Reasons and notes: real words (3+ letters). Titles (events, plans, offers, campaigns): letters, digits and common punctuation. Passwords: 8+, a letter and a number, not a common password, not the email name. Tournament/test deadlines not in the past for new events. Athlete photos: only JPG/PNG/BMP by name AND content (a PDF, also renamed .jpg, is refused: `PhotoImage.FileProblem`); the service stores JPEG bytes only.

**2-3. Reports: PDF only, locked, cleaner.** The Excel button and `ReportExport.ToXlsx` are gone (roster and test-list Excel exports are kept: they are working lists, not submitted reports). The PDF: a title band, the facts, "1 What needs attention", "2 Key figures" grouped by area, numbered graphs with their tables, unpaid by age, how each figure is counted, "End of report". Locked with AES and a random owner password nobody is given: opens and prints with no password, text can be copied, nothing can be changed, annotated or re-assembled. A reference `RPT-yyyyMMdd-HHmm-XXXX` on every page and in the file name; the export is kept in the audit log under it ("Report exported").

**4. Ten rows a page** (`backend/UI/GridPager.cs`): every list in the club app (not the Provider Console) shows « ‹ Page 3 of 13 › » and "Showing 21-30 of 127" under it, added by code (no designer changes). A filter, pill or date change starts at page 1; a reload after an edit keeps the page; a kept or new row is found on its page (`Reveal`). Select all, counts and column widths use the whole list. Athlete Records cards follow the same pages. Payments picks no row after a page turn (as after a reload). Not paged, on purpose: Record results (a data-entry sheet: every participant must be visible before saving), the consolidation and aging summary tables, the dashboard and profile "latest 10" lists (the dashboard went from 12 to 10), a lead's trial history box; profile promotion/tournament history pages only when it has more than ten rows.

**5. Offers and campaigns.** An offer (Business → Catalog → Promos, `OfferForm`) has a kind (general, seasonal, loyalty, early renewal, win-back, welcome, event), percentage or fixed amount, dates, who may use it (everyone, or only the people a running campaign sent it to), memberships only, once per person, and a live summary sentence. Enforced at registration, lead conversion and the payment counter (`OfferEligibility`, `PricingRules.PromoProblem`); the counter lists only offers the person may use. Campaigns are planned in `CampaignWizardForm` (replaces CampaignForm): 1 Basics (name, goal, why, dates, measure days, hold-out from 20 people), 2 Who (everyone = active members; members by membership state: active / ending within N days / ended within the last N days / any, plan, belt, age group, members for N+ months, no check-in for N+ days, at risk, birthday month; leads by status and source - only for a "convert leads" goal; or athletes chosen one by one), with a live count and "See who"; 3 Offer (choose or create one; campaign-only offers first); 4 Message (suggested wording, placeholders {OfferName} {OfferValue} {OfferEnds} {PromoLine}); 5 Review → saved as a draft. A rule-based group is found again when the campaign starts (people who no longer match are taken out, new ones added; the start says so). Emails are drafts for review, never sent automatically.

**6. Findings from the report** (`ReportService.Findings.cs`): eight written-down rules on the report's own figures, with minimum sample sizes: renewal rate, members who left, lead conversion, trial show rate, training drop, at-risk recovery, overdue payments, money collected. Each finding shows the level (Needs attention / Worth watching, as text), the numbers with the period before, "Why flagged" (the rule), a suggestion, how many the suggested group reaches today, and one action: **Plan campaign** (the planner opens with the goal, group and evidence filled in; saved as a draft with the finding's code, so the report then says "Already planned") or **Set up / Adjust the email** (automatic emails, Admin at Main). Actions only on a branch's own report. Printed in the PDF too.

**Tests:** Lab 2 415/415 (new section 32: input rules, service refusals, PDF photo refused, findings, planner counts, offers, campaign-only use, re-found group at start, drafts with the offer; section 16: locked PDF, reference, audit entry, no Excel). End-to-end 285/285, Lab 3 154/154, photo-qr-check 19/19 (PDF and renamed PDF refused). Test data updated for the new rules (contact numbers with 7+ digits, names without digits, real reasons, the provider test password no longer contains the email name). UI probe: new pictures dlg-offer, dlg-campaign-1..5, dlg-people-choose, reports-findings; every paged list checked for ten rows and its strip.

---

## Part 10. Lab 3 outlook (Premium, Tenant C)

> **Superseded on 2026-12-03 by `docs/ROADMAP.md`.** Lab 2 was presented on 2026-12-03 and got a perfect rating; ROADMAP.md holds the agreed plan: the Lab 2 revision (retention based on evidence), Lab 3 and later ideas. One earlier decision changed: **only the Provider Console creates branches; the club requests them from the app** (ROADMAP D3). The notes below are kept as background.

Needs plumbing before screens:
1. **Download:** a new API route giving a branch Main's club-wide rows (users, catalogs, configuration, branch list) changed since a token; the client applies them with `CrmsDatabases.BranchForSync()` (no interceptor).
2. **Non-Main activation:** remove the guard in `LicenceService` once download exists.
3. **Consolidation:** Main's local DB has only its own rows; other branches' rows are only in the club's cloud DB. Needs an API read route (aggregates), or read-only copies. Decide with Angga.

Then: Branch Management (BIZ.Branches), a branch filter on Reports and Revenue, `Workstations:3` "Tenant C - Branch 2" (second DB on `.\NTA_TENANTC`). The Provider's Add branch and Issue key already exist. Agreed: creating a branch live is **not** demoed; Branch 2 is prepared beforehand. Build Lab 2 services so that a branch filter can be added later (don't assume one BranchId in queries on the cloud side).

---

## Part 11. Running and testing

- `run-nta.cmd`: Release build, API on :5088, app. `run-provider.cmd`: Provider Console. Windows locks a running program's files, so a rebuild cannot replace them. Since 2026-11-30 `run-nta.cmd` stops the API it started last time by itself (the `dotnet` process running `NTA.API\bin\Release\...`, in the minimized "NTA API (leave open)" window). If the club app is still open, it asks you to close it and waits, so nothing being typed is lost. Before that, an API window left open failed the build with MSB3027 "file is locked by .NET Host". It also closes leftover build servers and builds with `--disable-build-servers`, so no build process stays in memory next to SQL Server (9.24). The file is saved with Windows (CRLF) line endings, which `goto` needs. Secrets: `%APPDATA%\Microsoft\UserSecrets\nta-crms-dev\secrets.json`; keys `ConnectionStrings:MasterLocal|MasterCloud|CloudTenantA|B|C`, `Workstations:N:*`, `Seed:*`, `Sync:ApiBaseUrl`.
- **End-to-end harness** `tools/dev/e2e-harness` (281 checks, passing again on 2026-11-30 after the UI overhaul's rounds 2–6; first passed on 2026-11-24 after Lab 2, on LocalDB and on `.\NTA_MASTER`). Needs the API built in **Debug**, and `.\NTA_MASTER` running or the environment variable `NTA_TEST_SERVER=(localdb)\MSSQLLocalDB` (no admin rights needed; the UI probe accepts it too). The old 266-check version failed on 2026-11-24 with unchanged app code: it counted on at least 5 lapsed memberships in the date-dependent demo data. It now lapses as many as it needs. Uses throwaway `NTA_T_*` databases and port 5099. `dotnet build-server shutdown`, then `dotnet run`. 5–10 minutes. Go through services in tests; direct inserts bypass the rules.
- **Lab 2 tests** `tools/dev/lab2-tests` (307 checks after the UI overhaul's rounds 2–6 on 2026-11-30, incl. a fake mail server for failure paths; LocalDB by default; API in File mode on port 5098; exports opened and checked). Build the API in Debug first.
- **Demo reset** `reset-demo-data.cmd` → `tools/reset-demo-data.ps1` (dry run without `-Apply`; `-Only B`; backups in `tools/backups`). **Mail settings** `set-email-secrets.cmd`.
- **Lab 1 source** before Lab 2: `tools/backups/20261124-lab1-source.zip`.
- **UI probe** `tools/dev/ui-probe` (28 checks after rounds 2–6 on 2026-11-30: every screen and dialog with demo data, the sign-in window with two workstations, the Basic Admin and Standard Desk Staff dashboards, the pill switchers, the enrollment wizard, the payment counter, the More menus; it fails on any control cut off in a Lab 2 tab, and on any right-anchored control that doesn't follow a wider window; set `NTA_UI_SHOTS` to a folder for pictures; `NTA_UI_ONLY=lab2` for a quicker run while working on screens). It turns on visual styles like the app, so its pictures match what staff see. First build the app to `out/desk` and the Provider to `out/provider` (commands are in its `Program.cs`). About 7 minutes. Any off-screen UI test must run on an STA thread with `Application.Run`; otherwise async loads resume on the wrong thread and give false failures.
- **Photo and QR check** `tools/dev/photo-qr-check` (16 checks, 2026-12-07; `dotnet run` in its folder, no database, no camera): codes are unique and read back; the app's QR picture is read by the app's own reader from 135 camera-like pictures (small, tilted, blurred, JPEG, dim, a phone in dark mode); the photo crop, size and EXIF orientation; the portrait and camera controls draw with the camera switched off. Lab 2 tests section 30 covers the services and the API route (375 checks in all on 2026-12-07).
- **UI probe, 2026-12-07**: the fit check prints `(fit)` lines for anything cut off, overlapping or too big for a 1366 x 768 screen (`NTA_UI_FIT=0` off, `NTA_UI_FITDEBUG=1` table column details); it also opens the Lab 1 dialogs with the skin on; `NTA_UI_KEEPDB=1` keeps its Lab 2 database between runs; `NTA_UI_BENCH=warm` benchmarks after the sign-in warm-up; time limit 20 minutes (9.32).
- **Perf check** `tools/dev/perf-check` (2026-12-07, 9.33): times the services of every screen on LocalDB with each query's SQL time; `--scale=4` turns the demo year into a five-year club; `--grants` lists how much working memory each query asks SQL Server for (Query Store); `--dump` / `--dump2` write the outputs a change touches, to compare before and after; `--two-desks` does the same payment, check-in, renewal and lead conversion from two sessions at once and checks the database (9.34; it writes, so use a throwaway database). Options are listed at the top of its `Program.cs`. `dotnet run -c Release -- --db=NTA_T_Perf`.
- **Defect reproductions** `tools/dev/defect-repro`: see Part 8.
- **Designer generators** `tools/dev/designer-generators`: for new screens only. Never regenerate a file edited in Visual Studio.
- Target: 0 warnings, 0 errors.

**Libraries tested on net10.0-windows on 2026-11-24 (0 warnings, actually run; licences read from the packages):**

| Need | Package | Licence | Notes |
|---|---|---|---|
| Charts | **ScottPlot 5.1.59** (core) | MIT | Renders PNG bytes; show in a PictureBox, embed in the PDF. **Do not use ScottPlot.WinForms**: 6 build warnings (old .NET Framework packages). |
| Excel | **ClosedXML 0.105.1** | MIT | Write and read back verified |
| PDF | **PDFsharp-MigraDoc 6.2.4, pinned** | MIT | **6.5.0 is AGPL and throws "license is not valid".** Set `GlobalFontSettings.UseWindowsFontsUnderWindows = true`. Use Arial (it has the ₱ sign); "Segoe UI" is not found. |
| Email | **MailKit 5.0.0** (API only) | MIT | Message building verified; sending not tested |

QuestPDF was not chosen: its Community License changed to version 3.0 on 6 July 2026. Read the current terms before considering it.

---

**Rehearsing "add a branch" (9.37):** `remove-demo-branch.cmd <name>` removes a branch made in a rehearsal (apps closed; shows the plan, asks for the name again); with no argument it lists the branch workstations added on this PC. The list itself is `%LOCALAPPDATA%\NTA_CRMS\branch-workstations.json` (no connection strings).

## Part 12. Gotchas

- **Dialogs (2026-12-11, 9.36).** Read a new dialog's data with `Opening.Load` in its static Open (reads only, no controls), then build the form with the data; call `UnsavedChanges.Guard(this)` after `Skin.Attach` in an edit dialog, and make every save set `DialogResult = DialogResult.OK` before closing (that is how the guard knows nothing will be lost). The UI probe sets `UnsavedChanges.Disabled` (its message-box watcher answers No) and skips forms named `OpeningForm` when it looks for a dialog. Only `SC_CLOSE` (X, Alt+F4) and Log out ask about the backup; `Close()` from code never does.

- 8 GB RAM. Run `dotnet build-server shutdown` after builds. Under load, SQL commands time out; retry before suspecting code.
- EF retries are on: wrap your own transactions in `db.Database.CreateExecutionStrategy().Execute(...)`, and clear the change tracker at the start of the lambda.
- Guid keys exist right after `Add`, so audit rows can reference them before saving.
- Skin: never set a font on a form or user control at run time (AutoScaleMode.Font rescales the whole layout); the skin sets fonts on leaf controls only. A designer label's text can grow about 5% with the new fonts; the UI probe reports anything cut off. In the skin, a class named `Skin` lives in the namespace `NTA_CRMS.UI.Theme` (not `...Skin`) so `Skin.On` reads naturally everywhere.
- WinForms: after code sets `CurrentCell`, `SelectionChanged` shows the old row; use `CurrentCellChanged` and ids. `Control.Visible` is false before a form is shown. Set initial state before binding a preselected value. Read filter controls **before** `LoadAsync`.
- A right-anchored label in a narrow panel keeps the wrong width once that panel has been 0 wide (every tab is, before it is shown). Dock labels instead.
- Anchors take the panel's width at its first real layout: if a designer panel is wider than it will be at run time (1366 x 768: a full-width card is 1038 inside), a right-anchored button keeps that difference as an overhang at every size. Make designer widths match, or dock the button in a small holder panel (the "More" buttons do).
- A label or heading with `&` needs `&&` or `UseMnemonic = false`.
- `NumericUpDown.Text` is stale inside `ValueChanged`; use `Value` there.
- Anything that loads `NTA_CRMS.dll` by reflection must preload the win-x64 `libSkiaSharp.dll`; the real app finds it by itself.
- A membership is Expired **on** its expiry date. Local day = `AppClock.ToLocalDate(utc)`.
- Never identify an athlete by name: use ids. `AthleteOptions()` makes same-name labels unique.
- Bash heredocs fail on characters like ₱ or →. Write scripts with the Write tool. `sqlcmd -s` takes one character.
- The audit log's Details column is 1000 characters; truncate long name lists.
- EF Core 10.0.0: `ids.Contains(x.Key)` in a query sends one parameter per id and fails on 2,071 to 2,100 ids ("Attempted to divide by zero"). For a list built from data use `query.WhereIn(x => x.Key, ids)` (`QueryLists`, 9.33).
- "The wait operation timed out" on this PC is SQL Server waiting for working memory (RESOURCE_SEMAPHORE, 25 s per wait). Read `sys.dm_os_wait_stats` and `sys.dm_os_process_memory` before suspecting code, and don't trust timings taken during such waits.
- A save that reads a value and writes something worked out from it (an expiry, a status) must lock the row it reads first, inside `InTransaction` (`SELECT ... WITH (UPDLOCK, HOLDLOCK)`), or two desks at once both act on the old value (9.34: renewals, lead conversion; check-in locks the athlete's day).
- Text longer than its column stops a save with `FieldTooLongException` (the save interceptor), shown as a plain warning. A service that wants a field-specific message still checks the length itself first.

---

## Part 13. Decision log

| Date | Decision |
|---|---|
| 2026-11-17/18 | Master keeps "Company" naming; secrets only in User Secrets; forms → services → DbContexts; manual sync through the API; designer WinForms accepted by the professor |
| 2026-11-21 | Architecture v2: branch = one DB, one cloud DB per club, single writer, BranchId, workstation profiles, Provider Console, per-tab features, downgrade not shutdown, per-branch keys |
| 2026-11-22 | Lab 1 built and reviewed; override request and review; automatic emails; Revenue; once-a-day check-in; renewal on any plan; payment audit; demo data cleaned |
| 2026-11-23 | Leads tab always shows a newly added lead |
| 2026-11-24 | Lab 1 approved with perfect ratings. Eight Lab 2 decisions (Part 1). Libraries chosen by testing (Part 11) |
| 2026-11-24 | Answers to 9.14 (refunds and plan cancellations, loose fees removed, gender must match names, 200+ records in total, at-risk rules in the Catalog, Basic adds lead emails only). Lab 2 built |
| 2026-11-29 | Audit fixes and email reply-to approved; real Gmail sending tested. UI/UX overhaul: version 3 neumorphic look approved (Bricolage Grotesque + Atkinson Hyperlegible, original icons, ? for instructions, neutral chips); round 1 built (skin, sign-in, main window, Dashboard) |
| 2026-11-29/30 | Angga: Payments as the v3 counter, enrollment as a two-step wizard, the other rounds 1:1 with v3, nothing committed yet. Rounds 2–6 built (9.20) |
| 2026-11-30 | Angga: check everything, keep it fast and light, four iOS-like animations. Two fixes, the skin's painting made about twice as fast, motion added (9.21) |
| 2026-12-15 | Branch management completed (9.37): the sign-in list follows the club's branches ("Tenant C - Toril"), the key creates the database, a new branch is set up with its own Admin (the one exception to "only Main writes staff"; Main takes it in at its next Sync), new branches get no demo data, a rehearsal reset (remove-demo-branch.cmd) |

## Part 14. Glossary

Tenant or club: a customer. Branch: one location; the first is Main. Workstation: this PC's branch database. Licence: the cached answer from Master about plan and features. Branch key: secret used for activation, licence and sync. Feature code: one tab. Let in: Allowed, or approved override. Entry: a test participant or roster row. Episode: one continuous absence or lapse. Seeded: created by the demo seeder (CreatedAt ≤ ActivatedAt + 5 minutes).
