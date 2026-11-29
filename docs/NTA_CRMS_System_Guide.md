> **OUTDATED (v1 architecture with a Tenant-Shared database, replaced on 2026-11-21).** Use `docs/System_Guide_v2.html` (plain-language guide) and `docs/HANDOVER.md` (technical handover) instead. Kept only for history.

# NTA Athlete CRMS — System Guide & Presentation Cheat Sheet

A plain-language guide to how the system is built, how data moves, and where everything lives.
Folder paths are relative to `C:\Users\63960\source\repos\`.

---

## 1. The system in one minute

- **What it is:** a Windows desktop app that a taekwondo club uses at the front desk to record inquiries (leads), free trial classes, athlete registrations, attendance, payments, and feedback.
- **Offline-first:** every save goes to a database on the club's own computer, so the app works without internet.
- **Cloud backup:** when staff click **Sync to cloud**, new and changed records are copied up to a cloud copy (MonsterASP) through a small web service (the API).
- **Multi-club ready:** a central **Master** database (owned by you, the platform owner) keeps the list of client clubs, their cloud databases, and their sync keys.
- **Layered:** screens never talk to the database directly. Screens → **models + services** (business logic) → database.

---

## 2. The big picture: three kinds of databases

| Database | Owned by | How many | What it holds | Where it lives |
|---|---|---|---|---|
| **Master** | You (platform owner) | One for the whole platform | The list of client clubs ("companies"), their cloud databases, their branches, sync keys, subscriptions | Cloud only (MonsterASP `db80652`) |
| **Tenant-Shared** | Each club | One per club | Things every branch of that club must agree on: staff logins, belt ranks, age & weight categories, membership plans & prices, fees, promos, inquiry reasons, rules | Club's own server (main copy) **+** cloud copy (MonsterASP `db80651`) |
| **Branch** | Each branch | One per branch | Day-to-day records: leads, trial bookings, athletes, attendance, charges, payments, feedback, email drafts, audit log | Branch's own PC/server (main copy) **+** cloud copy (MonsterASP `db80650`) |

> "Tenant" = one client club. "Branch" = one physical location of that club.

### Why split it this way?
- **Tenant-Shared** exists so all branches of a club use the *same* catalogs. If the Admin changes a weight category or a price, every branch sees the same value.
- **Branch** databases keep each location's daily work separate and fast, and let each location work offline.
- **Master** must never sit on a club's PC — it contains data about *all* your clients.

### Today's setup (development)

```
 YOUR PLATFORM (cloud: MonsterASP)              CLUB "NTA Taekwondo" (your PC for now)
 ┌──────────────────────────────┐               ┌──────────────────────────────────────┐
 │ db80652  Master              │◄──┐           │ SQL Server Express (.\SQLEXPRESS)     │
 │ db80651  Tenant-Shared copy  │◄──┤           │   NTA_Dev_TenantShared  (main copy)   │
 │ db80650  Main Branch copy    │◄──┤           │   NTA_Dev_Branch_Main   (main copy)   │
 └──────────────────────────────┘   │           │                                      │
                                    │  HTTPS    │ NTA_CRMS.exe  (the desktop app)      │
                         NTA.API ◄──┴───────────┤ "Sync to cloud" button                │
                    (runs on your PC for now)   └──────────────────────────────────────┘
```

- The three MonsterASP databases show as three "servers" in SSMS only because the free hosting plan gives each database its own address and login. They are on the same physical machine.
- `NTA_MasterCRM` on your local SQL Server is an old unused leftover — safe to delete.

---

## 3. Folder map — where everything is

The solution file is `backend\backend.slnx`. It contains five projects:

```
repos\
├── NTA.DOMAIN\            1. WHAT the business is: tables and rules (no database code)
├── NTA.INFRASTRUCTURE\    2. HOW data is stored: database setup, migrations, sync engine
├── NTA.APPLICATION\       3. WHAT the app can do: models + services (the middle layer)
├── backend\               4. The desktop app (WinForms screens)  →  NTA_CRMS.exe
├── NTA.API\               5. The cloud sync web service           →  NTA.API.dll
├── docs\                  This guide
└── run-nta.cmd            One-click launcher (Release build, no Visual Studio needed)
```

| You want to find… | Look in |
|---|---|
| Table definitions (Athlete, Lead, Payment, …) | `NTA.DOMAIN\Entities\` — `branch\`, `tenant\`, `master\` |
| Fixed values (statuses, roles, sources, charge types) | `NTA.DOMAIN\Entities\common\DomainConstants.cs` |
| Business rules (age, guardian rule, check-in, pricing, membership) | `NTA.DOMAIN\Services\AthleteRules.cs`, `OperationalRules.cs` |
| Database setup (keys, limits, check rules) | `NTA.INFRASTRUCTURE\data\BranchDbContext.cs`, `TenantSharedDbContext.cs`, `MasterCrmDbContext.cs` |
| Database change history | `NTA.INFRASTRUCTURE\Migrations\` (Branch, TenantShared, MasterCrmDb) |
| Automatic timestamps & soft delete | `NTA.INFRASTRUCTURE\data\AuditSaveChangesInterceptor.cs` |
| Cloud sync engine (shared by app and API) | `NTA.INFRASTRUCTURE\sync\SyncEngine.cs`, `SyncContracts.cs` |
| Screen models (form fields, list rows, filters) | `NTA.APPLICATION\Models\` |
| Services (save, validate, permission checks) | `NTA.APPLICATION\Services\` |
| Dropdown sources (catalogs) | `NTA.APPLICATION\Lookups\TenantLookups.cs` |
| Seed data (belts, categories, plans, prices, promos, demo logins) | `NTA.APPLICATION\Seeding\TenantSharedSeeder.cs` |
| Password hashing | `NTA.APPLICATION\Security\PasswordHasher.cs` |
| Sync client (the "Sync to cloud" logic) | `NTA.APPLICATION\Sync\CloudSyncService.cs` |
| App start-up, login loop | `backend\Program.cs`, `backend\LoginForm.cs` |
| Main window, sidebar, sync button | `backend\MainForm.cs` |
| List screens (tabs) | `backend\Views\Leads\`, `Views\Athletes\`, `Views\Payments\` |
| Pop-up forms (Add Lead, Register, Check-in, Record Payment, …) | `backend\Dialogs\` |
| Shared look & helpers (colours, grids, dropdowns) | `backend\UI\UiKit.cs` |
| Settings / connection strings loader | `backend\Infrastructure\AppConfig.cs` |
| Sync web service (endpoints) | `NTA.API\Controllers\SyncController.cs` |
| Register a club + issue a sync key | `NTA.API\Provisioning.cs` |

> Every screen has two files: `Something.cs` (the logic you write) and `Something.Designer.cs` (the layout the drag-and-drop designer reads and writes).

---

## 4. The layers — "is the UI bound directly to the database?" **No.**

The requirement was: *the UI and database must have a model in the middle, not bound directly.* This is followed everywhere.

```
  SCREEN (backend\Views, backend\Dialogs)
     │   reads/writes only MODELS, calls SERVICES
     ▼
  MODELS + SERVICES (NTA.APPLICATION)
     │   validate, apply business rules, check permissions, map model ⇄ table
     ▼
  RULES (NTA.DOMAIN\Services)          ← pure logic: age, prices, check-in decision…
     ▼
  DATABASE ACCESS (NTA.INFRASTRUCTURE)  ← EF Core contexts, migrations
     ▼
  SQL SERVER
```

- **Screens** only know about models such as `LeadFormModel` (the form's fields) and `LeadListItem` (one table row). They never create a database connection.
  - Verified: the only desktop files that touch the database layer are `Program.cs` (start-up) and `UI\AppServices.cs` (which hands database access to the services).
- **Services** (e.g. `LeadService`) receive a model, validate it, copy it onto a database record, and save. They return either "OK" or a list of readable error messages, which the screen shows.
- **Rules** live in one place, so the same rule is used when the form previews a value and when it is saved (e.g. the age category you see while typing is computed by the same code that stores it).

### Example: what happens when staff click **Save** on "Add Lead"

1. `backend\Dialogs\LeadEditForm.cs` copies the text boxes into a `LeadFormModel`.
2. It calls `LeadService.Save(model)` (`NTA.APPLICATION\Services\LeadService.cs`).
3. The service checks the rules (`LeadRules.Validate` in `NTA.DOMAIN\Services\OperationalRules.cs`): names required, at least a phone or an email, notes required when the reason is "Other", "Converted" can't be chosen by hand.
4. If the "Schedule a free trial" box was ticked, the service adds a trial booking in the **same save**.
5. `SaveChanges()` writes everything to the local Branch database in one transaction. Timestamps are filled in automatically.
6. The service returns OK (or the list of problems), and the form closes or shows the problems.

---

## 5. Logging in — and how a user ends up in the right branch

1. On start-up, the app reads its **settings** (connection strings) from User Secrets / config: one **Tenant-Shared** database and one **Branch** database.
2. The login form checks the email + password against the **Users** table in **Tenant-Shared** (`AuthService.cs`). Passwords are stored only as a strong one-way hash (PBKDF2).
3. If correct, a **session** is created with the user's name, role, and branch name (`NTA.APPLICATION\Common\UserSession.cs`).
4. From then on, everything that user saves goes into **the Branch database this installation is configured for**.

**In simple words:** *which branch you work in is decided by the computer (its settings), not by the login.* Logins are shared across the club (they live in Tenant-Shared), so any staff member can log in at any branch's computer. Each user also has a "home branch" (`User.BranchId`) — today it is only displayed in the top bar.

> Restricting staff to only their own branch is **not** enforced yet; the field to support it already exists.

---

## 6. Saving locally (offline-first)

- **Every save goes to the local SQL Server first.** No internet is needed to use the app.
- **One save = one transaction.** Example: registering an athlete creates the athlete, the membership charge and the payment together. If any part fails, nothing is saved (and a converted lead is not marked "Converted").
- **Automatic timestamps** (`AuditSaveChangesInterceptor.cs`): every record gets `CreatedAt` and `UpdatedAt` without anyone typing them.
- **Soft delete:** branch records are never physically removed; they get `IsDeleted = true`, so the deletion can still be synced and audited.
- **Audit log:** sensitive actions (overrides, voids, suspensions, resolutions, conversions) also write a row to `AuditLogs` with who did it and why.
- **Times:** stored in UTC (universal time) and shown in local time on screen.

---

## 7. Cloud sync — how "Sync to cloud" works

**One-way push:** the club's local databases are the source of truth; the cloud is a backup copy. Sync runs **only when the button is clicked** (no timers — removed for performance).

```
 [Sync to cloud] (MainForm)
      │
      ▼
 CloudSyncService (NTA.APPLICATION\Sync)
   1. For each table, find rows where  SyncedAt is empty  OR  UpdatedAt is newer than SyncedAt
   2. Send them in batches of up to 500, parents before children
      ───────────────► POST /api/sync/push   (header: X-Sync-Key)
                                  │
                                  ▼
                        NTA.API  SyncController
                          a. Check the key against Master (only a hash of the key is stored)
                          b. Find which club the key belongs to
                          c. Look up that club's cloud database (Master: CompanyDatabases / BranchDirectories)
                          d. Insert or update each row by its ID (newer UpdatedAt wins)
                                  │
      ◄───────────────────────────┘  "OK, applied N rows"
   3. Mark those rows as synced (SyncedAt = UpdatedAt)
```

Key points to remember:
- **Nothing is lost if sync fails.** Unsynced rows simply stay "waiting" and go up next time. The top bar shows how many changes are waiting.
- **The club PC never holds cloud database passwords** — only a sync key. The cloud passwords live only in the API's settings. A stolen club PC can't open the cloud databases.
- **One club can't write into another club's cloud**: the key decides the club, and the branch must be registered to that club in Master.
- **Every table syncs automatically** — the engine reads the table list from the database model, so new tables need no extra sync code.
- **The API must be running** when you click Sync (the launcher starts it). Later it can be hosted online; only the address setting `Sync:ApiBaseUrl` changes.

Where: `NTA.APPLICATION\Sync\CloudSyncService.cs` (client), `NTA.INFRASTRUCTURE\sync\SyncEngine.cs` (shared engine), `NTA.API\Controllers\SyncController.cs` (server).

---

## 8. Branching — what works today, and what's planned

**Already supported by the design:**
- Master can hold **many clubs**, each with **one Tenant-Shared database** and **many branch databases** (enforced by database rules).
- Each branch has its **own database**; the sync API sends each branch's data to that branch's cloud copy.
- All branches of a club share one Tenant-Shared database for catalogs and logins.

**How a new branch would be added (future):**
1. Create a new Branch database at the new location (run the Branch migrations).
2. Add the branch to the club's Tenant-Shared `Branches` list and to Master's `BranchDirectories` (same ID in both).
3. Install the app there with that branch's connection string and `Sync:BranchId`.

**Not built yet (deliberately deferred):**
- A `provision` option to add a *second* branch (today it registers the first/main branch only).
- **Shared-data download for remote branches:** sync is one-way up. A branch in another city working offline would not receive catalog/price/user changes made at the main site. The planned fix is a read-only "pull down" of Tenant-Shared for non-main branches.
- An Admin "switch branch" option inside the app.

## 9. Adding a new client club (today, manual)

1. Create the club's two local databases (Tenant-Shared + Main Branch) and two cloud databases; apply the migrations.
2. Add the two cloud connection strings to the **API's** settings under new names (e.g. `ClubB_Shared`, `ClubB_Main`).
3. Run the provision command (registers the club in Master and prints its sync key **once**):
   ```
   dotnet run --project NTA.API -- provision --company-code CLUBB --company-name "Club B" --shared-key ClubB_Shared --branch-key ClubB_Main
   ```
4. On the club's PC, set `Sync:ApiBaseUrl` and `Sync:ApiKey`.

Fully automatic onboarding ("new client → databases appear") needs hosting that lets the API create databases; it's a future project.

---

## 10. Catalogs, seed data and prices

On start-up the app **seeds** Tenant-Shared (`TenantSharedSeeder.cs`). It only **adds what is missing** and fills prices only where they are blank — it never overwrites values the club has changed.

| Catalog | Seeded values (placeholders — confirm with the club) |
|---|---|
| Belt ranks | White → Black (8), with sessions needed per rank |
| Age categories | Kids 4–7, Juniors 8–12, Teens 13–17, Adults 18–39, Masters 40–99 |
| Weight categories | Fin, Fly, Bantam, Feather, Light, Welter, Middle, Heavy (example divisions) |
| Inquiry reasons | Training Programs, Schedule, Facilities, Payment Rates, Other |
| Membership plans | Monthly ₱1,200 · Quarterly ₱3,300 · Semi-Annual ₱6,000 · Annual ₱10,800 |
| Other fees | Promotion test ₱850 · Tournament ₱1,500 · Walk-in ₱250 |
| Promos | 5 promos with start/end dates (only valid ones appear in dropdowns) |
| Rules | Trial reminder drafted 1 day before the class |
| Demo logins | admin@ / manager@ / desk@ / desk2@ `nta.local` — password from User Secret `Seed:DevUserPassword` |

These feed every dropdown through `NTA.APPLICATION\Lookups\TenantLookups.cs`.

---

## 11. The modules and their key rules

### Leads & Inquiries (`Views\Leads\`, `Dialogs\LeadEditForm.cs`)
- **Lead form:** who is inquiring, how to reach them (phone or email required), source, reason ("Other" needs notes), assigned staff, status.
- **Trial booking is inside the lead form.** Ticking "Schedule a free trial class?" reveals date/time.
- **Trial outcomes:** Attended · No-Show (drafts a follow-up email) · Reschedule (creates a **new** booking; the old one is kept as history) · Cancel (no email).
- **Overdue:** a trial whose time passed with no outcome is flagged "Overdue" — **never** auto-marked No-Show.
- **Reminder emails** are drafted ~1 day before a trial (at app start and when the Emails tab opens).
- **Emails are never sent automatically.** A person reviews: Draft → Approved → Sent (or Discarded).
- **Convert to Athlete:** pre-fills the registration form from the lead; the lead becomes "Converted" only if registration succeeds.

### Athletes (`Views\Athletes\`, `Dialogs\AthleteEditForm.cs`, `CheckInForm.cs`)
- **Registration** computes automatically: age, age category, weight category, membership expiry (= start date + plan length), membership status.
- **Guardian name & contact are required only if under 18.**
- **First membership payment is taken at enrollment:** plan price − discount = amount due; tendered − due = change; **no partial payments**. Option to "collect later" creates an unpaid charge due on the start date.
- **Editing** an existing athlete: Manager or Admin. **Suspending** a membership: Admin only.
- **Check-in:** staff only pick the athlete. The **system decides**: denied if membership is Expired/Suspended and/or there is an overdue unpaid charge.
- **Admin override** lets a denied athlete in but keeps the record as **Denied**, with who and why — the history stays honest.

### Payments & Feedback (`Views\Payments\`, `Dialogs\RecordPaymentForm.cs`, `LogFeedbackForm.cs`)
- **Record payment** for an existing open charge, or a new one: Membership renewal / Promotion test / Tournament / Walk-in, priced from the catalog, optional discount.
- **Renewal extends membership:** from today if it had lapsed, or added after the current expiry if renewed early.
- **No partial payments** — Save stays disabled until the full amount is tendered.
- **Void (Admin only, reason required):**
  - *Void payment* → payment kept for audit, charge back to Unpaid.
  - *Void charge* (unpaid, raised in error) → charge kept as Void; a voided renewal takes back the membership time it gave.
- **Feedback & complaints:** about Desk Staff or Managers only (**Admins are never listed**); filer optional (anonymous); always starts **Pending**; only an **Admin** can resolve/dismiss, with notes.

---

## 12. Roles and permissions

| Action | Desk Staff | Manager | Admin |
|---|:-:|:-:|:-:|
| Leads, trials, emails, registration, check-in, record payments, log feedback | ✅ | ✅ | ✅ |
| Edit an existing athlete | ❌ (view only) | ✅ | ✅ |
| Suspend / lift membership | ❌ | ❌ | ✅ |
| Override a denied check-in | ❌ | ❌ | ✅ |
| Void a payment or charge | ❌ | ❌ | ✅ |
| Mark feedback under review / resolve / dismiss | ❌ | ❌ | ✅ |

**Important:** buttons are hidden for roles that can't use them, **and** every service checks the role again before acting (`ServiceBase.Deny(...)`). Hiding a button is a convenience; the real guard is in the service.

---

## 13. Security basics

- Passwords stored as a salted PBKDF2-SHA256 hash — never in plain text.
- All connection strings and keys live in **User Secrets** (id `nta-crms-dev`), never in the code.
- The club PC holds a **sync key**, not cloud passwords; Master stores only a hash of each key.
- Database "check rules" (e.g. payment tendered ≥ amount due, valid statuses) back up the app's own validation.
- Sensitive actions are written to the audit log with the user and reason.

---

## 14. The drag-and-drop designer — can I demo it? **Yes.**

All screens are normal WinForms forms/user controls with standard `.Designer.cs` files, so Visual Studio's designer can open and edit them.

### Live demo (2 minutes)
1. Open `backend\backend.slnx` in Visual Studio and **Build** once (the designer needs a built project).
2. In Solution Explorer open `backend\Dialogs\LeadEditForm.cs` (double-click, or right-click → **View Designer**, Shift+F7).
3. Drag a text box or label to a new spot, resize it, or change its **Text** in the Properties window.
4. Optional: drag a new **Label** from the **Toolbox** onto the form.
5. **Save** (Ctrl+S) — the designer rewrites `LeadEditForm.Designer.cs`.
6. Run the app — the form shows your change.

Good screens to demo: `Dialogs\LeadEditForm.cs`, `Dialogs\AthleteEditForm.cs`, `Dialogs\RecordPaymentForm.cs`, `Views\Leads\LeadsTab.cs`.

### What looks different in the designer (normal)
- **Colours and button styles** are applied when the app runs (`UI\UiKit.cs`), so the designer shows plain grey buttons.
- **Table columns** are created at run time from the models, so grids look empty in the designer.
- **Badges, student cards and the "View/Edit / Convert / Pay / Void" links** are created in code at run time.

### Safe vs. careful
- ✅ Safe: move, resize, change text, colours, fonts, add new labels/controls.
- ⚠️ Careful: **renaming** or **deleting** a control the code uses (e.g. `txtFirst`, `btnSave`) will break the build — the code refers to it by name.
- If the designer shows "could not be shown", rebuild the solution and reopen it.

---

## 15. Running and maintaining the system

| Task | How |
|---|---|
| Run fast (recommended) | Close Visual Studio → double-click `run-nta.cmd` (builds Release, starts API minimised + app) |
| Run from Visual Studio | Startup profile with **NTA.API + NTA_CRMS**; press F5 / Ctrl+F5 |
| Back up to the cloud | Click **Sync to cloud** (API must be running, internet needed) |
| See local data | SSMS → `.\SQLEXPRESS` → `NTA_Dev_Branch_Main` / `NTA_Dev_TenantShared` (right-click Databases → Refresh) |
| Change the database structure | Edit entities/contexts → `dotnet ef migrations add Name --project NTA.INFRASTRUCTURE --startup-project NTA.INFRASTRUCTURE --context BranchDbContext` (or `TenantSharedDbContext`) → apply to local **and** cloud |
| Apply migrations locally | `dotnet ef database update --project NTA.INFRASTRUCTURE --startup-project NTA.INFRASTRUCTURE --context <Context>` |
| Register a club / new sync key | `dotnet run --project NTA.API -- provision ...` (prints the key once) |

Rule of thumb: **local and cloud copies must always be on the same migration**, or sync will fail on new columns.

---

## 16. Performance — what was fixed and why

| Problem | Fix |
|---|---|
| SQL Express kept shutting databases down when idle (AUTO_CLOSE), then slow "recovery" on next use | Turned off; the app also turns it off automatically at start-up (`DatabaseTuning.cs`) |
| First use of each screen froze the window | Lists load in the background; a warm-up runs behind the login screen (`UI\Warmup.cs`, `UI\DataTabBase.cs`) |
| Sync every 2 minutes added load | Sync is now a button only |
| PC out of memory (8 GB) | SQL Server capped at 256 MB; run the Release build without Visual Studio (`run-nta.cmd`); close heavy apps |

---

## 17. Known limits / not built yet

- Development & Retention, Business Management (catalog editing screens), Reports, Dashboard, System Administration.
- Multi-branch extras: second-branch provisioning, Tenant-Shared pull-down for remote branches, branch switcher, branch-restricted logins.
- Emails are not actually sent by the app (staff send the approved text, then click "Mark as Sent").
- Deleting rows in Tenant-Shared isn't synced (edits are). There are no delete screens for catalogs yet.
- No automated test project in the repository yet (checks during development were run separately).
- Age category is stored at save time; it updates the next time the athlete record is saved after a birthday.

---

## 18. Glossary (plain words)

| Term | Meaning |
|---|---|
| **Tenant** | One client club |
| **Branch** | One physical location of a club |
| **Entity** | A table definition in code (e.g. `Athlete`) |
| **Model** | The shape of data a screen uses (form fields or a table row) — not the database table itself |
| **Service** | The code that validates, applies rules, checks permissions and saves |
| **Migration** | A recorded, repeatable change to the database structure |
| **Seed data** | Starting catalog values inserted automatically |
| **Derived value** | Computed, never typed (age, categories, expiry, change due) |
| **Soft delete** | Marked as deleted instead of erased, so history and sync keep it |
| **Sync key** | A secret that identifies a club to the cloud API |
| **Upsert** | "Insert if new, update if it already exists" |
| **Transaction** | A group of changes that all succeed or all fail together |
| **Offline-first** | The app works fully without internet; cloud is a backup |

---

## 19. Presentation cheat sheet

**60-second pitch**
> "NTA Athlete CRMS is an offline-first desktop system for taekwondo clubs. Front-desk staff record inquiries, book free trials, register athletes with their first payment, check them in, and collect renewals and fees. Everything is saved instantly on the club's own computer, so it works without internet, and one click backs it up to the cloud. The design is three-tier: a platform Master database that knows every client club, a shared database per club for catalogs and staff, and a database per branch for daily records. Screens never touch the database directly — every action goes through models and services that enforce the business rules and permissions."

**Likely questions and short answers**

| Question | Answer |
|---|---|
| What if the internet is down? | Nothing changes for staff. Data is saved locally; the next sync uploads it. |
| Can one club see another club's data? | No. Each club's sync key only reaches that club's cloud databases, and Master is never on a club PC. |
| Why not connect the app straight to the cloud database? | It would put cloud passwords on every club PC. The API keeps them on the server. |
| How do you stop wrong data? | Three layers: form checks, service rules (with permission checks), and database check rules. |
| Can staff change the check-in decision? | No. The system decides; only an Admin can override, and the denial stays on record. |
| Why can't you edit a booking's date? | Rescheduling creates a new booking and keeps the old one, so the full history is visible. |
| Are emails sent automatically? | Never. The system drafts; a person reviews and sends. |
| Is the UI bound directly to the database? | No — screens use models; services map models to tables. |
| How would a second branch work? | Its own database and app install, sharing the club's Tenant-Shared catalogs; registered in Master. The remote catalog download is the next planned piece. |
| Was it built with the drag-and-drop designer? | Every screen has a standard designer file and can be opened, moved and edited in Visual Studio's designer. |
