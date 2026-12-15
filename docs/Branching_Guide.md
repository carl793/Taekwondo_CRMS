# Adding a branch: how it works, in the app and in the code

NTA Athlete CRMS, Lab 3 (Premium plan). HANDOVER sections 9.30 to 9.37 hold the full history; this guide is the short version for explaining it.

## The idea in one paragraph

A club's branch cannot be created by the club itself and is never hard-coded. **Main asks, the provider decides, the key does the rest.** Main's Admin sends a request from the app; the provider approves it in the Provider Console, which creates the branch in Master and issues its **branch key**; the key is the only thing carried to the new branch's PC. Pasting it there creates the branch's own database, downloads the club's set-up from Main (plans, fees, belts and other lookup tables) and binds the PC to that branch. The branch then creates its own Admin account, starts with zero records, and from its first Sync on appears in Main's consolidated reports.

## The rules it keeps

| Rule | What it means here |
|---|---|
| One branch = one database | A new branch gets its own database (on the demo laptop `NTA_TenantC_Toril`, beside `NTA_TenantC_Main`), with the same tables as every branch. No shared tenant database. |
| The key is the identity | Every call to the cloud carries the branch key (header `X-Sync-Key`). The API finds the club and the branch from the key alone (only its SHA-256 hash is stored in Master), never from what the request says. |
| Single writer | Club-wide tables (plans, fees, belts, staff, settings; `IMainOwned`) are written by Main only. A branch's records (athletes, payments, attendance; `IBranchOwned`) are written by that branch only. A branch downloads only club-wide tables; only Main downloads other branches' records. |
| Only Main and the provider decide branches | Only Main can ask (Premium, within the plan's branch limit); only the Provider Console creates the branch. |
| Nothing is assumed | A new branch gets no demo data and no copied records. It is asked for one thing only: its Admin account. |

## The flow at a glance

```mermaid
sequenceDiagram
    autonumber
    actor MA as Main's Admin
    participant M as Main PC (app + Main DB)
    participant API as NTA.API (cloud)
    participant CM as Cloud Master
    actor P as Provider (Console)
    participant T as Toril PC (app)
    participant CDB as Club's cloud DB

    MA->>M: Branch Management > Request a branch
    M->>API: POST api/branches/requests (Main's key)
    API->>CM: BranchRequest (Pending)
    P->>CM: Branch requests > Approve
    Note over P,CM: branch added to Master, key issued (hash stored), Master published
    P-->>T: key sent outside the app (e.g. Messenger)
    T->>API: GET api/branches (Main's key): Toril appears in the sign-in list
    T->>API: GET api/licence (Toril's key)
    Note over T: database created (all migrations)
    T->>API: GET api/sync/pull (club-wide tables only)
    API->>CDB: read Main's catalogs and settings
    T->>API: POST api/onboarding/admin (Toril's Admin)
    API->>CDB: User row, home = Toril, role Admin
    M->>API: Sync (pull): Toril's Admin and records
    Note over M: People lists Toril's Admin; Reports filter offers Toril
```

## Step by step: what you see, what the code does

Pictures are in [docs/branch-flow/](branch-flow/). They were taken from the real windows on throwaway databases, driven in this order by `tools/dev/ui-probe/BranchFlowShots.cs` (`NTA_UI_BRANCHFLOW=<folder>`).

### 1. Main asks for the branch (Main's Admin, Business Management > Branch Management)

| | |
|---|---|
| ![](branch-flow/01-main-branch-management.png) | **The club before:** Main and Branch 2. Only Main's Admin sees this tab (Premium). The list comes from the provider (`GET api/branches`, Main's key). |
| ![](branch-flow/02-request-form-filled.png) | **Request a branch:** name, contact, address and the reason the provider reads. `BranchRequestForm` → `BranchManagementService.RequestAsync` → `POST api/branches/requests`. The API takes the club and the asker from the key, and refuses anyone but Main, a plan without branches or at its limit, and a name already used or waiting. |
| ![](branch-flow/03-request-sent-message.png) | The request is stored in the **cloud Master** (`BranchRequest`, Pending). Nothing is created yet. |
| ![](branch-flow/04-main-request-pending.png) | **Requests** shows it waiting, with **Withdraw** while it is pending. |

### 2. The provider approves it (Provider Console > Branch requests)

| | |
|---|---|
| ![](branch-flow/05-provider-request-received.png) | The request arrives with the club, its plan, the reason and how many branches the club has. |
| ![](branch-flow/06-provider-approve-confirm.png) | **Approve...** asks for an optional note to the club. A decline needs a reason. |
| ![](branch-flow/07-provider-key-issued.png) | `BranchRequestService.Approve`: adds the branch to Master (`BranchDirectory`), issues its key (`CompanySyncCredential`; **only the key's SHA-256 hash is stored**), publishes Master to the cloud, marks the request Approved. The key is shown **once**; the provider sends it to the club outside the app (e.g. Messenger). This key belongs to a throwaway test database that no longer exists. |
| ![](branch-flow/08-provider-request-approved.png) | The request now reads Approved, with the note, and the club has 3 branches. |

### 3. Main sees the answer

| | |
|---|---|
| ![](branch-flow/09-main-branches-toril-listed.png) | **Branches** at Main lists Toril, still with no data received ("Not yet") and no staff. |
| ![](branch-flow/10-main-request-approved.png) | **Requests** shows Approved with the provider's note. |

### 4. The branch PC: the sign-in list finds the new branch

| | |
|---|---|
| ![](branch-flow/11-login-new-branch-found.png) | When the sign-in screen opens (and whenever its list is opened), `BranchWorkstations.FindAsync` asks the cloud with Main's key which branches the club has, and adds a workstation for each new one: **"Tenant C - Toril"**, database **`NTA_TenantC_Toril`** on Main's SQL Server (named from Main's). Nothing is typed or hard-coded. On a real club PC with one workstation this never runs. |
| ![](branch-flow/12-login-toril-set-up.png) | Picking Toril only checks whether its database exists (`CrmsDatabases.Exists`). It doesn't yet: **Set up** instead of Sign in. |

### 5. Pasting the key builds the branch

| | |
|---|---|
| ![](branch-flow/13-activate-empty.png) | **Set up** opens the activation window for Toril. |
| ![](branch-flow/14-activate-key-pasted.png) | The key the provider sent is pasted. |
| ![](branch-flow/15-activate-creating-database.png) | `LicenceService.ActivateAsync` with `ActivationOptions`, step by step: (1) checks the key with the provider (`GET api/licence`) and **refuses a key of another branch before anything is created**; (2) **creates the database** with every migration (the same tables as every branch; this is when it appears in SSMS); (3) downloads the club's set-up from Main (`BranchDownload.PullAsync`, club-wide tables only); (4) saves the licence, the key protected with Windows DPAPI. |
| ![](branch-flow/16-activated-message.png) | Activated: the PC is now Katma Taekwondo Club - Toril, and the club's catalogs and settings have arrived. |

### 6. The branch's set-up (onboarding)

| | |
|---|---|
| ![](branch-flow/17-onboarding-1-from-main.png) | Opens by itself. **Page 1: what arrived from Main** (counted from the new database): plans, fees, promos, belts, categories, reasons, templates, rules, branches; the lists built into the app; and **"Records: none yet"**. Nothing here is typed again. |
| ![](branch-flow/18-onboarding-2-admin-account.png) | **Page 2: the only thing asked.** The branch's Admin account. Until it exists, `AuthService.Login` refuses everyone at this branch, even the club's Admin. |
| ![](branch-flow/19-branch-set-up-message.png) | **Create account:** the password is hashed on this PC; `POST api/onboarding/admin` creates the account in the club's cloud database (role Admin, home branch = the key's branch). The API refuses Main, a used email, and any branch that ever had staff (the door closes for good). The branch then downloads the account and writes an audit log entry. |

### 7. Back at the sign-in, then into the new branch

| | |
|---|---|
| ![](branch-flow/20-login-after-set-up.png) | Back on the sign-in screen: Toril is a normal activated branch now, with the new Admin's email filled in. |
| ![](branch-flow/21-login-signing-in-toril.png) | Signing in with the password chosen at the set-up. |
| ![](branch-flow/22-toril-dashboard.png) | **The new branch's dashboard: zero everywhere.** It has no demo data and no copied records. The side card reads "Admin · Toril". |
| ![](branch-flow/23-toril-athlete-records-empty.png) | Athlete Records: empty. The filters (belts, memberships) already hold Main's lists. |
| ![](branch-flow/24-toril-payments-empty.png) | Payments: empty. |
| ![](branch-flow/25-toril-registration-empty.png) | Registration: empty, ready for the first enrolment. |
| ![](branch-flow/26-toril-enroll-plans-from-main.png) | **The lookup data inherited from Main, where it is used:** enrolling at Toril offers Main's plans at Main's prices (Monthly ₱1,200, Quarterly ₱3,300, Semi-Annual ₱6,000, Annual ₱10,800), with Main's discounts and belts (payment types are built into the app). A branch has no Catalog tab: catalogs are Main's to change. (The red hint is only because the picture skipped page 1.) |

### 8. Main takes the branch in

| | |
|---|---|
| ![](branch-flow/27-main-people-new-admin.png) | After Main's next **Sync**: People lists **Rina Dela Cruz, Admin, Toril**. From now on Main manages that account (roles, password reset, more staff for Toril). |
| ![](branch-flow/28-main-branch-management-after.png) | Branch Management: Toril has sent its data and has 1 staff account. |
| ![](branch-flow/29-main-reports-all-branches.png) | Reports: the **branch filter** offers This branch, All branches, Branch 2 and **Toril**. |
| ![](branch-flow/30-main-reports-toril.png) | Reports filtered to Toril: empty, as expected for a new branch. |
| ![](branch-flow/31-main-branch-consolidation.png) | **Branch Consolidation:** Main Branch, Branch 2 and Toril side by side, with the All-branches total. |

## What the new branch gets, and what it doesn't

| Arrives from Main at activation (club-wide, `IMainOwned`) | Built into the app | Asked at the set-up | Never copied |
|---|---|---|---|
| Membership plans and their prices, fees, promos and discounts, belt ranks, age and weight categories, inquiry reasons, email templates, risk rules, the club's branch list, Main's staff accounts | Payment methods, disciplines | The branch's Admin: name, email (sign-in name), password twice | Athletes, payments, attendance, leads, and every other record of Main or another branch (`IBranchOwned`) |

Catalogs are not asked at a branch on purpose: they belong to the whole club and Main is their only writer. Prices stay the same at every branch.

## The checks that keep it safe

| Where | Refused |
|---|---|
| Request (`BranchesController.Create`) | Not Main; a suspended club; not Premium; the plan's branch limit reached; a branch or a waiting request with that name; empty reason |
| Approval (`BranchRequestService.Approve`) | A request already decided |
| Activation (`LicenceService.ActivateAsync`) | An unknown or revoked key; **a key for another branch** ("This key is for ... Branch 2, not Toril. Nothing was created"), checked before the database is created; a branch whose Main hasn't synced its set-up yet |
| Opening a workstation (`Workstation.Prepare`) | An added workstation whose database belongs to another branch |
| Sign-in before set-up (`AuthService.Login`) | Everyone, even the club's Admin: "This branch is new and not set up yet" |
| Set-up (`OnboardingController.CreateAdmin`) | Main (it has no set-up step); a switched-off club or branch; an email the club already uses; a branch where any staff account was ever homed (the door closes for good). A retry with the same account id returns the same account, never a second one |
| Main's Sync (`AdoptBranchStaffAsync`) | A staff account of an unknown branch or with an email Main already uses (held back, taken on a later Sync) |

## How Main sees the new branch

- **Staff:** at Main's next Sync, `BranchDownload.AdoptBranchStaffAsync` copies the branch's Admin into Main's User table; from then on Main manages that account in People (roles, password resets, more staff for the branch). The Sync message says "1 new branch staff account(s) added to People".
- **Records:** Main's Sync pulls every other branch's records (`IBranchOwned` tables, the Premium Consolidation feature), so Reports has a branch filter (All branches, Main, Branch 2, Toril) and Branch Consolidation compares the branches. A branch's own reports show only itself.
- **Branch list:** Main's Branch table follows Master through the licence answer at each Sync, so Toril appears in Branch Management and in the filters without anyone typing it.

## Where it is in the code

| Part | File |
|---|---|
| Main's request window and tab | [BranchRequestForm.cs](../backend/Dialogs/BranchRequestForm.cs), [BranchManagementTab.cs](../backend/Views/Business/BranchManagementTab.cs), [BranchManagementService.cs](../NTA.APPLICATION/Services/BranchManagementService.cs) |
| API: branch list and requests | [BranchesController.cs](../NTA.API/Controllers/BranchesController.cs) (`GET api/branches`, `POST api/branches/requests`) |
| API: who is calling | [BranchKeyAuthenticator.cs](../NTA.API/BranchKeyAuthenticator.cs) |
| Provider approval | [RequestsView.cs](../NTA.PROVIDER/Views/RequestsView.cs), [BranchRequestService.cs](../NTA.APPLICATION/Provider/BranchRequestService.cs) (`Approve`: add branch, issue key, publish Master) |
| The sign-in list finds new branches | [BranchWorkstations.cs](../NTA.APPLICATION/Licensing/BranchWorkstations.cs) (`FindAsync`, `ProfileName`, `DatabaseName`), [LoginForm.cs](../backend/LoginForm.cs) (`FindBranches`), [Program.cs](../backend/Program.cs) |
| The key builds the database | [Workstation.cs](../backend/Infrastructure/Workstation.cs) (`Pending`, `ActivateAsync`), [ActivationForm.cs](../backend/Dialogs/ActivationForm.cs), [LicenceService.cs](../NTA.APPLICATION/Licensing/LicenceService.cs) (`ActivateAsync` with `ActivationOptions`), [CrmsDatabases.cs](../NTA.INFRASTRUCTURE/data/CrmsDatabases.cs) (`Exists`, `Migrate`) |
| The club's set-up downloaded | [BranchDownload.cs](../NTA.APPLICATION/Sync/BranchDownload.cs) (`PullAsync`), [SyncController.cs](../NTA.API/Controllers/SyncController.cs) (`pull`: a branch gets club-wide tables only) |
| The set-up (onboarding) | [OnboardingForm.cs](../backend/Dialogs/OnboardingForm.cs), [BranchOnboardingService.cs](../NTA.APPLICATION/Licensing/BranchOnboardingService.cs) (`IsRequired`, `Summary`, `CreateAdminAsync`), [OnboardingController.cs](../NTA.API/Controllers/OnboardingController.cs) (`POST api/onboarding/admin`), [AuthService.cs](../NTA.APPLICATION/Services/AuthService.cs) |
| Main takes the new staff in | [CloudSyncService.cs](../NTA.APPLICATION/Sync/CloudSyncService.cs), `BranchDownload.AdoptBranchStaffAsync` |
| Consolidated reports | [ReportsTab.cs](../backend/Views/Reports/ReportsTab.cs) (branch filter), [ConsolidationTab.cs](../backend/Views/Reports/ConsolidationTab.cs) |
| Rehearsal reset (development only) | [remove-demo-branch.cmd](../remove-demo-branch.cmd), [DemoBranchRemover.cs](../tools/dev/remove-demo-branch/DemoBranchRemover.cs) |

No new tables were needed for 9.37: the branch, its key and its request already existed in Master (`BranchDirectory`, `CompanySyncCredential`, `BranchRequest`), and the branch database's `Branch`, `User` and `BranchLicense` tables already carried everything. See the ERD below.

## Explaining it in one minute

1. "A branch is never created by the club or typed into the code. Main's Admin requests it; the provider approves it in the Provider Console. Approval adds the branch to Master and issues a branch key; only the key's hash is stored."
2. "The key is the branch's identity. On the branch PC, the sign-in list already shows the new branch, because the app asks the cloud which branches the club has. Pasting the key creates the branch's own database with the same tables as every branch, downloads the club's set-up from Main, and binds that database to the branch."
3. "Nobody can sign in until the branch creates its own Admin. That is the only thing it is asked; prices and catalogs come from Main, which is their only writer. The branch starts with zero records."
4. "From then on each branch writes only its own records, and Main's Sync collects them: Main's People lists the new Admin, and Main's reports can show all branches together or filter by branch."
5. "Every step is checked from the key: the wrong branch's key is refused before anything is created, the set-up door closes after first use, and a branch never receives another branch's records."

## How it is tested

- **Lab 3 tests** (`tools/dev/lab3-tests`, 154 checks): three rounds of request, approval, the workstation appearing, another branch's key refused, the key creating the database, the club's set-up with zero records, the set-up refusing sign-in until the Admin exists, the Admin signing in at that branch only, Main's Sync adopting the account, the branch's first athlete reaching Main's consolidated copy, the rehearsal reset, and the same branch added again.
- **Lab 2 tests** 385/385 and **end-to-end tests** 285/285: Labs 1 and 2 are unchanged.
- **UI probe**: the new-branch windows fit and behave; `NTA_UI_BRANCHFLOW` produces the pictures above.

## ERD

Generated from the code's own data model (`tools/dev/erd-generator`), so it matches the databases exactly:

- [docs/ERD_v6.md](ERD_v6.md): every table and column, readable on GitHub.
- [docs/erd/branch-database.mmd](erd/branch-database.mmd) and [docs/erd/master-database.mmd](erd/master-database.mmd): Mermaid `erDiagram` code. In draw.io: **Arrange > Insert > Advanced > Mermaid**, paste, Insert. Also renders in GitHub and mermaid.live.
- [docs/erd/NTA_CRMS_ERD.drawio](erd/NTA_CRMS_ERD.drawio): a ready-made draw.io diagram (all 45 tables of both databases on one page, grouped by area; each table a box with its columns, PK/FK marked; relationship lines). In draw.io: **File > Open from > Device**, or **File > Import from > Device** to add it to an open diagram.
