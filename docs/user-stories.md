# Nursing Marketplace — User Stories & Implementation Plan (Backend)

*ASP.NET Core 10 · EF Core 10 · two-project architecture (Api + Business) plus a test project. One block = one implementation phase. Finish a block (all stories + tests) before starting the next. After Phase 11 the project is done.*

Related files: `database-schema.md` (tables per phase) · `erd.md` (diagrams per phase) · `project-overview.md` (product context)

---

## 0. Solution Structure (2 projects + tests)

```
NursingMarketplace.sln.slnx
├── NursingMarketplace.Api         ← Presentation: HTTP in / out, Identity/JWT setup, middleware, seed
├── NursingMarketplace.Business    ← Entities, DbContext, migrations, DTOs, services, rules
└── NursingMarketplace.Tests       ← xUnit unit tests (not part of the two tiers)
```

**Dependency direction:** `Api → Business`. Never the other way. There is no `Domain` project.

| Layer | Contains | Never contains |
|---|---|---|
| **Api** | Controllers, API middleware, `Program.cs`, Identity/JWT setup, rate limiting, Swagger, health checks, startup migration + seed | Business rules, direct `DbContext` queries |
| **Business** | Entities, enums, `ApplicationDbContext`, EF configuration, migrations, DTOs, services (+ interfaces), options, `BusinessException`, provider abstractions (SMS, notifications) | HTTP types (`HttpContext`, `IActionResult`, `StatusCodes`) |
| **Tests** | xUnit tests using SQLite in-memory and fakes for `IClock` / `ISmsSender` | Production behavior changes |

> ASP.NET Identity tables live in the same `ApplicationDbContext`. Business services use the DbContext directly (no repository layer). The model is configured provider-neutrally; development uses PostgreSQL and migrations are generated with Npgsql.

### Packages (current versions)

| Package | Project | Use |
|---|---|---|
| `Npgsql.EntityFrameworkCore.PostgreSQL` | Business | Development database provider |
| `Microsoft.EntityFrameworkCore.Design` | Api | Migrations tooling |
| `Microsoft.AspNetCore.Identity.EntityFrameworkCore` | Business | Identity user/role stores |
| `System.IdentityModel.Tokens.Jwt` | Business | Access-token creation |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | Api | JWT validation |
| `Microsoft.AspNetCore.OpenApi` + `Swashbuckle.AspNetCore` | Api | OpenAPI + Swagger UI |
| `xunit`, `Microsoft.NET.Test.Sdk`, `Microsoft.EntityFrameworkCore.Sqlite` | Tests | Unit tests |

Add a fourth project `NursingMarketplace.Tests` for tests (not part of the two tiers).

### Conventions used in every phase

| Topic | Rule |
|---|---|
| Routes | `/api/v1/...` · lowercase · kebab-case |
| Auth | `[Authorize(Roles = "...")]`. Roles: `Client`, `Nurse`, `Admin`. JWT in `Authorization: Bearer` |
| Success | `200/201` with the data. Lists return `{ items, page, pageSize, total }` |
| Pagination | `?page=1&pageSize=20`, max `pageSize` = 50 |
| Errors | RFC 7807 `ProblemDetails` + `code` (stable string) + `errors` (field → messages). Validation collects **all** field errors before returning one 400 response (no first-error short-circuit). Example: `{ "status":400, "code":"VALIDATION_ERROR", "errors":{"phone":["..."],"password":["..."]} }` |
| Business failure | Services throw `BusinessException(code, httpStatus)`. One global middleware turns it into the error shape. Field validation is aggregated in `ValidationCollector`. Auth challenges (401/403) and rate-limit rejections (429) use the same error shape |
| Language | `PreferredLanguage` (`ar`/`en`) is stored on the user. Localized response messages are not implemented yet; API messages are English. |
| Current user | `ICurrentUser` (Business interface, implemented in Api) gives `UserId`, `Role` |
| Time | Always `IClock.UtcNow` (never `DateTime.UtcNow` directly) so tests can control time |
| Transactions | Any operation that changes more than one table uses `await using var tx = await db.Database.BeginTransactionAsync()` |
| Audit | `IAuditService.LogAsync(actorUserId, action, entityType, entityId, details, ipAddress)` for every admin/verification/payment action |
| Tests | xUnit unit tests in `NursingMarketplace.Tests` (SQLite in-memory + fake clock/SMS). Endpoint-level integration tests are still a follow-up. |

### Per-phase "Done" = all of these
1. Every story's acceptance criteria pass in a test.
2. Migration created and applied.
3. Endpoints appear in OpenAPI.
4. Audit logging added where listed.

---

## Phase 1 — Foundation & Authentication

**Result:** Users can register, verify, log in, and are separated by role. The solution skeleton exists.
**Requirements:** FND-01..04, AUTH-01..08 · **ERD:** Phase 1 diagram in `erd.md`

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-1.1 | As a developer, I want a running API with config per environment and a health check. | `GET /health` → 200 in Dev/Staging/Prod. |
| US-1.2 | As a developer, I want one error format and automatic validation. | Bad input → 400 with `errors`. Business error → `code`. Unhandled → 500 without stack trace. |
| US-1.3 | As an Admin, I want sensitive actions logged. | `IAuditService` writes a row; no API can update/delete audit rows. |
| US-1.4 | As a new user, I want to register as Client or Nurse. | Duplicate phone/email → 409 `USER_EXISTS`. Role `Admin` is rejected. |
| US-1.5 | As a user, I want to verify my phone/email with a code. | Wrong/expired/used code → 400. Max attempts then code is dead. |
| US-1.6 | As a user, I want to log in and stay logged in. | Good login → access + refresh token (200). Bad → 401. 5 failures → 423 lockout for 15 min. Unverified → 403 `ACCOUNT_NOT_VERIFIED`. Deactivated → 403 `ACCOUNT_INACTIVE`. |
| US-1.7 | As a user, I want to log out and refresh my session. | Refresh rotates the token. Revoked token → 401. |
| US-1.8 | As a user, I want to recover my password. | Code works once, expires in 5 min. Reset revokes all refresh tokens. Forgot-password always returns 200 (no user leak). |
| US-1.9 | As a user, I want to see, edit, and deactivate my account. | Deactivated user can't log in. |
| US-1.10 | As an Admin, I want to create other Admins. | Only an Admin can call it. First Admin is created by seed from config. |

### Endpoints

| Method | Route | Auth | Story | Notes |
|---|---|---|---|---|
| GET | `/health` | Anonymous | 1.1 | Checks API + DB |
| POST | `/api/v1/auth/register` | Anonymous | 1.4 | Body: `role, fullName, phone, email?, password, preferredLanguage?` → 201 + phone OTP |
| POST | `/api/v1/auth/verify-otp` | Anonymous | 1.5 | Body: `phone, code, purpose` → 200 |
| POST | `/api/v1/auth/resend-otp` | Anonymous | 1.5 | Body: `phone, purpose` → 200 (also for unknown phone); 429 `OTP_COOLDOWN` inside cooldown |
| POST | `/api/v1/auth/login` | Anonymous | 1.6 | Body: `phoneOrEmail, password` |
| POST | `/api/v1/auth/refresh` | Anonymous | 1.7 | Body: `refreshToken` |
| POST | `/api/v1/auth/logout` | Any user | 1.7 | Bearer required. Revokes the given refresh token → 204 |
| POST | `/api/v1/auth/forgot-password` | Anonymous | 1.8 | Always returns 200 (no user leak) |
| POST | `/api/v1/auth/reset-password` | Anonymous | 1.8 | Body: `phone, code, newPassword` |
| GET | `/api/v1/account/me` | Any user | 1.9 | |
| PUT | `/api/v1/account/me` | Any user | 1.9 | `fullName` required; `email` optional (omit = unchanged, empty string = clear); `preferredLanguage` `ar`/`en` |
| DELETE | `/api/v1/account/me` | Any user | 1.9 | Deactivate (`IsActive=false`) |
| POST | `/api/v1/admin/admins` | Admin | 1.10 | Creates an Admin user |

### Database actions

| Action | Detail |
|---|---|
| Tables | `Users` (Identity), `RefreshTokens`, `OtpCodes`, `AuditLogs`, plus ASP.NET Identity framework tables (`AspNetRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, `AspNetUserTokens`) |
| Migration | `20261104233229_InitialCreate` then corrective `20261107014029_Phase01_Reliability` |
| Seed | First Admin from `InitialAdmin:*` config/secrets when `InitialAdmin:Enabled=true`; roles `Client`, `Nurse`, `Admin` are ensured |
| Indexes | Unique `Users.PhoneNumber`; unique filtered `Users.NormalizedEmail` (`IS NOT NULL`); unique `RefreshTokens.TokenHash`; `(UserId, Purpose, ExpiresAt)` on `OtpCodes`; `(EntityType, EntityId)` on `AuditLogs` |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business (data) | `ApplicationUser`, `RefreshToken`, `OtpCode`, `AuditLog` · `OtpPurpose` enum (stored as string) · `ApplicationDbContext` · EF configurations · `ApplicationDbContextFactory` · migrations |
| Business (services) | `IAuthService`/`AuthService` · `ITokenService` (JWT + refresh) · `IOtpService` · `ISmsSender` (dev: console) · `IAuditService` · `IAccountService` · `IAdminUserService` · `IClock`/`SystemClock` · `BusinessException` · `INotificationService` no-op · `JwtOptions`, `OtpOptions`, `SmsOptions` · `ValidationCollector` / `RequestValidator` (all-field aggregation) |
| Api | `AuthController`, `AccountController`, `AdminAdminsController` · `ExceptionHandlingMiddleware` (ProblemDetails) · JWT + Identity setup · `auth` rate-limit policy (30/min/IP) · `CurrentUser` · `DatabaseHealthCheck` · startup migration + `SeedAdmin` · Swagger/OpenAPI |

### Business rules
- Password: min 8 chars, hashed by ASP.NET Identity `UserManager` (no manual `PasswordHasher`).
- OTP: 6 digits, HMAC-SHA256 hashed, expires in 5 min, max 5 attempts, 60s resend cooldown.
- Email is optional. Unique when present (filtered unique index). Changing/adding email sends a `VerifyEmail` OTP; omitting `email` leaves it unchanged. Email supplied at registration stays unverified until the user requests a `VerifyEmail` code (delivered through the development SMS sender until a real email sender exists).
- Lockout: 5 failed passwords → 15-minute Identity lockout (`AccessFailedCount`, `LockoutEnd`).
- Access token 15 min; refresh token 30 days, stored hashed, rotated on use.
- Never log phone numbers, passwords, or tokens. OTPs are only logged by the development SMS sender when `Sms:LogMessages=true`.

### Tests (Done when)
Automated (`NursingMarketplace.Tests`): register → verify → login, duplicate phone/email, unverified login, lockout, refresh rotation/reuse, password reset + token revocation, account email update/verification, admin creation. Manual API smoke test also covers logout, deactivation, OTP cooldown/expiry, and Client → Admin route 403.

---

## Phase 2 — Reference Data & Admin Basics

**Result:** Governorates, specialties, and services exist and are managed by Admin. Admin can manage users.
**Requirements:** REF-01..05 · **ERD:** Phase 2 diagram in `erd.md` (= Phase 1 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-2.1 | As any user, I want to list governorates and cities. | Returns seeded Egypt data, active only. |
| US-2.2 | As any user, I want to list specialties, services, and service types. | Disabled items are hidden from public lists. |
| US-2.3 | As an Admin, I want to add/edit/disable specialties. | Disabled specialty can't be chosen on new profiles/requests. |
| US-2.4 | As an Admin, I want to manage services and link them to specialties. | A service has ≥ 1 specialty. |
| US-2.5 | As an Admin, I want to activate/deactivate governorates and cities. | Supports gradual launch by area. |
| US-2.6 | As an Admin, I want to search and manage users. | Deactivate blocks login on the next request and revokes refresh tokens. Audit logged. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| GET | `/api/v1/reference/governorates` | Anonymous | 2.1 |
| GET | `/api/v1/reference/governorates/{id}/cities` | Anonymous | 2.1 |
| GET | `/api/v1/reference/specialties` | Anonymous | 2.2 |
| GET | `/api/v1/reference/services?specialtyId=` | Anonymous | 2.2 |
| GET | `/api/v1/reference/service-types` | Anonymous | 2.2 (enum list) |
| POST | `/api/v1/admin/specialties` | Admin | 2.3 |
| PUT | `/api/v1/admin/specialties/{id}` | Admin | 2.3 |
| PATCH | `/api/v1/admin/specialties/{id}/active` | Admin | 2.3 (`{isActive}`) |
| POST / PUT | `/api/v1/admin/services` · `/{id}` | Admin | 2.4 (`specialtyIds[]`) |
| PATCH | `/api/v1/admin/services/{id}/active` | Admin | 2.4 |
| PATCH | `/api/v1/admin/governorates/{id}/active` · `/admin/cities/{id}/active` | Admin | 2.5 |
| GET | `/api/v1/admin/users?search=&role=&isActive=&page=` | Admin | 2.6 |
| GET | `/api/v1/admin/users/{id}` | Admin | 2.6 |
| POST | `/api/v1/admin/users/{id}/activate` · `/deactivate` | Admin | 2.6 |

### Database actions

| Action | Detail |
|---|---|
| Tables | `Governorates`, `Cities`, `Specialties`, `Services`, `ServiceSpecialties` |
| Migration | `Phase02_Reference` |
| Seed | 27 governorates + main cities (Arabic + English) · the 8 specialties · starter services (injection/cannula, wound dressing, post-operative care, elderly care, newborn care, post-ICU care) |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `Governorate`, `City`, `Specialty`, `Service`, `ServiceSpecialty`, `ServiceType` enum, `PricingUnit` enum · seed classes |
| Business | `IReferenceService` (read, cached with `IMemoryCache`) · `IAdminReferenceService` · `IAdminUserService` |
| Api | `ReferenceController` · `AdminReferenceController` · `AdminUsersController` · policy `RequireAdmin` applied to the whole `admin` route group |

### Business rules
- Public lists return only `IsActive = true`.
- Disabling never deletes; existing profiles/requests keep their old values.
- Admin cannot deactivate themselves.

### Tests (Done when)
Public lists return seed data · Client/Nurse get 403 on admin routes · disabled specialty absent from list · deactivated user is rejected at login · audit rows written.

---

## Phase 3 — Nurse Profile & Verification

**Result:** A nurse builds a full profile; Admin reviews and approves. Only approved nurses are active.
**Requirements:** NUR-01..09 · **ERD:** Phase 3 diagram in `erd.md` (= Phase 2 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-3.1 | As a Nurse, I want to create and edit my profile. | Saved fields returned correctly. Status starts as `Draft`. |
| US-3.2 | As a Nurse, I want to set my services, areas, rates, and weekly availability. | Rates unique per (service type, pricing unit). Availability end > start. |
| US-3.3 | As a Nurse, I want to upload my license and documents. | Allowed: pdf, jpg, png, max 10 MB. Private storage. Only owner and Admin can download. |
| US-3.4 | As a Nurse, I want to submit my profile for review. | Needs: gender, specialty, governorate, ≥ 1 license document. Status → `Pending`. |
| US-3.5 | As an Admin, I want to see nurses waiting for review. | Filter by status, paginated. |
| US-3.6 | As an Admin, I want to review documents and approve, reject (with reason), or suspend. | Only valid transitions. Audit logged. Nurse notified through `INotificationService`. |
| US-3.7 | As the platform, I want sensitive edits after approval to trigger a re-review. | Editing license/specialty/gender → status `UnderReview`; nurse is inactive until approved again. |
| US-3.8 | As a Client, I want to view a nurse's public profile. | No phone, email, or documents shown. Only `Approved` nurses visible. |
| US-3.9 | As the platform, I want only approved nurses to be active. | Any nurse-only marketplace endpoint returns 403 `NURSE_NOT_APPROVED` otherwise. |

### Status flow (enforce in one place: `NurseStatusMachine`)

```
Draft ──submit──► Pending ──start-review──► UnderReview ──approve──► Approved ──suspend──► Suspended
                                              │                         ▲                      │
                                              └──reject──► Rejected     └──── unsuspend ───────┘
Rejected ──edit + submit──► Pending
Approved ──sensitive edit──► UnderReview
```

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| POST | `/api/v1/nurse/profile` | Nurse | 3.1 create |
| GET | `/api/v1/nurse/profile` | Nurse | 3.1 |
| PUT | `/api/v1/nurse/profile` | Nurse | 3.1 |
| PUT | `/api/v1/nurse/profile/services` | Nurse | 3.2 (`serviceIds[]`) |
| PUT | `/api/v1/nurse/profile/areas` | Nurse | 3.2 (`cityIds[]`) |
| PUT | `/api/v1/nurse/profile/rates` | Nurse | 3.2 (list of rates) |
| PUT | `/api/v1/nurse/profile/availability` | Nurse | 3.2 (list of day/time) |
| POST | `/api/v1/files` | Any user | 3.3 (multipart: `file`, `purpose`) → `fileId` |
| GET | `/api/v1/files/{id}` | Owner / authorized / Admin | 3.3 (stream or signed URL) |
| POST | `/api/v1/nurse/profile/documents` | Nurse | 3.3 (`fileId, type, title, dates`) |
| GET | `/api/v1/nurse/profile/documents` | Nurse | 3.3 |
| DELETE | `/api/v1/nurse/profile/documents/{id}` | Nurse | 3.3 |
| POST | `/api/v1/nurse/profile/submit` | Nurse | 3.4 |
| GET | `/api/v1/nurses/{id}` | Anonymous | 3.8 |
| GET | `/api/v1/admin/nurses?status=&page=` | Admin | 3.5 |
| GET | `/api/v1/admin/nurses/{id}` | Admin | 3.6 (full + documents) |
| POST | `/api/v1/admin/nurses/{id}/start-review` | Admin | 3.6 |
| POST | `/api/v1/admin/nurses/{id}/approve` | Admin | 3.6 |
| POST | `/api/v1/admin/nurses/{id}/reject` | Admin | 3.6 (`reason`) |
| POST | `/api/v1/admin/nurses/{id}/suspend` | Admin | 3.6 (`reason`) |
| POST | `/api/v1/admin/nurses/{id}/unsuspend` | Admin | 3.6 |

### Database actions

| Action | Detail |
|---|---|
| Tables | `Files` (created here, reused later), `NurseProfiles`, `NurseDocuments`, `NurseServices`, `NurseServiceAreas`, `NurseRates`, `NurseAvailability` |
| Migration | `Phase03_NurseProfile` |
| Replace-all updates | Services, areas, rates, availability: delete old rows and insert new ones in one transaction |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `NurseProfile`, `NurseDocument`, `NurseService`, `NurseServiceArea`, `NurseRate`, `NurseAvailability`, `FileRecord` · enums `Gender`, `NurseStatus`, `NurseDocumentType`, `FilePurpose` |
| Business | `INurseProfileService` · `INurseVerificationService` · `NurseStatusMachine` · `IFileService` + `IFileStorage` (disk for Dev, **S3** for Prod) · file validation (type, size, magic bytes) · `ICurrentNurseAccessor` helper that throws if not approved |
| Api | `NurseProfileController` · `NursesController` (public) · `FilesController` · `AdminNursesController` · authorization policy `ApprovedNurse` |

### Business rules
- Gender, specialty, license: "sensitive fields" → trigger re-review after approval.
- Files: never served from a public path. Download goes through the API with an ownership check (or short-lived signed URL).
- Public profile DTO has its own class (never reuse the entity).

### Tests (Done when)
Full status flow · invalid transition rejected · non-owner cannot download a document · sensitive edit moves status to `UnderReview` · public profile hides contact data · unapproved nurse blocked by `ApprovedNurse` policy.

---

## Phase 4 — Patient Profiles

**Result:** A Client manages the people they request care for (self or relatives).
**Requirements:** PAT-01..04 · **ERD:** Phase 4 diagram in `erd.md` (= Phase 3 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-4.1 | As a Client, I want to add a patient profile (myself or someone else). | Gender required. Consent must be `true`. |
| US-4.2 | As a Client, I want to list, view, edit, and archive my patients. | I can only see my own patients (others → 404). |
| US-4.3 | As a Client, I want to attach medical documents. | Private storage. Optional. |
| US-4.4 | As the platform, I want patient gender to stay trustworthy. | Gender cannot change while the patient has an `Open` request or active booking. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| POST | `/api/v1/patients` | Client | 4.1 |
| GET | `/api/v1/patients` | Client | 4.2 |
| GET | `/api/v1/patients/{id}` | Client | 4.2 |
| PUT | `/api/v1/patients/{id}` | Client | 4.2 / 4.4 |
| DELETE | `/api/v1/patients/{id}` | Client | 4.2 (archive) |
| POST | `/api/v1/patients/{id}/documents` | Client | 4.3 (`fileId`) |
| GET | `/api/v1/patients/{id}/documents` | Client | 4.3 |
| DELETE | `/api/v1/patients/{id}/documents/{docId}` | Client | 4.3 |

### Database actions

| Action | Detail |
|---|---|
| Tables | `PatientProfiles`, `PatientDocuments` |
| Migration | `Phase04_Patients` |
| Encryption | `CareNotes` encrypted with EF value converter (ASP.NET Data Protection or AES key from secrets) |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `PatientProfile`, `PatientDocument` · enum `PatientRelation` |
| Business | `IPatientService` · encryption helper `IFieldEncryptor` · ownership check helper |
| Api | `PatientsController` |

### Business rules
- Every query filters by `ClientUserId = currentUser.Id`. Foreign patient id → 404 (not 403) to avoid leaking existence.
- Nurses get access to a patient's documents only after a booking exists (added in Phase 8).

### Tests (Done when)
Client A cannot read Client B's patient · missing gender rejected · consent false rejected · gender change blocked with open request (test completed after Phase 5).

---

## Phase 5 — Care Requests & Discovery

**Result:** Clients publish requests. Eligible nurses discover them. **The gender rule starts being enforced here.**
**Requirements:** REQ-01..08 · **ERD:** Phase 5 diagram in `erd.md` (= Phase 4 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-5.1 | As a Client, I want to publish a care request for one of my patients. | Saved as `Open`. `PatientGender` copied from the patient. `StartAt` in the future. `EndAt` > `StartAt`. |
| US-5.2 | As a Client, I want to attach supporting documents. | Private files. |
| US-5.3 | As a Client, I want to list, view, edit, and cancel my requests. | Edit only while `Open` and no accepted offer. Cancelled → closes active offers. |
| US-5.4 | As the platform, I want expired requests closed automatically. | Background job sets `Expired` when `ExpiresAt` passes. |
| US-5.5 | As a Nurse, I want to browse requests I'm eligible for. | Server filters: Approved, gender, area, specialty/service, availability. Pagination + filters. |
| US-5.6 | As a Nurse, I want to see a request's details before offering. | Shows area only (no street address, no patient name). |
| US-5.7 | As the platform, I want the gender rule impossible to bypass. | Direct `GET /nurse/requests/{id}` for a gender-mismatched request → 404. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| POST | `/api/v1/requests` | Client | 5.1 |
| GET | `/api/v1/requests?status=&page=` | Client | 5.3 (mine) |
| GET | `/api/v1/requests/{id}` | Client | 5.3 |
| PUT | `/api/v1/requests/{id}` | Client | 5.3 |
| POST | `/api/v1/requests/{id}/cancel` | Client | 5.3 |
| POST | `/api/v1/requests/{id}/documents` | Client | 5.2 (`fileId`) |
| GET | `/api/v1/nurse/requests?governorateId=&serviceType=&specialtyId=&from=&to=&page=` | Approved Nurse | 5.5 |
| GET | `/api/v1/nurse/requests/{id}` | Approved Nurse | 5.6 / 5.7 |

### Database actions

| Action | Detail |
|---|---|
| Tables | `CareRequests`, `RequestDocuments`, `PlatformSettings` (seed `Request.ExpiryHoursBeforeStart`) |
| Migration | `Phase05_Requests` |
| Indexes | `(Status, GovernorateId, CityId, StartAt)`, `(ClientUserId, Status)`, `(PatientGender, SpecialtyId)` |
| Concurrency | `RowVersion` on `CareRequests` |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `CareRequest`, `RequestDocument`, `PlatformSetting` · enum `RequestStatus` |
| Business | `ICareRequestService` · **`IEligibilityService`** (see below) · `ISettingsService` · `ExpireRequestsJob` (`BackgroundService`, runs every minute, safe to retry) |
| Api | `RequestsController` · `NurseRequestsController` |

### The Eligibility Service (build once, reuse in Phases 7 and 8)

```csharp
public interface IEligibilityService
{
    // For discovery: returns a query already filtered for this nurse
    IQueryable<CareRequest> EligibleRequestsFor(NurseProfile nurse);

    // For offer submit and offer accept: throws BusinessException with a clear code
    void EnsureNurseCanServe(NurseProfile nurse, CareRequest request);
}
```

Rules inside (single source of truth):
1. `nurse.Status == Approved`.
2. `request.PatientGender == nurse.Gender`. Error: `GENDER_MISMATCH`.
3. Nurse covers `request.CityId` (or governorate). Error: `AREA_NOT_COVERED`.
4. Nurse has the request's specialty, and offers the service (if one is set). Error: `NOT_QUALIFIED`.
5. Nurse availability covers request time. Error: `NOT_AVAILABLE`.
6. `request.Status == Open` and `ExpiresAt > now`. Error: `REQUEST_CLOSED`.

### Tests (Done when)
Son creates request for mother → only female nurses see it · male nurse GET by id → 404 · address hidden in nurse view · edit blocked after booked · job expires requests · filters + paging correct · **dedicated test suite for the gender rule (run on every build)**.

---

## Phase 6 — Subscriptions & Offer Quotas

**Result:** Admin-configurable plans and a quota engine that Phase 7 will call.
**Requirements:** SUB-01..09 · **ERD:** Phase 6 diagram in `erd.md` (= Phase 5 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-6.1 | As an Admin, I want to create and edit plans. | Name, price, duration, quota, unlimited flag, period (`Daily`/`PerSubscription`), active flag. |
| US-6.2 | As the platform, I want default plans seeded. | Free (2/day), Monthly (5, per subscription), Yearly (unlimited). Editing the DB row changes behavior immediately. |
| US-6.3 | As a Nurse, I want to be on the Free plan when approved. | Approval creates a Free subscription (no end date). |
| US-6.4 | As a Nurse, I want to see plans and subscribe. | Creates `NurseSubscription` (`PendingPayment` until Phase 10; Admin can grant `Active` manually before that). |
| US-6.5 | As a Nurse, I want to see my remaining offers. | Returns `used`, `limit`, `remaining`, `resetsAt`. |
| US-6.6 | As a Nurse who bought a plan, I want my terms to stay the same. | Editing a plan does not change existing subscriptions (snapshot columns). |
| US-6.7 | As the platform, I want expired subscriptions handled. | Job sets `Expired` and nurse falls back to Free. |
| US-6.8 | As an Admin, I want to grant a plan manually. | Audit logged. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| GET | `/api/v1/admin/subscription-plans` | Admin | 6.1 |
| POST | `/api/v1/admin/subscription-plans` | Admin | 6.1 |
| PUT | `/api/v1/admin/subscription-plans/{id}` | Admin | 6.1 |
| PATCH | `/api/v1/admin/subscription-plans/{id}/active` | Admin | 6.1 |
| POST | `/api/v1/admin/nurses/{id}/subscription` | Admin | 6.8 (`planId`) |
| GET | `/api/v1/subscription-plans` | Approved Nurse | 6.4 (active only) |
| GET | `/api/v1/nurse/subscription` | Approved Nurse | 6.4 (current) |
| GET | `/api/v1/nurse/subscription/quota` | Approved Nurse | 6.5 |
| POST | `/api/v1/nurse/subscription` | Approved Nurse | 6.4 (`planId`) |
| POST | `/api/v1/nurse/subscription/cancel` | Approved Nurse | 6.4 |

### Database actions

| Action | Detail |
|---|---|
| Tables | `SubscriptionPlans`, `NurseSubscriptions`, `OfferUsage` (its `OfferId` is a plain column for now — the FK to `Offers` is added in Phase 7) |
| Migration | `Phase06_Subscriptions` |
| Seed | 3 default plans · `PlatformSettings`: `Quota.TimeZone = Africa/Cairo`, `Quota.RefundOnWithdraw = false` |
| Data fix | Create a Free subscription for nurses already approved (one-time migration SQL) |
| Indexes | `OfferUsage (NurseProfileId, PeriodKey)` |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `SubscriptionPlan`, `NurseSubscription`, `OfferUsage` · enums `QuotaPeriod`, `SubscriptionStatus` |
| Business | `ISubscriptionService` · **`IQuotaService`** · `ExpireSubscriptionsJob` · update `NurseVerificationService.Approve` to create the Free subscription |
| Api | `AdminPlansController` · `SubscriptionsController` |

### The Quota Service

```csharp
public interface IQuotaService
{
    Task<QuotaStatus> GetStatusAsync(Guid nurseProfileId);          // used, limit, remaining, resetsAt
    Task ConsumeAsync(Guid nurseProfileId, Guid offerId);           // call INSIDE the offer transaction
}
```

- Active subscription = the newest `Active` row where `StartsAt <= now < EndsAt` (or no end). If none → Free plan.
- `Daily`: `PeriodKey` = today's date in `Quota.TimeZone`. `PerSubscription`: `PeriodKey` = `"sub"` and counted for that subscription only.
- Unlimited → skip the count.
- `ConsumeAsync` re-counts inside the transaction and throws `QUOTA_EXCEEDED` if the limit is reached. Use `RowVersion` on `NurseSubscription` (or a serializable transaction) so two parallel requests can't both pass at the last slot.

### Tests (Done when)
Change Free quota 2 → 3 in DB → behavior changes without redeploy · snapshot unaffected by plan edit · daily reset at Cairo midnight (use `IClock`) · expired plan falls back to Free · parallel consume at the last slot → only one succeeds.

---

## Phase 7 — Offers

**Result:** Nurses submit offers (using quota). Clients compare and reject.
**Requirements:** OFR-01..06, OFR-09 · **ERD:** Phase 7 diagram in `erd.md` (= Phase 6 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-7.1 | As a Nurse, I want to submit an offer on an eligible request. | Saved as `Active`. Quota consumed. All checks run on the server. |
| US-7.2 | As a Nurse, I want to be stopped from duplicate offers. | Second active offer on the same request → 409 `OFFER_DUPLICATE`. |
| US-7.3 | As a Nurse, I want to edit or withdraw my offer. | Only while `Active`. Withdraw does **not** refund quota (setting `Quota.RefundOnWithdraw` can change it). |
| US-7.4 | As a Nurse, I want to see all my offers and their status. | Filter by status, paginated. |
| US-7.5 | As a Client, I want to compare offers on my request. | Shows price, unit, nurse rating, experience, specialty. Sort by price / rating / experience. Only the request owner sees them. |
| US-7.6 | As a Client, I want to reject an offer. | Status → `Rejected`. |
| US-7.7 | As the platform, I want offers to close when the request ends. | Request cancelled/expired → its `Active` offers become `Closed`/`Expired`. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| POST | `/api/v1/requests/{requestId}/offers` | Approved Nurse | 7.1 |
| PUT | `/api/v1/offers/{id}` | Approved Nurse (owner) | 7.3 |
| POST | `/api/v1/offers/{id}/withdraw` | Approved Nurse (owner) | 7.3 |
| GET | `/api/v1/nurse/offers?status=&page=` | Approved Nurse | 7.4 |
| GET | `/api/v1/requests/{requestId}/offers?sort=&page=` | Client (owner) | 7.5 |
| POST | `/api/v1/offers/{id}/reject` | Client (owner) | 7.6 |

### Database actions

| Action | Detail |
|---|---|
| Tables | `Offers` (+ inserts into `OfferUsage`) · **alter** `OfferUsage`: add FK `OfferId` → `Offers` |
| Migration | `Phase07_Offers` |
| Unique filtered index | `Offers (CareRequestId, NurseProfileId)` where `Status = 'Active'` — the database refuses duplicates even if code has a bug |
| Indexes | `(CareRequestId, Status)`, `(NurseProfileId, Status)` |
| Transaction | Submit = [load request + nurse] → eligibility → quota consume → insert offer → commit |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `Offer` · enum `OfferStatus` |
| Business | `IOfferService` (uses `IEligibilityService` + `IQuotaService`) · extend `ExpireRequestsJob` and `CancelRequest` to close offers · `INotificationService.OfferReceived(...)` call (no-op until Phase 9) |
| Api | `OffersController` · `NurseOffersController` |

### Submit-offer algorithm

```
1. Begin transaction
2. Load nurse (must be Approved) and request
3. eligibility.EnsureNurseCanServe(nurse, request)     // gender, area, qualification, availability, open
4. Check no Active offer exists (friendly 409; DB index is the safety net)
5. quota.ConsumeAsync(nurse.Id, newOfferId)            // QUOTA_EXCEEDED if none left
6. Insert Offer(Status = Active)
7. Commit  → then notify client
```

### Tests (Done when)
All failing checks return their codes (`GENDER_MISMATCH`, `QUOTA_EXCEEDED`, `REQUEST_CLOSED`, `OFFER_DUPLICATE`, `NOT_QUALIFIED`…) and **no offer row is created** · quota decreases by one per offer · withdrawn offer keeps quota used · client B cannot list client A's offers · concurrent duplicate submit → one wins.

---

## Phase 8 — Accept Offer & Bookings

**Result:** Accepting an offer creates a booking atomically. Both sides manage the booking lifecycle. **This is the MVP point.**
**Requirements:** OFR-07, OFR-08, BKG-01..08 · **ERD:** Phase 8 diagram in `erd.md` (= Phase 7 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-8.1 | As a Client, I want to accept one offer. | Server re-runs eligibility + gender rule. Fails if nurse became suspended/ineligible. |
| US-8.2 | As the platform, I want acceptance to be all-or-nothing. | One transaction: booking created, request → `Booked`, other offers → `Closed`, chosen offer → `Accepted`. Two simultaneous accepts → one booking, one `409`. |
| US-8.3 | As a Nurse, I want to see the full address and patient details after the booking exists. | Visible only in my own bookings (also patient documents). |
| US-8.4 | As a Client or Nurse, I want to list and open my bookings. | Each sees only their own. |
| US-8.5 | As a Nurse, I want to mark the booking as started. | `Confirmed → InProgress`. |
| US-8.6 | As both parties, I want to confirm completion. | `Completed` when both confirm, or Client confirms, or auto-confirm after `Booking.AutoConfirmHours`. |
| US-8.7 | As a Client or Nurse, I want to cancel with a reason. | Allowed from `Confirmed` (and `InProgress` for Admin only). Frees the slot. Rules from settings. |
| US-8.8 | As the platform, I want no double-booking. | Overlapping time for the same nurse → 409 `BOOKING_OVERLAP`. |
| US-8.9 | As an Admin, I want suspended nurses' bookings flagged. | Suspending a nurse sets `IsFlaggedForReview` on future bookings. Suspended nurse can't be booked. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| POST | `/api/v1/offers/{id}/accept` | Client (owner of request) | 8.1 / 8.2 |
| GET | `/api/v1/bookings?status=&page=` | Client / Nurse | 8.4 (own) |
| GET | `/api/v1/bookings/{id}` | Client / Nurse (party) / Admin | 8.3 / 8.4 |
| POST | `/api/v1/bookings/{id}/start` | Nurse | 8.5 |
| POST | `/api/v1/bookings/{id}/confirm-completion` | Client / Nurse | 8.6 |
| POST | `/api/v1/bookings/{id}/cancel` | Client / Nurse | 8.7 (`reason`) |
| GET | `/api/v1/bookings/{id}/patient-documents` | Nurse (party) | 8.3 |
| GET | `/api/v1/admin/bookings/flagged` | Admin | 8.9 |

### Database actions

| Action | Detail |
|---|---|
| Tables | `Bookings` |
| Migration | `Phase08_Bookings` |
| Seed settings | `Booking.AutoConfirmHours`, `Booking.FreeCancelHours` |
| Unique indexes | `Bookings.CareRequestId`, `Bookings.OfferId` |
| Index | `(NurseProfileId, StartAt, EndAt)` for overlap check |
| Concurrency | `RowVersion` on `CareRequests`, `Offers`, `Bookings`. Catch `DbUpdateConcurrencyException` → 409 |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `Booking` · enum `BookingStatus` |
| Business | `IBookingService` · `BookingStatusMachine` · `AcceptOfferHandler` inside `IOfferService` · `AutoConfirmCompletionJob` · `INurseVerificationService.Suspend` now calls `IBookingService.FlagForNurse(...)` · `INotificationService` calls (still no-op) · extend patient-document access check |
| Api | `BookingsController` · `AdminBookingsController` (flagged list only for now) |

### Accept-offer algorithm

```
1. Begin transaction (isolation: Serializable, or RowVersion check)
2. Load offer + request + nurse; verify current user owns the request
3. Request.Status must be Open; Offer.Status must be Active
4. eligibility.EnsureNurseCanServe(nurse, request)     // gender rule runs AGAIN here
5. nurse.Status must not be Suspended
6. No overlapping booking for this nurse in [StartAt, EndAt]   → BOOKING_OVERLAP
7. Insert Booking (copy price, unit, times, address, patient from offer/request)
8. Offer → Accepted; request → Booked; all other Active offers on the request → Closed
9. Commit → notify nurse and other nurses
```

### Booking status machine

```
Confirmed ──start──► InProgress ──both confirm / auto──► Completed
    │                    │
    └────── cancel ──────┴──► Cancelled
```

### Tests (Done when)
Accept creates exactly one booking and closes the others · 2 parallel accepts → one succeeds · accept fails when nurse suspended after offering · overlap rejected · only parties can read booking · address visible only after booking · invalid transitions rejected · auto-confirm job completes old bookings · suspend flags bookings.

---

## Phase 9 — Chat & Notifications

**Result:** Real-time chat per booking and in-app notifications. The no-op notification service is replaced.
**Requirements:** CHT-01..05, NTF-01..03 · **ERD:** Phase 9 diagram in `erd.md` (= Phase 8 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-9.1 | As a Client or Nurse, I want to chat live inside a booking. | Message from A arrives at B in real time (SignalR). |
| US-9.2 | As the platform, I want chat limited to the two parties. | Anyone else → 403. Admin can read only when a complaint exists on the booking. |
| US-9.3 | As a user, I want to load old messages. | Newest-first paging, with timestamps and read status. |
| US-9.4 | As a user, I want to see if my message was read. | `ReadAt` set when the other party marks read; the sender gets a `MessageRead` event. |
| US-9.5 | As a user, I want to send attachments. | Allowed: jpg, png, pdf, max 10 MB. Stored privately. |
| US-9.6 | As the platform, I want chat to close after a period. | Read-only `Chat.ReadOnlyAfterDays` after the booking is `Completed`/`Cancelled`. |
| US-9.7 | As a user, I want notifications for key events. | A row is created for each event, with Arabic + English text. |
| US-9.8 | As a user, I want to see and clear my notifications. | List, unread count, mark one/all as read. |
| US-9.9 | As an online user, I want notifications instantly. | Pushed through SignalR; offline users see them on next load. |

### Notification events (all hook into code written in earlier phases)

| Event | Receiver | Raised from |
|---|---|---|
| Nurse approved / rejected / suspended | Nurse | Phase 3 verification |
| New matching request | Eligible nurses (batch job) | Phase 5 create request |
| New offer | Client | Phase 7 submit offer |
| Offer accepted / closed | Nurse(s) | Phase 8 accept |
| Booking started / completed / cancelled | Other party | Phase 8 |
| New chat message (when offline) | Other party | Phase 9 |
| Payment paid / failed / refunded | Payer | Phase 10 |

### Endpoints & hubs

| Type | Route / Method | Auth | Story |
|---|---|---|---|
| Hub | `/hubs/chat` | JWT | 9.1 |
| Hub method (client → server) | `JoinBooking(bookingId)` | party | 9.1 |
| Hub method | `SendMessage(bookingId, body, fileId?)` | party | 9.1 / 9.5 |
| Hub method | `MarkRead(bookingId, upToMessageId)` | party | 9.4 |
| Hub event (server → client) | `ReceiveMessage`, `MessageRead` | | |
| Hub | `/hubs/notifications` | JWT | 9.9 |
| Hub event | `ReceiveNotification` | | |
| GET | `/api/v1/bookings/{id}/messages?before=&limit=` | party / Admin* | 9.3 |
| POST | `/api/v1/bookings/{id}/messages` | party | 9.1 (REST fallback, same service) |
| POST | `/api/v1/bookings/{id}/messages/read` | party | 9.4 |
| GET | `/api/v1/notifications?page=` | Any user | 9.8 |
| GET | `/api/v1/notifications/unread-count` | Any user | 9.8 |
| POST | `/api/v1/notifications/{id}/read` | Any user | 9.8 |
| POST | `/api/v1/notifications/read-all` | Any user | 9.8 |

\* Admin access to chat is added in Phase 11 when complaints exist.

### Database actions

| Action | Detail |
|---|---|
| Tables | `ChatMessages`, `Notifications` |
| Migration | `Phase09_Chat` |
| Indexes | `ChatMessages (BookingId, SentAt)`, `Notifications (UserId, IsRead, CreatedAt)` |
| Seed setting | `Chat.ReadOnlyAfterDays` |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `ChatMessage`, `Notification` |
| Business | `IChatService` (the only place with chat rules; hub and controller both call it) · `INotificationService` **real implementation** (insert row → push through `INotificationPublisher`) · `INotificationPublisher` interface · `NewRequestNotifierJob` · notification text templates (ar/en) |
| Api | `ChatHub`, `NotificationHub` · `SignalRNotificationPublisher` (implements `INotificationPublisher`) · `ChatController`, `NotificationsController` · JWT from `access_token` query string for hubs · group per booking `booking-{id}`, per user `user-{id}` |

### Business rules
- Authorize on **every** hub call (not only on connect).
- When scaling to multiple instances add the Redis backplane (`AddStackExchangeRedis`).
- Message body is stored as plain text; the client escapes it when rendering.

### Tests (Done when)
Two test clients exchange messages · outsider gets 403 on hub and REST · read receipts update · closed-booking chat is read-only after the period · every listed event creates a notification row · unread count is correct.

---

## Phase 10 — Payments

**Result:** Clients pay online; nurse subscriptions can be bought; refunds and settlements are tracked.
**Requirements:** PAY-01..08 · *Prerequisite: payment provider chosen (Egypt support, refunds, marketplace payouts).* · **ERD:** Phase 10 diagram in `erd.md` (= Phase 9 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-10.1 | As a developer, I want the provider behind an interface. | `IPaymentProvider` with a `FakePaymentProvider` for tests and one real implementation. |
| US-10.2 | As a Client, I want to pay for a booking online. | Creates `Payment(Pending)` and returns the provider checkout reference/URL. |
| US-10.3 | As the platform, I want payment status to change only from verified provider callbacks. | Webhook signature verified. Client-side "success" never marks paid. |
| US-10.4 | As the platform, I want replayed webhooks ignored. | Same `ProviderEventId` twice → processed once. |
| US-10.5 | As a user, I want my payment history. | Per user and per booking. |
| US-10.6 | As an Admin, I want to refund fully or partially. | Refund ≤ paid − already refunded. Status becomes `Refunded`/`PartiallyRefunded`. |
| US-10.7 | As the platform, I want automatic refund by cancellation rules. | Cancel within `Booking.FreeCancelHours` → full refund. |
| US-10.8 | As a Nurse, I want to pay for a subscription plan. | Successful payment → subscription `Active` with start/end dates. |
| US-10.9 | As the platform, I want to record what each nurse is owed. | Booking `Completed` → `Settlement(Pending)`: gross, commission, net. |
| US-10.10 | As an Admin, I want to track settlements. | List pending/paid, mark as paid with reference. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| POST | `/api/v1/bookings/{id}/payments` | Client (party) | 10.2 |
| POST | `/api/v1/webhooks/payments/{provider}` | Anonymous + signature | 10.3 / 10.4 |
| GET | `/api/v1/payments?page=` | Any user (own) | 10.5 |
| GET | `/api/v1/bookings/{id}/payments` | party / Admin | 10.5 |
| POST | `/api/v1/nurse/subscription` | Approved Nurse | 10.8 — **changed**: now creates `PendingPayment` subscription + `Payment` and returns checkout |
| POST | `/api/v1/admin/payments/{id}/refund` | Admin | 10.6 (`amount, reason`) |
| GET | `/api/v1/admin/settlements?status=&page=` | Admin | 10.10 |
| POST | `/api/v1/admin/settlements/{id}/mark-paid` | Admin | 10.10 (`payoutReference`) |
| GET / PUT | `/api/v1/admin/settings` | Admin | 10.9 (commission %, cancel hours, etc.) |

### Database actions

| Action | Detail |
|---|---|
| Tables | `Payments`, `PaymentEvents`, `Refunds`, `Settlements` |
| Migration | `Phase10_Payments` |
| Seed setting | `Commission.Percent = 0` |
| Unique indexes | `PaymentEvents (Provider, ProviderEventId)`, `Settlements.BookingId`, `Payments (Provider, ProviderReference)` |
| Transaction | Webhook = [insert PaymentEvent (unique) → update Payment → activate subscription if needed → commit]. If the unique insert fails, return 200 and stop |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `Payment`, `PaymentEvent`, `Refund`, `Settlement` · enums `PaymentPurpose`, `PaymentStatus`, `RefundStatus`, `SettlementStatus` |
| Business | `IPaymentProvider` (+ `FakePaymentProvider`, real provider class) · `IPaymentService` · `IRefundService` · `ISettlementService` (called when a booking becomes `Completed`) · update `ISubscriptionService` to activate after payment · update `BookingService.Cancel` for auto refund |
| Api | `PaymentsController` · `WebhooksController` · `AdminPaymentsController` · `AdminSettlementsController` · `AdminSettingsController` |

### Business rules
- Amounts come from the **booking/plan on the server**, never from the request body.
- All money math uses `decimal`; round to 2 places, `MidpointRounding.AwayFromZero`.
- Never store or log card data.
- Settlement: `net = gross − gross × commission%`, with the commission % copied at that moment.

### Tests (Done when)
Fake provider: pay → webhook → `Paid` · bad signature → 400 and no change · same webhook twice → one payment effect · refund over the limit rejected · completing a booking creates exactly one settlement · subscription payment activates plan · client cannot see another user's payments.

---

## Phase 11 — Reviews, Complaints & Admin Reports

**Result:** Trust and moderation features plus full Admin visibility. **After this phase the project is complete.**
**Requirements:** REV-01..04, CMP-01..02, ADM-01..03 · **ERD:** Phase 11 diagram in `erd.md` (= Phase 10 + new entities)

### User stories

| ID | Story | Acceptance criteria |
|---|---|---|
| US-11.1 | As a Client, I want to rate and review the nurse after a completed booking. | One per booking. Rating 1–5. Booking must be `Completed` and mine. |
| US-11.2 | As a Nurse, I want to review the client after a completed booking. | Visible to Admin and nurses only. |
| US-11.3 | As a Client, I want to read a nurse's reviews. | Public list excludes hidden and nurse→client reviews. |
| US-11.4 | As the platform, I want the nurse's average rating updated. | `AverageRating`, `RatingCount` recalculated on create/hide/restore (hidden excluded). |
| US-11.5 | As a user, I want to report a review. | Creates `ReviewReport(Open)`. |
| US-11.6 | As an Admin, I want to hide or restore reviews. | Audit logged. Rating recalculated. |
| US-11.7 | As a Client or Nurse, I want to file a complaint about a booking. | Linked to a booking I'm part of. Status `Open`. |
| US-11.8 | As an Admin, I want to handle complaints. | Assign, comment, resolve, close. Can open the booking chat read-only. Can suspend a user from the same screen. |
| US-11.9 | As an Admin, I want to browse all platform data. | Requests, offers, bookings, payments, refunds: filters + paging. |
| US-11.10 | As an Admin, I want platform statistics. | Users, approved nurses, requests, offers, bookings, revenue, conversion (requests → bookings). |
| US-11.11 | As an Admin, I want to read the audit log. | Filter by actor, action, entity, date. Read-only. |

### Endpoints

| Method | Route | Auth | Story |
|---|---|---|---|
| POST | `/api/v1/bookings/{id}/reviews` | Client / Nurse (party) | 11.1 / 11.2 (direction inferred from role) |
| GET | `/api/v1/nurses/{id}/reviews?page=` | Anonymous | 11.3 |
| POST | `/api/v1/reviews/{id}/report` | Any user | 11.5 |
| GET | `/api/v1/admin/review-reports?status=` | Admin | 11.6 |
| POST | `/api/v1/admin/reviews/{id}/hide` · `/restore` | Admin | 11.6 |
| POST | `/api/v1/complaints` | Client / Nurse | 11.7 |
| GET | `/api/v1/complaints` · `/{id}` | Client / Nurse (own) | 11.7 |
| GET | `/api/v1/admin/complaints?status=&page=` | Admin | 11.8 |
| POST | `/api/v1/admin/complaints/{id}/assign` | Admin | 11.8 |
| POST | `/api/v1/admin/complaints/{id}/comments` | Admin | 11.8 |
| POST | `/api/v1/admin/complaints/{id}/resolve` · `/close` | Admin | 11.8 |
| GET | `/api/v1/admin/complaints/{id}/chat` | Admin | 11.8 (read-only chat) |
| GET | `/api/v1/admin/requests` · `/offers` · `/bookings` · `/payments` · `/refunds` | Admin | 11.9 |
| GET | `/api/v1/admin/stats?from=&to=` | Admin | 11.10 |
| GET | `/api/v1/admin/audit-logs?actor=&action=&entity=&from=&to=&page=` | Admin | 11.11 |

(Suspending a user reuses `POST /admin/nurses/{id}/suspend` and `POST /admin/users/{id}/deactivate` from Phases 2–3.)

### Database actions

| Action | Detail |
|---|---|
| Tables | `Reviews`, `ReviewReports`, `Complaints`, `ComplaintComments` |
| Migration | `Phase11_ReviewsComplaints` |
| Unique index | `Reviews (BookingId, Direction)` |
| Check constraint | `Rating BETWEEN 1 AND 5` |
| Rating update | In the same transaction as the review insert/hide: `AVG(Rating)` over visible `ClientToNurse` reviews → `NurseProfiles` |
| Stats | Read-only queries with `AsNoTracking()`; add indexes only if slow |

### Build checklist by layer

| Layer | Create |
|---|---|
| Business | `Review`, `ReviewReport`, `Complaint`, `ComplaintComment` · enums `ReviewDirection`, `ComplaintType`, `ComplaintStatus`, `ReportStatus` |
| Business | `IReviewService` · `IComplaintService` · `IAdminQueryService` (list/filter) · `IStatsService` · `IAuditQueryService` · update `IChatService` for admin read access when a complaint exists |
| Api | `ReviewsController` · `ComplaintsController` · `AdminReviewsController` · `AdminComplaintsController` · `AdminQueryController` · `AdminStatsController` · `AdminAuditController` |

### Tests (Done when)
Review blocked before completion · second review rejected · hidden review excluded from the average · complaint only by a booking party · admin chat access only with a complaint · stats equal known test data · audit log has no write endpoint.

---

## Project Completion

The project is **done** when:
1. Phases 1–11 are all done (each block's tests are green).
2. Open product decisions are resolved.
3. Non-functional checks are verified: HTTPS only, rate limiting, backups restored once, logs free of personal data, CI running all test suites (gender rule, quota rule, eligibility rule are mandatory).
4. Deployed to Staging on AWS and a full journey passes: register → approve nurse → request → offer → accept → chat → pay → complete → review.

## Quick Reference — Phase Overview

| Phase | Result | New tables | Key rule enforced |
|---|---|---|---|
| 1 | Auth + skeleton | Users, RefreshTokens, OtpCodes, AuditLogs | Role separation |
| 2 | Reference data + user admin | Governorates, Cities, Specialties, Services, ServiceSpecialties | Admin-only routes |
| 3 | Nurse profile + approval | Files, NurseProfiles, NurseDocuments, NurseServices, NurseServiceAreas, NurseRates, NurseAvailability | Only approved nurses active |
| 4 | Patient profiles | PatientProfiles, PatientDocuments | Gender mandatory, ownership |
| 5 | Requests + discovery | CareRequests, RequestDocuments, PlatformSettings | **Gender rule**, address hidden |
| 6 | Plans + quota | SubscriptionPlans, NurseSubscriptions, OfferUsage | Dynamic quota, snapshot terms |
| 7 | Offers | Offers | No duplicates, quota consumed |
| 8 | Accept + bookings (MVP) | Bookings | Atomic accept, no overlap |
| 9 | Chat + notifications | ChatMessages, Notifications | Party-only chat |
| 10 | Payments | Payments, PaymentEvents, Refunds, Settlements | Idempotent webhooks |
| 11 | Reviews, complaints, reports | Reviews, ReviewReports, Complaints, ComplaintComments | One review per booking |
