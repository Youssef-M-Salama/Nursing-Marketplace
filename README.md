# Nursing Marketplace

A home-nursing marketplace for Egypt. Clients discover nurses, publish care requests, and book visits or shifts. Nurses manage professional profiles, availability, and offers. Admins manage users, reference data, and platform operations.

The backend is a versioned REST API built with ASP.NET Core 10 and EF Core 10. It is Arabic/English-ready through `PreferredLanguage` (`ar` or `en`), while API messages are currently English.

---

## 1. Where the project stands

| Item | Value |
|---|---|
| Backend | ASP.NET Core 10, EF Core 10 |
| Database | PostgreSQL 18 in development, SQLite in-memory in tests |
| Authentication | ASP.NET Identity, JWT access tokens, rotating refresh tokens, phone/email OTP |
| Current phase | Phase 5 of 11 complete |
| Migrations applied | Through `Phase05_Requests` |
| Tests | 109 passing |
| API (local) | `http://localhost:5028` |
| Swagger (development) | `http://localhost:5028/swagger` |
| Health | `http://localhost:5028/health` |

---

## 2. What the platform does

The product follows one simple loop:

1. A client creates a patient profile.
2. The client publishes a care request for that patient.
3. Eligible nurses discover the request.
4. Nurses submit offers (Phase 7).
5. The client accepts one offer and a booking is created (Phase 8).
6. Care is delivered, paid for, and reviewed (Phases 9 to 11).

### Main users

| User | Responsibility |
|---|---|
| Client | Manages patient profiles and publishes care requests |
| Nurse | Maintains a verified profile, availability, and offers |
| Admin | Manages users, reference data, and platform operations |

### Service models

| Model | Meaning |
|---|---|
| Hourly visit | A nurse provides care for a number of hours |
| Long shift | For example 8-hour, 12-hour, or 24-hour shifts |
| Live-in | Continuous or recurring nursing care |

---

## 3. System architecture

The solution has three projects. Dependencies always point from the API to the business layer. There is no repository layer.

```mermaid
flowchart LR
    Client[Client application] -->|HTTP JSON| Api
    Nurse[Nurse application] -->|HTTP JSON| Api
    Admin[Admin application] -->|HTTP JSON| Api

    subgraph Solution
        Api[NursingMarketplace.Api<br/>Controllers, middleware, auth, Swagger]
        Business[NursingMarketplace.Business<br/>Entities, services, DbContext, migrations]
        Tests[NursingMarketplace.Tests<br/>xUnit service tests]
    end

    Api -->|services and DTOs| Business
    Business -->|EF Core| Db[(PostgreSQL)]
    Tests -.->|uses| Api
    Tests -.->|uses| Business
    Tests -.->|EF Core| Sqlite[(SQLite in-memory)]
```

| Project | Contains | Must not contain |
|---|---|---|
| `NursingMarketplace.Api` | Controllers, `Program.cs` composition, middleware, Identity and JWT setup, rate limiting, Swagger, startup migration and seed | Business rules, direct `DbContext` queries |
| `NursingMarketplace.Business` | Entities, enums, `ApplicationDbContext`, EF configuration, migrations, DTOs, services, business errors | ASP.NET types such as `HttpContext` and `IActionResult` |
| `NursingMarketplace.Tests` | Service tests, authorization metadata tests, response-shape tests | Production behavior changes |

---

## 4. Request pipeline

Every HTTP request passes through one predictable pipeline.

```mermaid
flowchart LR
    In[HTTP request] --> Log[Serilog request logging]
    Log --> Errors[Exception handling middleware]
    Errors --> Status[Status code to problem response]
    Status --> Https[HTTPS redirection]
    Https --> Rate[Rate limiter]
    Rate --> AuthN[Authentication]
    AuthN --> AuthZ[Authorization]
    AuthZ --> Ctrl[Controller]
    Ctrl --> Svc[Business service]
    Svc --> Db[(ApplicationDbContext)]
    Db --> Pg[(PostgreSQL)]
    Ctrl --> Out[JSON response or problem response]
```

`ProblemResponse` is the single error shape. It follows RFC 7807 and uses `application/problem+json`. Business failures are thrown as `BusinessException` in the service layer and converted by the exception middleware.

---

## 5. Authentication and account flow

Accounts use ASP.NET Identity. Registration and verification are phone-first, with optional email verification. Access tokens are short-lived; refresh tokens rotate and reuse is detected.

```mermaid
sequenceDiagram
    participant U as User
    participant API as API
    participant ID as ASP.NET Identity
    participant DB as PostgreSQL
    participant SMS as SMS provider

    U->>API: POST /api/v1/auth/register
    API->>ID: create account with role
    API->>DB: store hashed OTP
    API->>SMS: send OTP
    U->>API: POST /api/v1/auth/verify-otp
    API->>DB: verify hashed OTP
    U->>API: POST /api/v1/auth/login
    API->>ID: check password and lockout
    API-->>U: access token and refresh token
    U->>API: POST /api/v1/auth/refresh
    API->>DB: rotate refresh token and detect reuse
    API-->>U: new token pair
```

Security behavior in this flow:

- Unverified accounts cannot log in.
- Deactivated accounts are blocked at login and refresh time.
- Password reset revokes refresh tokens.
- OTP codes and refresh tokens are stored hashed.
- Authentication endpoints are rate limited.

---

## 6. Features implemented so far

```mermaid
flowchart LR
    P1[Phase 1<br/>Foundation and authentication] --> P2[Phase 2<br/>Reference data and admin]
    P2 --> P3[Phase 3<br/>Nurse profile and verification]
    P3 --> P4[Phase 4<br/>Patient profiles]
    P4 --> P5[Phase 5<br/>Care requests and discovery]
    P5 --> P6[Phase 6<br/>Subscriptions and quotas]
```

| Phase | Scope | Status |
|---|---|---|
| 1 | Identity roles, registration, OTP, login, refresh, password reset, audit, rate limiting | Complete |
| 2 | Governorates, cities, specialties, services, admin reference management, cached public lists | Complete |
| 3 | Nurse profiles, documents, verification, services, areas, rates, availability, public directory | Complete |
| 4 | Patient profiles, ownership isolation, archive, medical documents, encrypted care notes | Complete |
| 5 | Care requests, supporting documents, expired request job, nurse discovery, gender rule | Complete |
| 6 | Subscriptions and offer quotas | Next |
| 7 | Care offers | Planned |
| 8 | Accept offer and bookings | Planned |
| 9 | Chat and notifications | Planned |
| 10 | Payments and settlements | Planned |
| 11 | Reviews, complaints, and admin reports | Planned |

---

## 7. Data model overview

The database is managed by EF Core migrations. The current model contains 21 domain tables after Phase 5.

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : has
    USERS ||--o{ OTP_CODES : has
    USERS ||--o{ AUDIT_LOGS : acts_in
    USERS ||--o{ FILES : owns

    GOVERNORATES ||--o{ CITIES : contains
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : groups
    SERVICES ||--o{ SERVICE_SPECIALTIES : belongs_to

    USERS ||--o| NURSE_PROFILES : is_a_nurse
    GOVERNORATES ||--o{ NURSE_PROFILES : based_in
    SPECIALTIES ||--o{ NURSE_PROFILES : specializes_in
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : uploads
    NURSE_PROFILES ||--o{ NURSE_SERVICES : offers
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : covers
    NURSE_PROFILES ||--o{ NURSE_RATES : prices
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : works_on

    USERS ||--o{ PATIENT_PROFILES : manages
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : has

    USERS ||--o{ CARE_REQUESTS : creates
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : is_cared_in
    SPECIALTIES ||--o{ CARE_REQUESTS : requires
    SERVICES ||--o{ CARE_REQUESTS : requires
    GOVERNORATES ||--o{ CARE_REQUESTS : located_in
    CITIES ||--o{ CARE_REQUESTS : located_in
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : attaches
    FILES ||--o{ REQUEST_DOCUMENTS : stored_as
    FILES ||--o{ NURSE_DOCUMENTS : stored_as
    FILES ||--o{ PATIENT_DOCUMENTS : stored_as
```

Key modeling choices:

- Business services use `ApplicationDbContext` directly.
- Private files are referenced through join tables, never duplicated.
- `CareRequests` uses a row version for optimistic concurrency. On PostgreSQL this maps to the `xmin` system column; on SQLite tests it is a plain column.
- `RequestDocuments` uses a composite primary key of `RequestId` and `FileId`.
- `PlatformSettings` is a string key/value table seeded idempotently on startup.

---

## 8. Care request lifecycle

A care request starts as `Open`. It can be edited or cancelled by its owner only while it is still open. A background job expires requests when their expiry time passes.

```mermaid
stateDiagram-v2
    [*] --> Open: client publishes
    Open --> Open: client edits
    Open --> Cancelled: client cancels
    Open --> Expired: expiry job
    Open --> Booked: offer accepted (Phase 8)
    Booked --> Cancelled: cancellation rules (Phase 8)
    Expired --> [*]
    Cancelled --> [*]
    Booked --> [*]
```

Expiry rules:

- The setting `Request.ExpiryHoursBeforeStart` defaults to 2 hours.
- `ExpiresAt` is calculated as `StartAt - expiry hours`.
- A request must start far enough in the future to remain open until expiry.
- `ExpireRequestsJob` runs every minute and only updates rows that are still open and past their expiry time.

---

## 9. Nurse discovery and the gender rule

Discovery is server-side. Nurses only receive requests they are eligible for. The eligibility rules live in one service so discovery, and later offer submission, cannot drift apart.

```mermaid
flowchart TD
    A[Approved nurse requests discovery] --> B{Nurse approved?}
    B -- no --> X403[Forbidden or policy rejection]
    B -- yes --> C{Patient gender matches nurse gender?}
    C -- no --> X404[Not eligible]
    C -- yes --> D{Covers request city or governorate?}
    D -- no --> X404
    D -- yes --> E{Specialty and optional service match?}
    E -- no --> X404
    E -- yes --> F{Weekly availability covers request time?}
    F -- no --> X404
    F -- yes --> G{Request is open and not expired?}
    G -- no --> X404
    G -- yes --> H[Return request]
```

Important details:

- The discovery list applies status, expiry, gender, area, specialty, and service filters in SQL.
- Availability is checked in memory because weekly time ranges cannot be translated reliably across database providers.
- A direct detail request for an ineligible request returns `404 REQUEST_NOT_FOUND`. A gender mismatch can never reveal that the request exists.
- Nurse responses never include the street address, latitude, longitude, or patient name. They may include the city, governorate, gender, service details, schedule notes, and instructions.

---

## 10. Security model

The project follows OWASP Top 10 guidance and applies these rules consistently:

| Area | Rule |
|---|---|
| Access control | Deny by default. Admin routes use the `RequireAdmin` policy. Nurse discovery uses the `ApprovedNurse` policy. |
| Ownership | Services verify ownership, not only controllers. A client can only read or modify their own patients and requests. |
| Gender rule | Enforced in one eligibility service. A mismatch returns 404 on direct access. |
| PII | Nurse-facing responses hide the street address and patient name. |
| Secrets | JWT keys and connection strings live in user secrets or environment variables, never in source or logs. |
| Tokens | Access tokens are short-lived. Refresh tokens rotate and are stored hashed. |
| OTP | Codes are hashed, single-use, and rate limited. |
| Validation | All field errors are aggregated into one `VALIDATION_ERROR` response. |
| Audit | Admin and security-sensitive actions are written to the audit log. |
| Errors | The API returns one problem-response shape and never leaks internal SQL or provider details. |

---

## 11. Project structure

```text
NursingMarketplace.sln.slnx
├── NursingMarketplace.Api
│   ├── Authentication      JWT bearer events
│   ├── Authorization       Policies and handlers
│   ├── Configuration       Startup configuration validation
│   ├── Controllers         Versioned /api/v1 endpoints
│   ├── Data                Startup migration and seeding
│   ├── Extensions          Service registration
│   ├── HostedServices      Background jobs
│   ├── Middleware          Global exception handling
│   ├── RateLimiting        Authentication rate limits
│   ├── Swagger             OpenAPI setup and error examples
│   └── Validation          Problem response factories
├── NursingMarketplace.Business
│   ├── Common              Errors, validation, clock, pagination, roles
│   ├── data                DbContext, seeders, design-time factory
│   ├── Dtos                Request and response contracts
│   ├── Entities            Domain entities
│   ├── Enums               Shared enumerations
│   ├── Migrations          EF Core migrations
│   ├── Options             Typed configuration
│   └── Services            Business logic and interfaces
└── NursingMarketplace.Tests
    ├── TestHost.cs         SQLite in-memory host and fakes
    └── *Tests.cs           Service, authorization, and response tests
```

---

## 12. Testing strategy

Tests are fast, deterministic, and service-focused.

- xUnit runs against a real EF Core model backed by SQLite in-memory.
- `TestHost` builds the service container, creates the schema, seeds roles and reference data, and seeds platform settings.
- `FakeClock` controls time for expiry and OTP tests.
- `CapturingSmsSender` captures OTP messages without sending anything.
- `FakeCurrentUser` drives authorization-sensitive services.
- Reference data is seeded automatically, so tests are self-contained.

Test coverage currently includes:

- Registration, OTP, login, refresh-token rotation, password reset, and lockout.
- Reference data caching and admin management.
- Nurse profile, verification, file upload, and public directory.
- Patient profile ownership, archive, documents, and encrypted notes.
- Care request create, validation, update, cancel, documents, and expiry.
- Discovery filtering by gender, area, service, specialty, and availability.
- The dedicated gender-rule suite, which runs on every build.
- Authorization metadata and response-shape guards.

Run all tests:

```bash
dotnet test NursingMarketplace.sln.slnx --nologo
```

---

## 13. Running locally

### Prerequisites

- .NET 10 SDK
- Docker Desktop
- The development database container `nursing-marketplace-db` on port `5433`

### Commands

```bash
# Restore and build
dotnet build NursingMarketplace.sln.slnx --nologo

# Run tests
dotnet test NursingMarketplace.sln.slnx --nologo

# Start the development database
docker start nursing-marketplace-db

# Apply migrations
dotnet ef database update \
  --project NursingMarketplace.Business \
  --startup-project NursingMarketplace.Api

# Add a migration
dotnet ef migrations add <MigrationName> \
  --project NursingMarketplace.Business \
  --startup-project NursingMarketplace.Api \
  --output-dir Migrations

# Run the API
dotnet run --project NursingMarketplace.Api --launch-profile http
```

Local endpoints:

| Endpoint | Purpose |
|---|---|
| `http://localhost:5028/swagger` | Interactive API documentation |
| `http://localhost:5028/health` | Database health check |
| `http://localhost:5028/api/v1/...` | Versioned API routes |

Secrets are managed with user secrets. Do not print or commit them.

---

## 14. What comes next

### Next milestone

**Phase 6: Subscriptions and offer quotas**

- Admin-configurable plans.
- Free, monthly, and yearly quotas.
- A quota engine that Phase 7 will call before accepting an offer.

### Remaining phases

| Order | Phase | Outcome |
|---|---|---|
| 1 | Phase 7 | Nurses submit offers with price, unit, and availability |
| 2 | Phase 8 | Client accepts an offer and a booking is created |
| 3 | Phase 9 | Chat and notifications between clients and nurses |
| 4 | Phase 10 | Payments and settlements |
| 5 | Phase 11 | Reviews, complaints, and admin reports |

### Open gaps outside the phase plan

- Patient addresses.
- Endpoint-level integration tests, in addition to the current service-level tests.

---

## 15. Where to read more

| Document | Contents |
|---|---|
| `AGENTS.md` | Engineering rules, architecture constraints, security checklist, and current status |
| `docs/user-stories.md` | Phases, endpoints, acceptance criteria, and layer-by-layer build checklist |
| `docs/database-schema.md` | Tables, columns, relationships, and indexes per phase |
| `docs/erd.md` | Entity relationship diagrams per phase |
| `docs/project-overview.md` | Product context, users, services, and business model |
