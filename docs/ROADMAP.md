# NTA Athlete CRMS: roadmap after Lab 2

**Agreed with Angga on 2026-12-03.** Everything marked *recommended* in that day's planning was accepted as the default; the alternatives were dropped.
**Read with:** `docs/HANDOVER.md` (how the system works today) and its Part 9.27 (the last changes before this plan).
**Status:** planning only. No code for anything in this file has been written yet.
**As a page:** https://claude.ai/artifact/GsvAiPmrWe7RaKipHLn4PH (private).

---

## 0. Where we are

- **Lab 1 (Basic, Tenant A):** presented and approved with a perfect rating.
- **Lab 2 (Standard, Tenant B):** presented on 2026-12-03 and approved with a perfect rating. The professors flagged one minor revision, which doesn't affect the grade (section 2).
- **UI/UX overhaul (version 3) and its follow-ups:** built (HANDOVER 9.19–9.27).
  - The current colour defaults are Angga's pick, option C: `Ui:Vivid 2.1`, `Ui:Contrast 1.4`.
- **Tests:**
  - lab2-tests: 315;
  - e2e-harness: 281;
  - UI probe: 29.
- **Nothing since the first commit (`59d0dff`) is committed.** That includes the whole UI overhaul. *Recommended:* a checkpoint commit of the Lab 2 final state before the revision starts, done only when Angga says so.

**Ground rules that stay in force:**
1. Commit or push only when Angga asks.
2. Designer files stay plain drag-and-drop WinForms; the look is applied at run time.
3. Lab 1 and Lab 2 behaviour must not break. All three test suites stay green after every change.
4. The Provider Console is not reskinned.
5. Never print secrets.
6. Emails are never sent automatically.
7. Ask before changing live tenant data.
8. Tests run on LocalDB (`NTA_TEST_SERVER=(localdb)\MSSQLLocalDB`), never on Angga's instances. Builds use `--disable-build-servers`, because the PC has 8 GB of RAM.

---

## 1. Priorities and decisions

### 1.1 Priorities

| Priority | Work | Why |
|---|---|---|
| **P1** | Lab 2 revision: retention based on evidence (section 2) | Course requirement |
| **P2** | Lab 3, Premium (section 3) | Course requirement |
| **P3** | Nice-to-haves: dark mode, athlete photo, QR check-in (section 4) | Only if time and weekly credits allow |
| **P4** | Personal projects: GitHub, ad, landing page, portfolio (section 5) | Personal, no deadline |

P1 comes before P2. P3 and P4 start only after P2 is finished, depending on the account's weekly credits.

### 1.2 Decisions taken on 2026-12-03

| # | Topic | Decision |
|---|---|---|
| D1 | Who counts as a **leaver** | An athlete whose paid membership period ended **without another period starting within 7 days**, looking back **12 months**. Same 7-day window Reports already uses for the renewal rate. |
| D2 | Retention depth | The **full version**: typed retention actions, **campaigns** with targets and measured results, opportunities found in the data. It must stay easy to explain and demonstrate (section 2.8). |
| D3 | Creating branches | **Only the Provider Console creates non-Main branches**, for Premium tenants within the plan's branch limit. **The club requests a branch from inside the app.** This replaces the 2026-11-21 idea of the club's Admin creating branches through the API. |
| D4 | Consolidation | **Main keeps a read-only copy of every branch's records**, refreshed when it syncs. Main's **Reports** (and **Revenue**, whose money must match Reports) get a branch filter: this branch / all branches / chosen branches. Data appears after each sync; no live view. |
| D5 | Provider Console control | The Library's checkboxes per plan and feature stay the **single source** of what each club can use, and must demonstrably work. Additions: a global **Released** switch per feature, **per-tenant overrides**, core features locked on, a view of what a club can use, and a faster licence refresh (section 3.6). |
| D6 | Installer | **Velopack** (per-user install, no admin rights, auto-update). A **first-run setup** is in Lab 3 scope (section 3.7). |
| D7 | Order | Lab 2 revision → Lab 3 → nice-to-haves → personal projects |
| D8 | How the branch download works | ~~A SQL Server rowversion column on every synced table.~~ **As built (2026-12-03):** the token is the cloud's own arrival time of each row (`SyncedAt`, stamped by the API's single clock), kept 2 minutes behind the API's clock and paged with a skip count. Each branch downloads what arrived since its last token, so nothing depends on PC clocks, and no column had to be added to every table. |
| D9 | Main's own screens once copies arrive | A database-level **branch filter** on every branch-owned table. Main's day-to-day screens show only Main's records; only consolidated reports see other branches. |
| D10 | Campaign measurement | Always compared with the target group's **own earlier rate** (baseline). An optional **comparison group** (20% held back at random) is offered for targets of 20 or more; off by default. |
| D11 | Camera library | **OpenCvSharp4** for webcam capture, **QRCoder** to make QR codes, **ZXing.Net** to read them (P3). |
| D12 | Personal projects | Ad in **Remotion**; landing page as a static site on **Vercel**; installer files on **GitHub Releases** (also Velopack's update source); portfolio on Vercel with an **original** space-opera look (no Lucasfilm trademarks); repo licence "all rights reserved" for now (P4). |

---

## 2. P1: Lab 2 revision, retention based on evidence ("the retention loop")

### 2.1 What the professors asked

Retention actions (at-risk flags, automatic email triggers, promos and discounts) must rest on real, observable data from the business-intelligence side. Every threshold ("flag after 7 days absent", "remind 3 days before expiry") and every promotion should have a visible basis the club owner can use to decide.

### 2.2 The idea in one sentence

**Measure → Decide → Act → Learn**:

- **Measure:** the app studies the club's own history;
- **Decide:** it shows the owner the evidence beside each rule and suggests a value;
- **Act:** staff respond (typed actions, campaigns);
- **Learn:** the app measures which responses kept athletes.

A person always decides. The app never changes a rule or sends anything by itself.

### 2.3 Measure: evidence for every trigger

From D1, every membership period that ended in the last 12 months is either **renewed** (another period started within 7 days) or **left**. For each signal, the app replays the history: had this threshold been in force, which leavers would it have flagged in time, and how many athletes who stayed would it have flagged by mistake?

| Signal (rule or email trigger) | Evidence shown | How the suggestion is chosen |
|---|---|---|
| **No attendance for N days** (at-risk rule, and the absence email) | For N = 5, 7, 10, 14, 21, 30: leavers caught, false alarms per month, and median days of warning before the period ended | The N that best separates leavers from stayers (most caught minus false alarms, smallest N on a tie) |
| **Membership expired N days ago, not renewed** | When late renewers actually came back (days after expiry) | The day by which most late renewers have already renewed |
| **Unpaid balance N days overdue** | Leavers versus stayers with an overdue charge, by days overdue | Same separation rule |
| **Stop flagging after N days** (default 90) | Recovery rate by how long the athlete had been away | The point where fewer than 5% still come back |
| **Membership expiring in N days** (reminder email) | When renewers paid, relative to expiry | A day count that lands before 80% of on-time renewals |
| **Attendance drop** (new rule, 2.4) | Same as no attendance | Same separation rule |

**Honesty rules:**
- Every number shows its sample size.
- With fewer than **15 leavers and 15 renewals** in the window, the screen says "not enough history yet" and keeps the defaults.
- The page says plainly that these are patterns in the club's data, not proof of cause.

### 2.4 Decide: rules with their evidence, and a personal-baseline rule

- **Catalog → At-risk rules** and **Configuration → automatic emails** show, beside each threshold, the evidence summary and the suggested value. An **Apply suggestion** button (Admin) changes it, and the change is audited with the evidence it rested on.
- **New rule type, "Attendance drop":** an athlete's usual rate is their average weekly visits over the 8 weeks before the last 14 days (needs at least 4 weeks of membership and a usual rate of at least 1 a week). They are flagged when the last 14 days fall below **50%** of that rate. The percentage is editable, with evidence. This fits both a 5-times-a-week teen and a once-a-week adult, which a flat "N days absent" can't.
- **Each flag records why it was opened**, for example "absent 12 days; usually 2.5 visits a week". The At-Risk screen shows it.

### 2.5 Act: typed actions and campaigns

- **Retention actions:** Log action gets a **type**: call, text or chat, email, promo offer, schedule change, in-person talk, other. Notes stay required. A flag can have several actions (a history). Lab 2's existing action notes become one action of type "Other", so nothing is lost.
- **Campaigns:** a planned response to a group.

| Part | Content |
|---|---|
| What and why | Name; goal (renewal, reactivation, conversion, seasonal, at-risk); **basis**, a frozen copy of the evidence it was created from |
| Who | Its targets (athletes, or leads for conversion campaigns), chosen by a segment rule or by hand |
| How | An optional promo from the club catalog (Main creates promos); an email template. Drafts go to the usual **Emails** queue for review: never sent automatically, one draft per target through the `SourceKey` mechanism |
| When | Start and end dates; a measurement window (default 30 days after the start) |
| Status | Draft → Active → Ended (automatically after the window) / Cancelled |

- **Opportunities:** worked out live from the data, never stored. Each one has its evidence, its sample size, and a **Create campaign** button that pre-fills a campaign:

| Opportunity | Found when |
|---|---|
| Renewal risk | Members expiring in the next 14 days whose attendance has dropped |
| Plan slipping | A plan's renewal rate over the last 3 months is 10 or more points below its 12-month rate |
| Weak lead source | A source with 10 or more leads in 90 days converting below the club's average |
| Win-back | Members who lapsed in the last 60 days and haven't renewed |
| Seasonal dip | A month that was slower in past years for attendance or revenue (needs 12 or more months of history) |
| At-risk cluster | Many open flags with the same reason |

### 2.6 Learn: outcomes

- **Per target,** within the window: **renewed** (paid a membership charge), **returned** (let in), **converted** (lead became an athlete), **used the promo** (a charge with the campaign's promo, using the existing `Charge.PromoId`). Worked out from the records, and saved when the campaign ends so the history stays.
- **Per campaign:** response rate against the baseline (D10), and against the comparison group when one was held back.
- **Per action type:** recovery rate and time to recovery. These also appear in the Reports breakdown of the "Recovered" figure.

### 2.7 Where it lives

| Place | What changes |
|---|---|
| **New tab: Development & Retention → Retention Insights** (new feature `DEV.RetentionInsights`, Standard, Manager or higher; applying rule suggestions is Admin-only) | Three sections: **Evidence** (rules and triggers, current against suggested), **Opportunities**, **Campaigns** (list, detail, targets, results) |
| At-Risk & Retention | "Why flagged" on each flag; typed actions; action history |
| Catalog → At-risk rules, Configuration → automatic emails | Evidence and Apply suggestion beside each threshold |
| Reports | Breakdowns: "Recovered" by action type; a campaign response figure in the Retention strip |
| Emails | Campaign drafts appear with the others (same review and send) |

### 2.8 Keeping it explainable and demonstrable

- One picture on the new tab: the loop, **Measure → Decide → Act → Learn**, with each section under its step.
- Every number has its count and one plain sentence ("8 of 11 leavers had been away 10 days or more").
- **Demo script (about 5 minutes):**
  1. Evidence: "We use 7 days; the data suggests 10." Apply it.
  2. At-Risk: the flags update, each with its reason.
  3. Opportunities: Renewal risk → Create campaign (basis, targets, promo, email).
  4. Emails: the drafts are waiting for review.
  5. A finished demo campaign: results against the baseline.
  6. Reports: recovery by action type.

### 2.9 Schema (one branch migration, `RetentionIntelligence`)

| Change | Kind |
|---|---|
| `RetentionAction` (ActionId, FlagId, AthleteId, ActionType, Notes, ActionAt, ActionBy, CampaignId?) | New, day-to-day (branch-owned); backfilled from `RetentionFlag.ActionNotes` |
| `Campaign` (CampaignId, Name, Goal, Basis, SegmentRule, PromoId?, TemplateType or Subject/Body, StartDate, EndDate, MeasureDays, HoldOut, Status, CreatedBy) | New, day-to-day |
| `CampaignTarget` (TargetId, CampaignId, RecipientType, RecipientId, InHoldOut, AddedAt, Outcome, OutcomeAt) | New, day-to-day |
| `RetentionFlag.Evidence` nvarchar(300) | New column |
| `RiskRuleTypes.AttendanceDrop` | New constant (no schema change) |
| Feature `DEV.RetentionInsights` | `Features.cs`, Master Library seeding, enabled for Standard and Premium |

After it: each workstation opens once (local migration) → Provider → Apply cloud schema for A, B and C → Sync Master to cloud. New tables sync with no extra code.

### 2.10 Demo data and tests

- **Demo data:** the seeder gets 12 or more months of history for Tenant B with realistic patterns: leavers who drifted away first, renewers, typed actions, and one finished and one running campaign with outcomes. It still runs through the services.
- **Tests (lab2-tests, new sections):**
  - the evidence calculations on a hand-built history with known answers;
  - the minimum-sample fallback;
  - Attendance drop;
  - the action backfill;
  - campaigns: targets, one draft per target, outcomes, baseline, hold-out;
  - opportunity detection;
  - the plan and role locks (Basic can't open any of it).
- **UI probe:** the new tab, plus the "why flagged" and typed-action dialogs.

---

## 3. P2: Lab 3, Premium (Tenant C)

### 3.1 What the schema already supports (checked 2026-12-03)

| Need | Exists | To add |
|---|---|---|
| Branches | `Branch` (in every club database), `BranchDirectory` (Master); the Provider can add and deactivate branches | The club's branch list filled from Master (3.3) |
| Records owned by a branch | `BranchId` on every day-to-day row, set automatically; `User.BranchId` (home branch) | The database-level branch filter (D9) |
| Keys per branch | `CompanySyncCredential`; issue and revoke | — |
| Branch limit | `TierDefinition.MaxBranches` (checked by `AddBranch`) | Pending requests count toward it |
| Feature codes | `BIZ.Branches`, `RPT.Consolidation` (Premium, Main-only) | Screens |
| Downloading to a branch | — | `GET api/sync/pull` + rowversion (D8) |
| Non-Main activation | — | Remove the guard at `LicenceService.cs:86` |
| Branch requests | — | Master table `BranchRequest` (cloud-only, 3.4) |
| Module release control | Tier × feature switches (`TierFeature`) | `Feature.IsReleased`, `Feature.IsCore`, `TenantFeatureOverride` (3.6) |

**No new day-to-day tables are needed for branches or consolidation.** Migrations:
- **branch database:** a `RowVersion` column on synced tables, plus a local-only `SyncState` table for the download tokens;
- **Master:** `IsReleased` and `IsCore` on `Feature`, plus the new `TenantFeatureOverride` and `BranchRequest` tables.

### 3.2 Phase 1: branch data flow (everything else depends on it)

1. **Download route `GET api/sync/pull`** (branch key):
   - **Every branch** receives the club-wide rows (users, branches, catalogs, configuration, club audit) changed since its token.
   - **Main** (Premium, `RPT.Consolidation`) also receives the **other branches' day-to-day rows**, as read-only copies.
   - **A non-Main branch never** receives other branches' day-to-day rows.
   - Tokens are **rowversion** values (D8), kept per table in a local-only `SyncState` table.
2. **Applying downloaded rows:** saved without the normal save rules (`BranchForSync`), exactly as the cloud holds them, then marked synced so they're never pushed back. A branch never overwrites rows it owns itself.
3. **The Sync button:** push this branch's changes → download → refresh the licence (3.6).
4. **Branch filter (D9):** an EF Core global query filter on every branch-owned table: `BranchId == this branch`. Consolidated reports ask explicitly for the branches they need. Existing Lab 1/2 queries keep working unchanged, because today every row is the branch's own. The save rules already refuse writes to another branch's rows.
5. **Non-Main activation:** remove the guard. The first activation downloads the club-wide rows (users above all) before anyone can sign in.
6. **Demo:** workstation `Workstations:3`, "Tenant C - Branch 2", as a second database on `.\NTA_TENANTC`, prepared beforehand. As agreed earlier, the branch is not created live during the presentation.

### 3.3 Phase 2: Branch Management tab (`BIZ.Branches`, Premium, Main branch, Admin)

- **The club's branch list comes from Master:** the licence answer to Main carries the club's branches. Main writes them into its `Branch` table, staying the single writer for club-wide rows, and other branches download them.
- **The tab shows:**
  - each branch: name, address, Main or not, active or not, **last data received**;
  - **Request a branch** (form: name, address, contact, reason);
  - the requests with their status (pending / approved / declined + reason);
  - a link to People for assigning staff to branches.
- The club cannot create or deactivate a branch itself (D3).

### 3.4 Branch requests (D3)

1. **The club (Main's Admin)** sends `POST api/branches/requests`. Allowed only if the plan grants `BIZ.Branches` and active branches plus pending requests are below `MaxBranches`.
2. **The API** writes a `BranchRequest` into the **cloud** Master: Pending, who, when, details. This table is **cloud-only**: left out of the Provider Console's local-to-cloud push, so nothing overwrites it.
3. **Provider Console → Tenants → Branch requests:** read directly from the cloud Master, which the Console can already reach. Two outcomes:
   - **Approve:** runs the existing `AddBranch` and `IssueKey` (the key is shown once and handed to the club), marks the request approved with the new branch, then Sync Master to cloud.
   - **Decline:** with a reason.
4. **The club sees the outcome** in Branch Management (`GET api/branches`, which also gives each branch's last sync time).

### 3.5 Phase 3: consolidated reports (D4)

- **Main's Reports** (Premium + `RPT.Consolidation`) gets a **branch selector**: *This branch* / *All branches* / *choose branches*. It applies to the key figures, graphs, figure breakdowns, aging table and PDF/Excel exports.
  - With more than one branch chosen, each breakdown gets a **By branch** section, and the page states each branch's data "as of its last sync".
- **Main's Revenue tab** gets the same selector, so the money figures still equal Reports.
- **Non-Main branches** see only their own data and no selector.
- **Services:** `ReportService` and `RevenueService` take the list of branches, using an explicit filter instead of the database-level one.

### 3.6 Phase 4: Provider Console (D5)

**How the control works today** (built in Lab 1):

| Step | What happens |
|---|---|
| 1 | Library checkbox |
| 2 | `TierFeature` row in the local Master |
| 3 | **Sync Master to cloud** |
| 4 | `LicenceController` reads the cloud Master |
| 5 | The licence answer lists the granted features |
| 6 | The app stores them in `BranchLicense` |
| 7 | `Entitlements.Access` decides each menu tab **and** every service call (Full / ReadOnly / None) |

**What Lab 3 adds so it fully works and can be demonstrated:**
1. **Released switch** (`Feature.IsReleased`): an unreleased feature is off for every club whatever the plan. Used to release new modules, for example Retention Insights.
2. **Core features locked on** (`Feature.IsCore`): Dashboard, Registration, Attendance, Payments, Catalog, People, Configuration and Audit Logs. The app can't run without them, so their checkboxes can't be cleared.
3. **Per-tenant overrides** (`TenantFeatureOverride`: tenant, feature, Grant or Revoke, reason, optional end date), on the tenant's page. Example: early access for one club.
4. **What this club can use:** a view on the tenant page combining plan + released + overrides + branch type.
5. **Faster effect:** the club refreshes its licence at sign-in (already) **and at every Sync to cloud**. The Console shows "changes not yet synced to cloud" until the provider syncs.
6. **Branch requests inbox** (3.4) and a **small dashboard**: clubs per plan, monthly revenue, branches, last sync per branch, pending requests.
7. **Licensing and keys:** these exist (plans, subscriptions, suspend, issue and revoke keys) and stay as they are.
8. **Test:** an e2e case switches a feature in the Library and checks the tab and the service follow after sync and sign-in, and that a Revoke override wins over the plan.

### 3.7 Phase 5: first-run setup (D6, clarified)

The **catalogs, email templates and other lookups are already created automatically** the first time a Main branch starts (`ClubCatalogSeeder`), and Admins edit them in Business Management. The first-run setup is about **the PC**. Today the app finds its database and the cloud address in **developer User Secrets**, which exist only on Angga's PC. An installed copy on any other PC needs:

1. **A device setup wizard** (required), shown when no workstation is configured:
   - **Database:** find SQL Server on the PC (Express or LocalDB), or type a server name; test the connection. The app then creates and migrates its own database, as it already does.
   - **Cloud address:** pre-filled.
   - **Branch key:** activation, which already exists. A non-Main branch also downloads the club's data.
   - **Where settings are saved:** `%LOCALAPPDATA%\NTA_CRMS\settings.json`, outside the app folder, so updates keep them.
   - **SQL Server Express is a prerequisite.** Installing it needs admin rights, so the wizard explains and links to it.
2. **A club onboarding checklist** (*recommended*, small): for Main's Admin after the first activation. It lists the things the app never assumes: plan prices (empty until set), fees, the club's contact email (set by the provider), and a review of automatic emails and at-risk rules. It shows on the Dashboard until everything is ticked.

### 3.8 Phase 6: desktop release (D6)

- **Packaging:** Velopack, a self-contained `win-x64` build with ReadyToRun. Building only for Windows drops about 150 MB of other platforms' files. Installs per user to `%LOCALAPPDATA%` (no admin), with a Start Menu shortcut and automatic updates from GitHub Releases.
- **Icon:** a custom `.ico` (the belt mark) for the exe, the windows, the installer and shortcuts.
- **What's not in the club installer:**
  - the Provider Console, which is only for the provider;
  - the API, which stays on the provider's side. For the presentation it still runs locally through `run-nta.cmd`; hosting it online is out of Lab 3 scope.

### 3.9 Lab 3 tests and demo

- **e2e:**
  - two branches on LocalDB: download, non-Main activation, filtered screens at Main, consolidated figures equal the sum of the branches;
  - a branch request from request to approval;
  - feature release and overrides.
- **UI probe:** Branch Management, the Reports branch selector, the setup wizard.
- **Demo:**
  1. Tenant C Main.
  2. Branch 2 (prepared) syncs.
  3. Main's Reports: All branches / Branch 2.
  4. Request a branch → the Provider approves → the key.
  5. The Provider releases or revokes a feature → the club's tab follows after sync.
  6. Install from the Velopack installer on a clean Windows account → setup wizard.

---

## 4. P3: nice-to-haves (only if time and credits allow)

| Feature | Plan |
|---|---|
| **Dark mode** (BUILT 2026-12-06, HANDOVER 9.30) | A dark palette in `Look` with its own shadow colours (neumorphism in the dark is not an inverted light look); switched from the settings gear (the placeholder already exists), saved per PC. |
| **Shared camera support** (BUILT 2026-12-07) | OpenCvSharp4: live preview in the form, capture a frame (D11). |
| **Athlete photo** (BUILT 2026-12-07, HANDOVER 9.31) | `Athlete.PhotoUrl`, `PhotoPublicId`, `PhotoConsent` (most athletes are minors). Upload through a new API route to Cloudinary; the secret stays in the API's settings like the mail password. Taken with the camera or picked from a file, at registration (optional step) or later from the profile. Offline: the upload waits and is retried. |
| **QR code check-in** (BUILT 2026-12-07, HANDOVER 9.31) | `Athlete.QrToken`: random and unique, never the database id; reissued if lost, which invalidates the old one. QRCoder draws it. The welcome email carries it as an image (the API's email route gains attachments). The Check-in window gets **Scan**: ZXing.Net reads the webcam, then the **existing** check-in rules and override requests apply unchanged. The athlete profile switches between photo and QR code. |

---

## 5. P4: personal projects (no deadline, not graded)

| Idea | How |
|---|---|
| **GitHub, full publish** | The repo `carl793/Taekwondo_CRMS` is **already public**. Before the official publish: a secrets and personal-data check of the files and the git history, a README with screenshots and the architecture, and a licence ("all rights reserved" for now, D12). |
| **1-minute animated ad** | Remotion (videos written as React code), using real app screenshots, rendered on the PC at 1080p. Claude writes the scenes. |
| **Landing page + Windows installer** | A static site on Vercel; the installer on GitHub Releases (also Velopack's update source). Without a paid code-signing certificate, Windows SmartScreen warns on first install. That's normal for small projects. |
| **Portfolio (space-opera themed)** | Vercel, an original look "in the spirit of" the theme: an opening-crawl homage is fine; no Lucasfilm logos, fonts, music or characters. NTA CRMS as the first project. |

---

## 6. Still to confirm with Angga

1. **Checkpoint commit:** may the Lab 2 final state be committed (and pushed) before the revision starts?
2. **Lab 3 presentation date:** needed to plan the phases.
