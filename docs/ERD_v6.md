# NTA Athlete CRMS: ERD v6

Generated from the code's database model by `tools/dev/erd-generator` (35 branch tables, 10 Master tables). It replaces `NTA_CRMS_ERD (6).md`. Don't edit it by hand; run the generator after a migration.

- **Branch design**: every branch's local database and every club's cloud database. **Master design**: the provider's local and cloud Master.
- Not drawn, on every synced table: `CreatedAt`, `UpdatedAt`, `IsDeleted`, `SyncedAt`; and `BranchId` on every day-to-day table (stamped automatically).
- Keys are GUIDs. Money is decimal(10,2). Times are stored in UTC. `nvarchar_100` means at most 100 characters.
- "plain id, checked in services": the column names a row of another table but is not a database foreign key (club-wide catalogs and staff).
- A table drawn a second time shows only its key.

## 1. Club-wide: staff, branches and catalogs

Written only by the Main branch.

```mermaid
erDiagram
    User {
        guid UserId PK
        guid BranchId FK "optional"
        nvarchar_200 FullName
        nvarchar_200 Email
        nvarchar_500 PasswordHash
        nvarchar_30 Role
        bool IsActive
        datetime LastLoginAt "optional"
    }
    Branch {
        guid BranchId PK
        nvarchar_200 BranchName
        nvarchar_500 Address "optional"
        bool IsMainBranch
        bool IsActive
    }
    MembershipPlan {
        guid PlanId PK
        nvarchar_100 Name
        decimal Price "optional"
        int DurationMonths
        bool IsActive
    }
    Promo {
        guid PromoId PK
        nvarchar_100 Name
        nvarchar_30 DiscountType
        decimal DiscountValue
        date ValidFrom "optional"
        date ValidTo "optional"
        bool IsActive
        nvarchar_20 Kind
        nvarchar_20 Eligibility
        bool MembershipOnly
        bool OncePerPerson
    }
    ChargeFee {
        guid ChargeFeeId PK
        nvarchar_50 ChargeType
        decimal Amount
        bool IsActive
    }
    BeltRank {
        guid BeltRankId PK
        nvarchar_100 Name
        int SortOrder
        int RequiredSessions "optional"
        nvarchar_30 CompetitionLevel "optional"
    }
    AgeCategory {
        guid AgeCategoryId PK
        nvarchar_100 Name
        int MinAge
        int MaxAge
    }
    WeightCategory {
        guid WeightCategoryId PK
        nvarchar_100 Name
        decimal MinWeight
        decimal MaxWeight
        nvarchar_10 Gender "optional"
    }
    InquiryReasonType {
        guid InquiryReasonId PK
        nvarchar_100 Name
        int SortOrder
        bool IsActive
    }
    RiskRuleConfig {
        guid RuleId PK
        nvarchar_100 RuleType
        decimal ThresholdValue
        nvarchar_100 Name "optional"
        bool IsActive
    }
    EmailTemplateConfig {
        guid TemplateId PK
        nvarchar_50 TemplateType
        nvarchar_100 Name "optional"
        bool IsActive
        guid TriggerRuleId FK "optional"
        nvarchar_200 Subject "optional"
        nvarchar_max Body "optional"
    }
    TenantAuditLog {
        guid AuditId PK
        guid UserId FK
        nvarchar_50 ActionType
        nvarchar_100 EntityAffected
        guid EntityId "plain id, checked in services"
        nvarchar_1000 Details "optional"
        datetime Timestamp
    }
    Branch |o--o{ User : "BranchId"
    RiskRuleConfig |o--o{ EmailTemplateConfig : "TriggerRuleId"
    User ||--o{ TenantAuditLog : "UserId"
```

## 2. Front desk: leads, athletes, check-ins, emails, feedback

Written by the branch that owns the row.

```mermaid
erDiagram
    Lead {
        guid LeadId PK
        nvarchar_100 FirstName
        nvarchar_100 LastName
        nvarchar_200 GuardianName "optional"
        nvarchar_30 ContactNumber "optional"
        nvarchar_200 Email "optional"
        nvarchar_20 Source
        guid InquiryReasonId "plain id, checked in services"
        nvarchar_1000 InterestNotes "optional"
        nvarchar_20 Status
        guid AssignedTo "plain id, checked in services"
        guid ConvertedAthleteId FK "optional"
    }
    TrialSession {
        guid TrialId PK
        guid LeadId FK
        datetime ScheduledAt
        nvarchar_20 Status
        nvarchar_1000 Notes "optional"
        guid BookedBy "plain id, checked in services"
        guid RescheduledFromId FK "optional"
    }
    Athlete {
        guid AthleteId PK
        nvarchar_100 FirstName
        nvarchar_100 LastName
        date Birthdate
        nvarchar_10 Gender
        decimal WeightKg
        nvarchar_20 Specialization
        nvarchar_30 ContactNumber "optional"
        nvarchar_200 Email "optional"
        nvarchar_500 Address "optional"
        nvarchar_200 EmergencyContact "optional"
        nvarchar_200 GuardianName "optional"
        nvarchar_30 GuardianContactNumber "optional"
        bool EmailOptIn
        guid BeltRankId "plain id, checked in services"
        guid WeightCategoryId "optional, plain id, checked in services"
        guid AgeCategoryId "optional, plain id, checked in services"
        guid MembershipPlanId "optional, plain id, checked in services"
        date EnrollmentDate
        date MembershipStartDate "optional"
        date MembershipExpiryDate "optional"
        nvarchar_30 MembershipStatus
        date LastPromotionDate "optional"
        nvarchar_500 PhotoUrl "optional"
        nvarchar_300 PhotoPublicId "optional"
        bool PhotoConsent
        nvarchar_40 QrToken "optional"
    }
    AttendanceRecord {
        guid AttendanceId PK
        guid AthleteId FK
        datetime CheckInDateTime
        nvarchar_20 Status
        nvarchar_500 DenialReason "optional"
        guid RecordedBy "plain id, checked in services"
        guid OverrideBy "optional, plain id, checked in services"
        nvarchar_500 OverrideReason "optional"
        nvarchar_20 OverrideStatus "optional"
        guid OverrideRequestedBy "optional, plain id, checked in services"
        nvarchar_250 OverrideRequestNote "optional"
    }
    EmailLog {
        guid EmailId PK
        nvarchar_10 RecipientType
        guid RecipientId "plain id, checked in services"
        nvarchar_50 TemplateType
        nvarchar_30 Status
        nvarchar_300 Subject "optional"
        nvarchar_4000 Body "optional"
        guid ReviewedBy "optional, plain id, checked in services"
        datetime SentAt "optional"
        nvarchar_200 ToAddress "optional"
        nvarchar_150 SourceKey "optional"
        datetime ApprovedAt "optional"
        guid SentBy "optional, plain id, checked in services"
        int SendAttempts
        nvarchar_500 LastError "optional"
        nvarchar_200 ProviderMessageId "optional"
    }
    FeedbackComplaint {
        guid FeedbackId PK
        guid AthleteId FK "optional"
        guid SubjectStaffId "plain id, checked in services"
        nvarchar_20 Type
        nvarchar_2000 Description
        nvarchar_20 Status
        guid RecordedBy "plain id, checked in services"
        guid ResolvedBy "optional, plain id, checked in services"
        nvarchar_2000 ResolutionNotes "optional"
        datetime ResolvedAt "optional"
        guid ReviewStartedBy "optional, plain id, checked in services"
        datetime ReviewStartedAt "optional"
        nvarchar_1000 ReviewNotes "optional"
    }
    AuditLog {
        guid AuditId PK
        guid UserId "plain id, checked in services"
        nvarchar_50 ActionType
        nvarchar_100 EntityAffected
        guid EntityId "plain id, checked in services"
        nvarchar_1000 Details "optional"
        datetime Timestamp
    }
    Athlete |o--o{ Lead : "ConvertedAthleteId"
    Lead ||--o{ TrialSession : "LeadId"
    TrialSession |o--o{ TrialSession : "RescheduledFromId"
    Athlete ||--o{ AttendanceRecord : "AthleteId"
    Athlete |o--o{ FeedbackComplaint : "AthleteId"
```

## 3. Money

Written by the branch that owns the row. A payment is never edited; a refund is its own row.

```mermaid
erDiagram
    Athlete {
        guid AthleteId PK
    }
    Charge {
        guid ChargeId PK
        guid AthleteId FK
        nvarchar_50 ChargeType
        decimal Amount
        nvarchar_20 Status
        date DueDate "optional"
        guid PromoId "optional, plain id, checked in services"
        decimal DiscountAmount
        guid MembershipPlanId "optional, plain id, checked in services"
        decimal StandardPrice "optional"
        nvarchar_200 Description "optional"
        date CancelledOn "optional"
        guid CancelledBy "optional, plain id, checked in services"
        nvarchar_500 CancelReason "optional"
        date PeriodStart "optional"
        date PeriodEnd "optional"
        guid PromotionTestId FK "optional, to PromotionTestEvent"
        guid TournamentId FK "optional, to TournamentEvent"
    }
    Payment {
        guid PaymentId PK
        guid ChargeId FK
        decimal AmountDue
        decimal AmountTendered
        decimal ChangeGiven
        nvarchar_20 PaymentMethod
        date PaymentDate
        guid RecordedBy "plain id, checked in services"
        bool IsVoided
        nvarchar_500 VoidReason "optional"
        guid VoidedBy "optional, plain id, checked in services"
        guid BatchId "optional, plain id, checked in services"
    }
    Refund {
        guid RefundId PK
        guid PaymentId FK
        nvarchar_30 Kind
        decimal Amount
        nvarchar_20 RefundMethod
        date RefundDate
        nvarchar_500 Reason
        guid RecordedBy "plain id, checked in services"
    }
    Athlete ||--o{ Charge : "AthleteId"
    Charge ||--o{ Payment : "ChargeId"
    Payment ||--o{ Refund : "PaymentId"
```

## 4. Development: promotion tests and tournaments

Written by the branch that owns the row. Each entry has at most one fee charge.

```mermaid
erDiagram
    Athlete {
        guid AthleteId PK
    }
    Charge {
        guid ChargeId PK
    }
    PromotionTestEvent {
        guid PromotionTestId PK
        nvarchar_150 Name
        date EventDate
        time StartTime "optional"
        nvarchar_200 Venue "optional"
        decimal FeeAmount
        date PaymentDueDate "optional"
        nvarchar_20 Status
        nvarchar_1000 Notes "optional"
        guid CreatedBy "plain id, checked in services"
        guid CompletedBy "optional, plain id, checked in services"
        datetime CompletedAt "optional"
        guid CancelledBy "optional, plain id, checked in services"
        nvarchar_500 CancelReason "optional"
    }
    PromotionTestParticipant {
        guid ParticipantId PK
        guid PromotionTestId FK
        guid AthleteId FK
        guid FromBeltRankId "plain id, checked in services"
        guid TargetBeltRankId "plain id, checked in services"
        int SessionsAtEnlist
        int RequiredAtEnlist "optional"
        nvarchar_500 ExceptionReason "optional"
        guid FeeChargeId FK "optional"
        guid UnpaidAllowedBy "optional, plain id, checked in services"
        nvarchar_500 UnpaidReason "optional"
        nvarchar_20 Result
        nvarchar_500 ResultNotes "optional"
        guid ResultBy "optional, plain id, checked in services"
        datetime ResultAt "optional"
        guid PromotionId FK "optional"
    }
    BeltPromotionRecord {
        guid PromotionId PK
        guid AthleteId FK
        guid FromBeltRankId "plain id, checked in services"
        guid ToBeltRankId "plain id, checked in services"
        date PromotionDate
        guid RecordedBy "plain id, checked in services"
        guid PromotionTestId FK "optional"
        int SessionsCompleted "optional"
        bool IsReversed
        guid ReversedBy "optional, plain id, checked in services"
        nvarchar_500 ReverseReason "optional"
    }
    TournamentEvent {
        guid TournamentId PK
        nvarchar_200 Name
        date EventDate
        time StartTime "optional"
        nvarchar_200 Venue "optional"
        nvarchar_200 Organizer "optional"
        date RegistrationDeadline "optional"
        decimal FeeAmount
        nvarchar_20 Status
        nvarchar_1000 Notes "optional"
        guid CreatedBy "plain id, checked in services"
        guid SubmittedBy "optional, plain id, checked in services"
        datetime SubmittedAt "optional"
        guid CancelledBy "optional, plain id, checked in services"
        nvarchar_500 CancelReason "optional"
    }
    TournamentRoster {
        guid RosterId PK
        guid TournamentId FK
        guid AthleteId FK
        guid FeeChargeId FK "optional"
        nvarchar_20 Discipline
        nvarchar_20 Status
        guid UnpaidAllowedBy "optional, plain id, checked in services"
        nvarchar_500 UnpaidReason "optional"
        int AgeAtEvent "optional"
        decimal WeightKg "optional"
        nvarchar_10 Gender "optional"
        nvarchar_100 AgeCategoryName "optional"
        nvarchar_100 WeightCategoryName "optional"
        nvarchar_100 BeltRankName "optional"
        nvarchar_30 CompetitionLevel "optional"
        nvarchar_200 DivisionText "optional"
    }
    Athlete ||--o{ Charge : "AthleteId"
    PromotionTestEvent |o--o{ Charge : "PromotionTestId"
    TournamentEvent |o--o{ Charge : "TournamentId"
    Athlete ||--o{ PromotionTestParticipant : "AthleteId"
    Charge |o--o{ PromotionTestParticipant : "FeeChargeId"
    BeltPromotionRecord |o--o{ PromotionTestParticipant : "PromotionId"
    PromotionTestEvent ||--o{ PromotionTestParticipant : "PromotionTestId"
    Athlete ||--o{ BeltPromotionRecord : "AthleteId"
    PromotionTestEvent |o--o{ BeltPromotionRecord : "PromotionTestId"
    Athlete ||--o{ TournamentRoster : "AthleteId"
    Charge |o--o{ TournamentRoster : "FeeChargeId"
    TournamentEvent ||--o{ TournamentRoster : "TournamentId"
```

## 5. Retention and inventory

Written by the branch that owns the row.

```mermaid
erDiagram
    Athlete {
        guid AthleteId PK
    }
    RetentionFlag {
        guid FlagId PK
        guid AthleteId FK
        nvarchar_500 FlagReason
        nvarchar_20 Status
        guid ActionBy "optional, plain id, checked in services"
        nvarchar_2000 ActionNotes "optional"
        datetime ActionAt "optional"
        nvarchar_200 ReasonCode
        date OpenedOn
        nvarchar_300 EpisodeKey
        datetime ResolvedAt "optional"
        guid ResolvedBy "optional, plain id, checked in services"
        nvarchar_30 Outcome "optional"
        nvarchar_2000 ResolutionNotes "optional"
    }
    RetentionAction {
        guid ActionId PK
        guid FlagId FK
        guid AthleteId "plain id, checked in services"
        nvarchar_20 ActionType
        nvarchar_1000 Notes
        datetime ActionAt
        guid ActionBy "plain id, checked in services"
        guid CampaignId "optional, plain id, checked in services"
    }
    Campaign {
        guid CampaignId PK
        nvarchar_150 Name
        nvarchar_20 Goal
        nvarchar_2000 Basis
        nvarchar_30 OpportunityCode "optional"
        nvarchar_10 Audience
        nvarchar_1000 AudienceRule "optional"
        nvarchar_500 AudienceText "optional"
        nvarchar_40 FindingCode "optional"
        guid PromoId "optional, plain id, checked in services"
        nvarchar_300 Subject "optional"
        nvarchar_4000 Body "optional"
        date StartDate
        date EndDate
        int MeasureDays
        bool HoldOut
        decimal BaselineRate "optional"
        nvarchar_500 BaselineText "optional"
        nvarchar_20 Status
        guid CreatedBy "plain id, checked in services"
        datetime StartedAt "optional"
        guid StartedBy "optional, plain id, checked in services"
        datetime EndedAt "optional"
        nvarchar_500 CancelReason "optional"
    }
    CampaignTarget {
        guid TargetId PK
        guid CampaignId FK
        nvarchar_10 RecipientType
        guid RecipientId "plain id, checked in services"
        bool InHoldOut
        nvarchar_20 Outcome "optional"
        date OutcomeOn "optional"
    }
    EquipmentItem {
        guid ItemId PK
        nvarchar_200 ItemName
        nvarchar_100 Category "optional"
        int ReorderThreshold
        bool IsActive
    }
    EquipmentMovement {
        guid MovementId PK
        guid ItemId FK
        nvarchar_20 MovementType
        int Quantity
        nvarchar_500 Reason "optional"
        date MovementDate
        guid RecordedBy "plain id, checked in services"
    }
    Athlete ||--o{ RetentionFlag : "AthleteId"
    RetentionFlag ||--o{ RetentionAction : "FlagId"
    Campaign ||--o{ CampaignTarget : "CampaignId"
    EquipmentItem ||--o{ EquipmentMovement : "ItemId"
```

## 6. This PC only

Never synced.

```mermaid
erDiagram
    BranchLicense {
        guid BranchLicenseId PK
        guid CompanyId "plain id, checked in services"
        nvarchar_50 CompanyCode
        nvarchar_200 CompanyName
        guid BranchId "plain id, checked in services"
        nvarchar_200 BranchName
        bool IsMainBranch
        nvarchar_20 Tier
        date SubscriptionEndDate "optional"
        bool IsSuspended
        nvarchar_2000 GrantedFeatures
        nvarchar_2000 BasicFeatures
        int MaxBranches "optional"
        nvarchar_2000 ProtectedSyncKey
        datetime ActivatedAt
        datetime RefreshedAt
    }
    SyncCursor {
        nvarchar_100 Entity PK
        datetime SinceUtc
    }
```

## 7. Master database

Clubs, plans, features, branches and keys. Super-admin sign-in tables are local only and not drawn.

```mermaid
erDiagram
    BranchDirectory {
        guid BranchId PK
        guid CompanyId FK
        guid CompanyDatabaseId FK
        nvarchar_200 BranchName
        nvarchar_500 Address "optional"
        bool IsMainBranch
        bool IsActive
    }
    BranchRequest {
        guid RequestId PK
        guid CompanyId FK
        guid RequestedByBranchId "plain id, checked in services"
        nvarchar_150 RequestedBy
        datetime RequestedAt
        nvarchar_150 BranchName
        nvarchar_300 Address "optional"
        nvarchar_50 ContactNumber "optional"
        nvarchar_1000 Reason
        nvarchar_20 Status
        datetime DecidedAt "optional"
        nvarchar_200 DecidedBy "optional"
        nvarchar_1000 DecisionNote "optional"
        guid CreatedBranchId "optional, plain id, checked in services"
    }
    Company {
        guid CompanyId PK
        nvarchar_50 CompanyCode
        nvarchar_200 CompanyName
        nvarchar_200 ContactEmail
        bool IsActive
    }
    CompanyDatabase {
        guid CompanyDatabaseId PK
        guid CompanyId FK
        nvarchar_200 ServerName
        nvarchar_200 DatabaseName
        nvarchar_100 CredentialKey
        bool IsActive
    }
    CompanySubscription {
        guid SubscriptionId PK
        guid CompanyId FK
        nvarchar_20 Tier
        decimal MonthlyPrice
        date StartDate
        date EndDate "optional"
        bool IsActive
    }
    CompanySyncCredential {
        guid CredentialId PK
        guid CompanyId FK
        guid BranchId FK
        nvarchar_128 ApiKeyHash
        nvarchar_10 KeyHint
        datetime IssuedAt
        datetime RevokedAt "optional"
        bool IsActive
    }
    Feature {
        guid FeatureId PK
        nvarchar_50 Code
        nvarchar_100 Module
        nvarchar_100 Name
        nvarchar_500 Description "optional"
        bool MainOnly
        int SortOrder
    }
    SystemLog {
        guid LogId PK
        guid CompanyId FK "optional"
        guid BranchId "optional, plain id, checked in services"
        nvarchar_100 LogType
        nvarchar_50 Status
        nvarchar_1000 Details "optional"
        datetime Timestamp
    }
    TierDefinition {
        guid TierDefinitionId PK
        nvarchar_20 Tier
        nvarchar_100 DisplayName
        decimal MonthlyPrice
        int MaxBranches "optional"
        nvarchar_1000 Description "optional"
        int SortOrder
    }
    TierFeature {
        guid TierFeatureId PK
        guid TierDefinitionId FK
        guid FeatureId FK
        bool IsEnabled
    }
    CompanyDatabase ||--o{ BranchDirectory : "CompanyDatabaseId"
    Company ||--o{ BranchDirectory : "CompanyId"
    Company ||--o{ BranchRequest : "CompanyId"
    Company ||--o{ CompanyDatabase : "CompanyId"
    Company ||--o{ CompanySubscription : "CompanyId"
    BranchDirectory ||--o{ CompanySyncCredential : "BranchId"
    Company ||--o{ CompanySyncCredential : "CompanyId"
    Company |o--o{ SystemLog : "CompanyId"
    Feature ||--o{ TierFeature : "FeatureId"
    TierDefinition ||--o{ TierFeature : "TierDefinitionId"
```

## 8. Unique rules

These are enforced by the database itself:

- **Athlete**: QrToken (where QrToken IS NOT NULL)
- **BranchLicense**: BranchId
- **CampaignTarget**: CampaignId + RecipientType + RecipientId (where IsDeleted = 0)
- **EmailLog**: TemplateType + RecipientType + RecipientId + SourceKey (where SourceKey IS NOT NULL)
- **Lead**: ConvertedAthleteId (where ConvertedAthleteId IS NOT NULL)
- **Payment**: ChargeId (where IsVoided = 0 AND IsDeleted = 0)
- **PromotionTestParticipant**: FeeChargeId (where FeeChargeId IS NOT NULL AND IsDeleted = 0)
- **PromotionTestParticipant**: PromotionTestId + AthleteId (where IsDeleted = 0)
- **Refund**: PaymentId (where IsDeleted = 0)
- **RetentionFlag**: AthleteId (where Status IN ('Open','ActionTaken') AND IsDeleted = 0)
- **TournamentRoster**: FeeChargeId (where FeeChargeId IS NOT NULL AND IsDeleted = 0)
- **TournamentRoster**: TournamentId + AthleteId (where IsDeleted = 0)
- **AgeCategory**: Name
- **BeltRank**: Name
- **BeltRank**: SortOrder
- **Branch**: BranchName
- **Branch**: IsMainBranch (where IsMainBranch = 1)
- **ChargeFee**: ChargeType
- **EmailTemplateConfig**: TemplateType
- **InquiryReasonType**: Name
- **MembershipPlan**: Name
- **Promo**: Name
- **User**: Email
- **WeightCategory**: Name + Gender

Master:

- **BranchDirectory**: CompanyId (where IsMainBranch = 1)
- **BranchDirectory**: CompanyId + BranchName
- **Company**: CompanyCode
- **CompanyDatabase**: ServerName + DatabaseName
- **CompanySubscription**: CompanyId (where IsActive = 1 AND IsDeleted = 0)
- **CompanySyncCredential**: ApiKeyHash
- **Feature**: Code
- **TierDefinition**: Tier
- **TierFeature**: TierDefinitionId + FeatureId
