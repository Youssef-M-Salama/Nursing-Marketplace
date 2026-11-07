# Nursing Marketplace — Database Schema (grows phase by phase)

*Target: ASP.NET Core 10 + EF Core 10 + ASP.NET Identity. Relational database; PostgreSQL is used for local development and Npgsql generates the migrations. The production provider remains an open decision, so EF model configuration stays provider-neutral.*

**How this file is organized:** one section per implementation phase. Each section tells you **what tables this phase adds**, **which relationships it adds**, and **what it changes in older tables** (rarely). Each phase is delivered with one or more EF Core migrations. The matching diagram for each phase is in `erd.md` — the diagram of Phase N is the diagram of Phase N−1 plus what is listed in Phase N here.

## Growth at a Glance

| Phase | Name | Migration | New domain tables | Total domain tables |
|---|---|---|---|---|
| 1 | Foundation & Authentication | `InitialCreate` → `Phase01_Reliability` | Users, RefreshTokens, OtpCodes, AuditLogs | 4 |
| 2 | Reference Data & Admin Basics | `Phase02_Reference` | Governorates, Cities, Specialties, Services, ServiceSpecialties | 9 |
| 3 | Nurse Profile & Verification | `Phase03_NurseProfile` | Files, NurseProfiles, NurseDocuments, NurseServices, NurseServiceAreas, NurseRates, NurseAvailability | 16 |
| 4 | Patient Profiles | `Phase04_Patients` | PatientProfiles, PatientDocuments | 18 |
| 5 | Care Requests & Discovery | `Phase05_Requests` | CareRequests, RequestDocuments, PlatformSettings | 21 |
| 6 | Subscriptions & Offer Quotas | `Phase06_Subscriptions` | SubscriptionPlans, NurseSubscriptions, OfferUsage | 24 |
| 7 | Offers | `Phase07_Offers` | Offers | 25 |
| 8 | Accept Offer & Bookings | `Phase08_Bookings` | Bookings | 26 |
| 9 | Chat & Notifications | `Phase09_Chat` | ChatMessages, Notifications | 28 |
| 10 | Payments | `Phase10_Payments` | Payments, PaymentEvents, Refunds, Settlements | 32 |
| 11 | Reviews, Complaints & Admin Reports | `Phase11_ReviewsComplaints` | Reviews, ReviewReports, Complaints, ComplaintComments | 36 |

> Counts list domain tables only. Phase 1 also creates the ASP.NET Identity framework tables (`AspNetRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens`); `Users` is the Identity user table. Later phase totals omit those framework tables.

## Conventions (apply to every table)

| Rule | Detail |
|---|---|
| Primary key | Domain/application entities use `Id` as `Guid` generated in code with `Guid.CreateVersion7()` (sortable). ASP.NET Identity roles use Identity-generated `Guid` keys. Lookup tables (Governorates, Cities, Specialties, Services, SubscriptionPlans) use `int` identity. |
| Dates | All `DateTime` values stored in **UTC**. Shown in `Africa/Cairo` by the client. |
| Money | `decimal(12,2)`, currency always `EGP`. Never `float`/`double`. |
| Enums | Stored as **string** (EF `HasConversion<string>()`) so data is readable. See the Enum Reference at the end. |
| Common columns | Every table has `CreatedAt`. Mutable tables also have `UpdatedAt`; in Phase 1 `Users.UpdatedAt` is nullable and set by `ApplicationDbContext.SaveChanges` (no DB default). |
| Concurrency | Tables marked **(RV)** have a `RowVersion` concurrency token. |
| Deletes | No hard deletes for business data. Use `IsActive` / `IsArchived` / status. |
| Naming | Plural PascalCase tables. FK columns named `<Entity>Id`. |
| Changing old tables | Never edit a migration that has been applied. Add a **new** migration (add column / add FK / corrective change). Phase 1 includes one documented corrective migration, `Phase01_Reliability`. |
| Roles | Stored by ASP.NET Identity in `AspNetRoles` / `AspNetUserRoles`, not as a `Users.Role` column. The app assigns exactly one of `Client`, `Nurse`, `Admin` per user. |
| Email | Optional. `NormalizedEmail` has a unique filtered index (`IS NOT NULL`); uniqueness is also checked in the service before creating/updating a user. |

---

## Phase 1 — Foundation & Authentication

*Who the users are, and how they log in safely.*

**Migrations:** `20261104233229_InitialCreate` (base schema) · `20261107014029_Phase01_Reliability` (corrective: string `OtpPurpose`, `AuditLogs.Details` text, removed `Users.UpdatedAt` DB default, `AuditLogs` lookup index)

**Domain tables:** 4 · **Identity framework tables:** 6 additional (`AspNetRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens`). `Users` is the Identity user table.

**🆕 Relationships added in this phase**

- RefreshTokens.UserId → Users
- OtpCodes.UserId → Users
- AuditLogs.ActorUserId → Users

### Users (ASP.NET Identity user table)

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK. UUIDv7 assigned by app for new users |
| UserName / NormalizedUserName | string(256) | | Identity login name; set to the E.164 phone number |
| Email / NormalizedEmail | string(256) | ✔ | Optional. Unique filtered index when not null |
| EmailConfirmed | bool | | Exposed as `isEmailVerified` |
| PasswordHash | string | | ASP.NET Identity password hash |
| SecurityStamp / ConcurrencyStamp | string | | Identity-managed |
| PhoneNumber | string(20) | | Unique. E.164 (`+20...`) |
| PhoneNumberConfirmed | bool | | Exposed as `isPhoneVerified`; required before login |
| TwoFactorEnabled | bool | | Identity-managed (unused in Phase 1) |
| LockoutEnd | datetimeoffset | ✔ | Identity-managed |
| LockoutEnabled | bool | | `true` for new users |
| AccessFailedCount | int | | Failed-password counter used for lockout |
| FullName | string(150) | | |
| PreferredLanguage | string(5) | | `ar` (default) or `en` |
| IsActive | bool | | Default `true`. `false` = cannot log in |
| CreatedAt | datetime | | DB default `CURRENT_TIMESTAMP` |
| UpdatedAt | datetime | ✔ | Set by app on update; no DB default |

**Role:** no role column. The app assigns one Identity role (`Client`, `Nurse`, `Admin`) via `AspNetUserRoles`.

### RefreshTokens
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| UserId | Guid | | FK → Users |
| TokenHash | string(200) | | Store the hash only, never the token |
| ExpiresAt | datetime | | |
| RevokedAt | datetime | ✔ | |
| ReplacedByTokenId | Guid | ✔ | Rotation chain |
| CreatedAt | datetime | | DB default `CURRENT_TIMESTAMP` |

**Indexes:** unique `TokenHash`; index `UserId`; self-FK `ReplacedByTokenId` with `Restrict` delete behavior.

### OtpCodes
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| UserId | Guid | | FK → Users |
| Purpose | string(30) | | `VerifyPhone`, `VerifyEmail`, `ResetPassword` (stored as string by EF conversion) |
| CodeHash | string(200) | | HMAC-SHA256 with `Otp:HashKey` (falls back to `Jwt:Key`) |
| ExpiresAt | datetime | | 5 minutes by default |
| UsedAt | datetime | ✔ | |
| Attempts | int | | Default 0; max 5 then code is dead |
| CreatedAt | datetime | | DB default `CURRENT_TIMESTAMP` |

**Indexes:** `(UserId, Purpose, ExpiresAt)`.

### AuditLogs
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| ActorUserId | Guid | ✔ | FK → Users (`SetNull`; null = system) |
| Action | string(100) | | e.g. `Auth.LoggedIn`, `Admin.Created` |
| EntityType | string(100) | | |
| EntityId | Guid | ✔ | |
| Details | text | ✔ | JSON string (not `jsonb`). No sensitive data |
| IpAddress | string(45) | ✔ | |
| CreatedAt | datetime | | Insert-only table |

**Indexes:** `ActorUserId`, `CreatedAt`, `(EntityType, EntityId)`.

### Identity framework tables

| Table | Purpose |
|---|---|
| `AspNetRoles` | Role definitions (`Client`, `Nurse`, `Admin`) |
| `AspNetUserRoles` | User ↔ role links (app assigns one role per user) |
| `AspNetUserClaims` / `AspNetRoleClaims` | Identity claims (unused in Phase 1) |
| `AspNetUserLogins` | External logins (unused in Phase 1) |
| `AspNetUserTokens` | Identity tokens (unused in Phase 1) |

---

## Phase 2 — Reference Data & Admin Basics

*Lookup lists managed by Admin. Everything later points to these.*

**Migration:** `Phase02_Reference` · **New tables:** 5

**🆕 Relationships added in this phase**

- Cities.GovernorateId → Governorates
- ServiceSpecialties.ServiceId → Services
- ServiceSpecialties.SpecialtyId → Specialties

### Governorates
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int | | PK (identity) |
| NameAr / NameEn | string(100) | | |
| IsActive | bool | | Launch area by area |

### Cities
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int | | PK (identity) |
| GovernorateId | int | | FK → Governorates |
| NameAr / NameEn | string(100) | | |
| IsActive | bool | | |

### Specialties
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int | | PK (identity) |
| NameAr / NameEn | string(100) | | |
| Description | string(500) | ✔ | |
| IsActive | bool | | |

### Services
Specific services (injections, wound dressing, elderly care, ...).

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int | | PK (identity) |
| NameAr / NameEn | string(100) | | |
| IsActive | bool | | |

### ServiceSpecialties
| Column | Type | Notes |
|---|---|---|
| ServiceId | int | PK part, FK → Services |
| SpecialtyId | int | PK part, FK → Specialties |

> **Service type** (`HourlyVisit`, `LongShift`, `LiveIn`) is a fixed enum in code, not a table.
> **Pricing unit** (`Hour`, `Visit`, `Shift`, `Day`, `Month`) is also an enum.

> **Service type** (`HourlyVisit`, `LongShift`, `LiveIn`) and **pricing unit** (`Hour`, `Visit`, `Shift`, `Day`, `Month`) are fixed enums in code, not tables.

---

## Phase 3 — Nurse Profile & Verification

*Everything about a nurse. `Files` is created here because it is first needed for nurse documents (later phases reuse it).*

**Migration:** `Phase03_NurseProfile` · **New tables:** 7

**🆕 Relationships added in this phase**

- Files.OwnerUserId → Users
- NurseProfiles.UserId → Users (1:1)
- NurseProfiles.SpecialtyId → Specialties
- NurseProfiles.GovernorateId → Governorates
- NurseProfiles.ProfilePictureFileId → Files
- NurseProfiles.ReviewedByUserId → Users
- NurseDocuments.NurseProfileId → NurseProfiles
- NurseDocuments.FileId → Files
- NurseServices → NurseProfiles, Services
- NurseServiceAreas → NurseProfiles, Cities
- NurseRates.NurseProfileId → NurseProfiles
- NurseAvailability.NurseProfileId → NurseProfiles

### Files
Metadata for every uploaded file (the file itself lives in private storage).

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| OwnerUserId | Guid | | FK → Users |
| Purpose | enum | | `ProfilePicture`, `NurseDocument`, `MedicalDocument`, `RequestDocument`, `ChatAttachment` |
| FileName | string(260) | | Original name |
| ContentType | string(100) | | |
| SizeBytes | long | | |
| StorageKey | string(500) | | Path/key in storage (disk or S3) |
| CreatedAt | datetime | | |

### NurseProfiles
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| UserId | Guid | | FK → Users. **Unique** (one profile per nurse) |
| Gender | enum | | `Male`, `Female` |
| BirthDate | date | ✔ | |
| ProfilePictureFileId | Guid | ✔ | FK → Files |
| Education | string(500) | ✔ | |
| SpecialtyId | int | | FK → Specialties |
| ExperienceYears | int | | |
| Bio | string(2000) | ✔ | |
| GovernorateId | int | | FK → Governorates |
| Status | enum | | `Draft`, `Pending`, `UnderReview`, `Approved`, `Rejected`, `Suspended` |
| RejectionReason | string(1000) | ✔ | |
| SuspensionReason | string(1000) | ✔ | |
| SubmittedAt | datetime | ✔ | |
| ReviewedByUserId | Guid | ✔ | FK → Users (Admin) |
| ReviewedAt | datetime | ✔ | |
| AverageRating | decimal(3,2) | | Default 0. Updated by reviews (Phase 11) |
| RatingCount | int | | Default 0 |
| CreatedAt / UpdatedAt | datetime | | |

> `Draft` = profile created but not submitted. The requirement flow starts at `Pending` after the nurse submits.

### NurseDocuments
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| NurseProfileId | Guid | | FK → NurseProfiles |
| Type | enum | | `License`, `SyndicateCard`, `Certificate`, `Education`, `NationalId`, `Other` |
| Title | string(200) | ✔ | |
| FileId | Guid | | FK → Files |
| IssueDate / ExpiryDate | date | ✔ | |
| CreatedAt | datetime | | |

### NurseServices
| Column | Type | Notes |
|---|---|---|
| NurseProfileId | Guid | PK part, FK |
| ServiceId | int | PK part, FK → Services |

### NurseServiceAreas
| Column | Type | Notes |
|---|---|---|
| NurseProfileId | Guid | PK part, FK |
| CityId | int | PK part, FK → Cities |

### NurseRates
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| NurseProfileId | Guid | | FK |
| ServiceType | enum | | `HourlyVisit`, `LongShift`, `LiveIn` |
| PricingUnit | enum | | `Hour`, `Visit`, `Shift`, `Day`, `Month` |
| Price | decimal(12,2) | | |
| | | | Unique (NurseProfileId, ServiceType, PricingUnit) |

### NurseAvailability
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| NurseProfileId | Guid | | FK |
| DayOfWeek | int | | 0–6 |
| StartTime / EndTime | time | | EndTime > StartTime |

---

## Phase 4 — Patient Profiles

*The people a Client requests care for (self or others). Gender lives here and drives the matching rule.*

**Migration:** `Phase04_Patients` · **New tables:** 2

**🆕 Relationships added in this phase**

- PatientProfiles.ClientUserId → Users
- PatientDocuments.PatientProfileId → PatientProfiles
- PatientDocuments.FileId → Files

### PatientProfiles
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| ClientUserId | Guid | | FK → Users (the account owner) |
| FullName | string(150) | | |
| Gender | enum | | `Male`, `Female`. **Required.** Used for matching |
| BirthDate | date | ✔ | |
| Relation | enum | | `Self`, `Parent`, `Spouse`, `Child`, `Relative`, `Other` |
| CareNotes | string(2000) | ✔ | Encrypted at rest |
| ConsentGiven | bool | | Must be true |
| ConsentAt | datetime | | |
| IsArchived | bool | | |
| CreatedAt / UpdatedAt | datetime | | |

### PatientDocuments
| Column | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| PatientProfileId | Guid | FK |
| FileId | Guid | FK → Files |
| Title | string(200) | nullable |
| CreatedAt | datetime | |

---

## Phase 5 — Care Requests & Discovery

*Published requests. `PlatformSettings` starts here (request expiry) and grows in later phases.*

**Migration:** `Phase05_Requests` · **New tables:** 3

**🆕 Relationships added in this phase**

- CareRequests.ClientUserId → Users
- CareRequests.PatientProfileId → PatientProfiles
- CareRequests.SpecialtyId → Specialties
- CareRequests.ServiceId → Services
- CareRequests.GovernorateId → Governorates
- CareRequests.CityId → Cities
- RequestDocuments.RequestId → CareRequests
- RequestDocuments.FileId → Files

> `PlatformSettings` seed keys are added phase by phase — see the table under that section.

### CareRequests  (RV)
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| ClientUserId | Guid | | FK → Users |
| PatientProfileId | Guid | | FK → PatientProfiles |
| PatientGender | enum | | **Copied from the patient** at creation. Used for all matching |
| ServiceType | enum | | |
| SpecialtyId | int | | FK |
| ServiceId | int | ✔ | FK → Services |
| RequiredQualifications | string(1000) | ✔ | |
| GovernorateId | int | | FK |
| CityId | int | | FK |
| AddressLine | string(500) | | Hidden from nurses until booking |
| Latitude / Longitude | decimal(9,6) | ✔ | |
| StartAt | datetime | | |
| EndAt | datetime | | EndAt > StartAt |
| ScheduleNotes | string(1000) | ✔ | e.g. "every day 8pm–8am" |
| Budget | decimal(12,2) | ✔ | |
| Instructions | string(2000) | ✔ | |
| Status | enum | | `Open`, `Booked`, `Expired`, `Cancelled` |
| ExpiresAt | datetime | | |
| CreatedAt / UpdatedAt | datetime | | |

### RequestDocuments
| Column | Type | Notes |
|---|---|---|
| RequestId | Guid | PK part, FK |
| FileId | Guid | PK part, FK → Files |

### PlatformSettings
Key/value configuration changed by Admin without code changes.

| Column | Type | Notes |
|---|---|---|
| Key | string(100) | PK |
| Value | string(500) | |
| UpdatedAt | datetime | |

**Seed keys (each phase adds its own):**

| Key | Default | Added in phase |
|---|---|---|
| `Request.ExpiryHoursBeforeStart` | `2` | 5 |
| `Quota.TimeZone` | `Africa/Cairo` | 6 |
| `Quota.RefundOnWithdraw` | `false` | 6 |
| `Booking.AutoConfirmHours` | `24` | 8 |
| `Booking.FreeCancelHours` | `24` | 8 |
| `Chat.ReadOnlyAfterDays` | `7` | 9 |
| `Commission.Percent` | `0` | 10 |

---

## Phase 6 — Subscriptions & Offer Quotas

*Admin-configurable plans and the usage counter that limits offers.*

**Migration:** `Phase06_Subscriptions` · **New tables:** 3

**🆕 Relationships added in this phase**

- NurseSubscriptions.NurseProfileId → NurseProfiles
- NurseSubscriptions.PlanId → SubscriptionPlans
- OfferUsage.NurseSubscriptionId → NurseSubscriptions
- OfferUsage.NurseProfileId → NurseProfiles

### SubscriptionPlans
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | int | | PK (identity) |
| Name | string(100) | | |
| Price | decimal(12,2) | | 0 for Free |
| DurationDays | int | ✔ | Null = no expiry (Free) |
| OfferQuota | int | ✔ | Null if unlimited |
| IsUnlimited | bool | | |
| QuotaPeriod | enum | | `Daily` or `PerSubscription` |
| IsFree | bool | | Exactly one plan is the default Free plan |
| IsActive | bool | | Available to subscribe |
| CreatedAt / UpdatedAt | datetime | | |

### NurseSubscriptions  (RV)
Snapshot columns keep the terms the nurse bought, even if the plan changes later.

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| NurseProfileId | Guid | | FK |
| PlanId | int | | FK → SubscriptionPlans |
| PlanName | string(100) | | Snapshot |
| Price | decimal(12,2) | | Snapshot |
| OfferQuota | int | ✔ | Snapshot |
| IsUnlimited | bool | | Snapshot |
| QuotaPeriod | enum | | Snapshot |
| StartsAt | datetime | | |
| EndsAt | datetime | ✔ | |
| Status | enum | | `PendingPayment`, `Active`, `Expired`, `Cancelled` |
| GrantedByUserId | Guid | ✔ | Admin who granted it manually |
| CreatedAt | datetime | | |

### OfferUsage
One row per offer submitted. Quota is calculated by counting rows.

| Column | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| NurseSubscriptionId | Guid | FK |
| NurseProfileId | Guid | FK |
| OfferId | Guid | FK → Offers — **the FK constraint is added in Phase 7** (table `Offers` does not exist yet in Phase 6) |
| PeriodKey | string(10) | `yyyy-MM-dd` (Cairo date) for Daily; `sub` for PerSubscription |
| UsedAt | datetime | |

---

## Phase 7 — Offers

*Nurse offers on requests.*

**Migration:** `Phase07_Offers` · **New tables:** 1

**🆕 Relationships added in this phase**

- Offers.CareRequestId → CareRequests
- Offers.NurseProfileId → NurseProfiles
- **OfferUsage.OfferId → Offers** (added now)

**✏️ Changes to existing tables**

- `OfferUsage`: add the foreign key on `OfferId` → `Offers` (column already existed since Phase 6).

### Offers  (RV)
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| CareRequestId | Guid | | FK |
| NurseProfileId | Guid | | FK |
| Price | decimal(12,2) | | |
| PricingUnit | enum | | |
| AvailabilityNote | string(500) | ✔ | |
| Intro | string(1000) | ✔ | |
| Notes | string(1000) | ✔ | |
| Status | enum | | `Active`, `Accepted`, `Rejected`, `Withdrawn`, `Closed`, `Expired` |
| CreatedAt / UpdatedAt | datetime | | |

---

## Phase 8 — Accept Offer & Bookings

*An accepted offer becomes a booking. This is the MVP point.*

**Migration:** `Phase08_Bookings` · **New tables:** 1

**🆕 Relationships added in this phase**

- Bookings.CareRequestId → CareRequests (1:1)
- Bookings.OfferId → Offers (1:1)
- Bookings.ClientUserId → Users
- Bookings.NurseProfileId → NurseProfiles
- Bookings.PatientProfileId → PatientProfiles
- Bookings.CityId → Cities
- Bookings.CancelledByUserId → Users

### Bookings  (RV)
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| CareRequestId | Guid | | FK. **Unique** (one booking per request) |
| OfferId | Guid | | FK. **Unique** |
| ClientUserId | Guid | | FK → Users |
| NurseProfileId | Guid | | FK |
| PatientProfileId | Guid | | FK |
| ServiceType | enum | | |
| Price | decimal(12,2) | | Copied from the offer |
| PricingUnit | enum | | |
| StartAt / EndAt | datetime | | |
| AddressLine | string(500) | | Copied from request |
| CityId | int | | FK |
| Status | enum | | `Confirmed`, `InProgress`, `Completed`, `Cancelled` |
| StartedAt | datetime | ✔ | |
| ClientConfirmedAt | datetime | ✔ | |
| NurseConfirmedAt | datetime | ✔ | |
| CompletedAt | datetime | ✔ | |
| CancelledByUserId | Guid | ✔ | FK → Users |
| CancelReason | string(1000) | ✔ | |
| CancelledAt | datetime | ✔ | |
| IsFlaggedForReview | bool | | True when nurse is suspended |
| CreatedAt / UpdatedAt | datetime | | |

---

## Phase 9 — Chat & Notifications

*Chat belongs to a booking. Notifications belong to a user.*

**Migration:** `Phase09_Chat` · **New tables:** 2

**🆕 Relationships added in this phase**

- ChatMessages.BookingId → Bookings
- ChatMessages.SenderUserId → Users
- ChatMessages.FileId → Files
- Notifications.UserId → Users

### ChatMessages
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| BookingId | Guid | | FK. One chat per booking |
| SenderUserId | Guid | | FK |
| Body | string(2000) | ✔ | Null if file only |
| FileId | Guid | ✔ | FK → Files |
| SentAt | datetime | | |
| ReadAt | datetime | ✔ | Set when the other side reads it |

### Notifications
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| UserId | Guid | | FK |
| Type | string(50) | | e.g. `OfferReceived` |
| TitleAr / TitleEn | string(200) | | |
| BodyAr / BodyEn | string(1000) | | |
| DataJson | text | ✔ | Ids for deep-linking |
| IsRead | bool | | |
| CreatedAt | datetime | | |

---

## Phase 10 — Payments

*Money in (payments), money back (refunds), money out to nurses (settlements).*

**Migration:** `Phase10_Payments` · **New tables:** 4

**🆕 Relationships added in this phase**

- Payments.BookingId → Bookings
- Payments.NurseSubscriptionId → NurseSubscriptions
- Payments.PayerUserId → Users
- PaymentEvents.PaymentId → Payments
- Refunds.PaymentId → Payments
- Refunds.CreatedByUserId → Users
- Settlements.BookingId → Bookings (1:1)
- Settlements.NurseProfileId → NurseProfiles

### Payments  (RV)
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| Purpose | enum | | `Booking`, `Subscription` |
| BookingId | Guid | ✔ | FK |
| NurseSubscriptionId | Guid | ✔ | FK |
| PayerUserId | Guid | | FK |
| Amount | decimal(12,2) | | |
| Currency | string(3) | | `EGP` |
| Provider | string(50) | | |
| ProviderReference | string(200) | ✔ | Unique per provider |
| Status | enum | | `Pending`, `Paid`, `Failed`, `Refunded`, `PartiallyRefunded` |
| PaidAt | datetime | ✔ | |
| CreatedAt / UpdatedAt | datetime | | |

> Check: exactly one of `BookingId` / `NurseSubscriptionId` is set, matching `Purpose`.

### PaymentEvents
Every webhook received. Used for idempotency and debugging.

| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| Provider | string(50) | | |
| ProviderEventId | string(200) | | **Unique** with Provider |
| PaymentId | Guid | ✔ | FK |
| Payload | text | | Raw body (no card data) |
| ProcessedAt | datetime | ✔ | |
| CreatedAt | datetime | | |

### Refunds
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| PaymentId | Guid | | FK |
| Amount | decimal(12,2) | | |
| Reason | string(500) | | |
| Status | enum | | `Pending`, `Completed`, `Failed` |
| ProviderReference | string(200) | ✔ | |
| CreatedByUserId | Guid | ✔ | Admin or null for automatic |
| CreatedAt | datetime | | |

### Settlements
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| BookingId | Guid | | FK. **Unique** |
| NurseProfileId | Guid | | FK |
| GrossAmount | decimal(12,2) | | |
| CommissionPercent | decimal(5,2) | | From PlatformSettings at that time |
| CommissionAmount | decimal(12,2) | | |
| NetAmount | decimal(12,2) | | Owed to nurse |
| Status | enum | | `Pending`, `Paid` |
| PaidAt | datetime | ✔ | |
| PayoutReference | string(200) | ✔ | |
| CreatedAt | datetime | | |

---

## Phase 11 — Reviews, Complaints & Admin Reports

*Trust and moderation. After this phase the model is complete. (`NurseProfiles.AverageRating` and `RatingCount` already exist from Phase 3 and start being updated now.)*

**Migration:** `Phase11_ReviewsComplaints` · **New tables:** 4

**🆕 Relationships added in this phase**

- Reviews.BookingId → Bookings
- Reviews.ReviewerUserId / RevieweeUserId → Users
- ReviewReports.ReviewId → Reviews
- ReviewReports.ReporterUserId → Users
- Complaints.BookingId → Bookings
- Complaints.FiledByUserId / AgainstUserId / AssignedAdminId → Users
- ComplaintComments.ComplaintId → Complaints
- ComplaintComments.AuthorUserId → Users

### Reviews
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| BookingId | Guid | | FK |
| Direction | enum | | `ClientToNurse`, `NurseToClient` |
| ReviewerUserId | Guid | | FK |
| RevieweeUserId | Guid | | FK |
| Rating | int | | 1–5 |
| Comment | string(1000) | ✔ | |
| IsHidden | bool | | Hidden by Admin |
| CreatedAt | datetime | | |
| | | | Unique (BookingId, Direction) |

### ReviewReports
| Column | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| ReviewId | Guid | FK |
| ReporterUserId | Guid | FK |
| Reason | string(500) | |
| Status | enum | `Open`, `Dismissed`, `ActionTaken` |
| CreatedAt | datetime | |

### Complaints
| Column | Type | Null | Notes |
|---|---|---|---|
| Id | Guid | | PK |
| BookingId | Guid | | FK |
| FiledByUserId | Guid | | FK |
| AgainstUserId | Guid | | FK |
| Type | enum | | `Behavior`, `Safety`, `Payment`, `NoShow`, `Other` |
| Description | string(2000) | | |
| Status | enum | | `Open`, `InProgress`, `Resolved`, `Closed` |
| AssignedAdminId | Guid | ✔ | FK |
| Resolution | string(2000) | ✔ | |
| CreatedAt / ClosedAt | datetime | | |

### ComplaintComments
| Column | Type | Notes |
|---|---|---|
| Id | Guid | PK |
| ComplaintId | Guid | FK |
| AuthorUserId | Guid | FK |
| Body | string(2000) | |
| CreatedAt | datetime | |

---

## Constraints That Protect Business Rules

| Rule | How the database helps | Created in phase |
|---|---|---|
| Unique phone / email | Unique indexes on `Users` | 1 |
| One profile per nurse | Unique index on `NurseProfiles.UserId` | 3 |
| Unique nurse rate per service type + unit | Unique `NurseRates (NurseProfileId, ServiceType, PricingUnit)` | 3 |
| Valid dates | Check: `EndAt > StartAt` on `CareRequests` | 5 |
| One active offer per nurse per request | **Unique filtered index** `Offers (CareRequestId, NurseProfileId)` where `Status = 'Active'` | 7 |
| One booking per request / per offer | Unique indexes on `Bookings.CareRequestId` and `Bookings.OfferId` | 8 |
| Valid booking dates | Check: `EndAt > StartAt` on `Bookings` | 8 |
| No duplicate webhook processing | Unique `PaymentEvents (Provider, ProviderEventId)` | 10 |
| One settlement per booking | Unique index on `Settlements.BookingId` | 10 |
| Payment points to exactly one target | Check: exactly one of `BookingId` / `NurseSubscriptionId` is set | 10 |
| One review per direction per booking | Unique `Reviews (BookingId, Direction)` | 11 |
| Valid rating | Check: `Rating BETWEEN 1 AND 5` | 11 |
| Concurrent accept / quota | `RowVersion` on `CareRequests` (5), `NurseSubscriptions` (6), `Offers` (7), `Bookings` (8), `Payments` (10) | 5–10 |

## Recommended Indexes

| Table | Index | Used for | Phase |
|---|---|---|---|
| Users | Unique PhoneNumber; unique filtered NormalizedEmail | Login / registration uniqueness | 1 |
| RefreshTokens | Unique TokenHash; UserId | Refresh lookup / revocation | 1 |
| OtpCodes | (UserId, Purpose, ExpiresAt) | Active-code lookup | 1 |
| AuditLogs | ActorUserId; CreatedAt; (EntityType, EntityId) | Audit search | 1 |
| NurseProfiles | (Status, GovernorateId, SpecialtyId) | Admin review list | 3 |
| CareRequests | (Status, GovernorateId, CityId, StartAt) | Nurse discovery | 5 |
| CareRequests | (ClientUserId, Status) | Client request list | 5 |
| CareRequests | (PatientGender, SpecialtyId) | Gender-matched discovery | 5 |
| OfferUsage | (NurseProfileId, PeriodKey) | Quota count | 6 |
| Offers | (CareRequestId, Status) | Offer comparison | 7 |
| Offers | (NurseProfileId, Status) | Nurse offers list | 7 |
| Bookings | (NurseProfileId, StartAt, EndAt) | Overlap check | 8 |
| Bookings | (ClientUserId, Status) | Client bookings | 8 |
| ChatMessages | (BookingId, SentAt) | Chat history | 9 |
| Notifications | (UserId, IsRead, CreatedAt) | Unread count | 9 |

## Enum Reference

| Enum | Values | Phase |
|---|---|---|
| Roles (`AppRoles` constants) | `Client`, `Nurse`, `Admin` (stored in Identity tables) | 1 |
| OtpPurpose | `VerifyPhone`, `VerifyEmail`, `ResetPassword` (stored as string) | 1 |
| FilePurpose | `ProfilePicture`, `NurseDocument`, `MedicalDocument`, `RequestDocument`, `ChatAttachment` | 3 |
| Gender | `Male`, `Female` | 3 |
| NurseStatus | `Draft`, `Pending`, `UnderReview`, `Approved`, `Rejected`, `Suspended` | 3 |
| NurseDocumentType | `License`, `SyndicateCard`, `Certificate`, `Education`, `NationalId`, `Other` | 3 |
| ServiceType | `HourlyVisit`, `LongShift`, `LiveIn` | 2 (list) / 3 (used) |
| PricingUnit | `Hour`, `Visit`, `Shift`, `Day`, `Month` | 3 |
| PatientRelation | `Self`, `Parent`, `Spouse`, `Child`, `Relative`, `Other` | 4 |
| RequestStatus | `Open`, `Booked`, `Expired`, `Cancelled` | 5 |
| QuotaPeriod | `Daily`, `PerSubscription` | 6 |
| SubscriptionStatus | `PendingPayment`, `Active`, `Expired`, `Cancelled` | 6 |
| OfferStatus | `Active`, `Accepted`, `Rejected`, `Withdrawn`, `Closed`, `Expired` | 7 |
| BookingStatus | `Confirmed`, `InProgress`, `Completed`, `Cancelled` | 8 |
| PaymentPurpose | `Booking`, `Subscription` | 10 |
| PaymentStatus | `Pending`, `Paid`, `Failed`, `Refunded`, `PartiallyRefunded` | 10 |
| RefundStatus | `Pending`, `Completed`, `Failed` | 10 |
| SettlementStatus | `Pending`, `Paid` | 10 |
| ReviewDirection | `ClientToNurse`, `NurseToClient` | 11 |
| ReportStatus | `Open`, `Dismissed`, `ActionTaken` | 11 |
| ComplaintType | `Behavior`, `Safety`, `Payment`, `NoShow`, `Other` | 11 |
| ComplaintStatus | `Open`, `InProgress`, `Resolved`, `Closed` | 11 |
