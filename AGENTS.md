# AGENTS.md

Instructions for AI agents working in this repository.

## 1. Project Description

Nursing Marketplace is a home-nursing marketplace for Egypt. Clients discover nurses, request care, and book visits/shifts; nurses manage profiles and offers; admins manage reference data, users, and platform operations. The backend is Arabic/English-ready (`PreferredLanguage ar|en`) with English API messages for now.

## 2. Technology Stack

| Area | Technology |
|---|---|
| Runtime | .NET 10 |
| API | ASP.NET Core controllers, Swagger/OpenAPI, JWT Bearer, rate limiting |
| Business layer | C# services, EF Core 10, ASP.NET Identity |
| Database | PostgreSQL 18 (development), EF Core migrations |
| Tests | xUnit, SQLite in-memory, fake clock/SMS |
| Auth | ASP.NET Identity, JWT access tokens, rotating refresh tokens, phone/email OTP |
| Caching | `IMemoryCache` for public reference lists |
| Local API | `http://localhost:5028`, Swagger at `/swagger`, health at `/health` |
| Dev database | Docker container `nursing-marketplace-db`, host port `5433` |

## 3. Solution Structure

```
NursingMarketplace.sln.slnx
├── NursingMarketplace.Api         Presentation: HTTP, middleware, Identity/JWT, Swagger, seed
├── NursingMarketplace.Business    Entities, DbContext, migrations, DTOs, services, business rules
└── NursingMarketplace.Tests       xUnit service-level tests (SQLite in-memory)
```

Dependency direction is always `Api -> Business`. Never add a Business -> Api reference. There is no Domain project.

| Project | Contains | Must not contain |
|---|---|---|
| `NursingMarketplace.Api` | Controllers, `Program.cs` composition root, middleware, filters/factories, auth events, rate limiting, Swagger, health checks, startup migration/seed | Business rules, inline request/response behavior in `Program.cs`, direct `DbContext` queries |
| `NursingMarketplace.Business` | Entities, enums, `ApplicationDbContext`, EF config, migrations, DTOs, services/interfaces, options, `BusinessException`, provider abstractions | ASP.NET types (`HttpContext`, `IActionResult`, `StatusCodes`) |
| `NursingMarketplace.Tests` | Service tests, SQLite `TestHost`, fakes | Production behavior changes |

Important directories:

- `NursingMarketplace.Api/Controllers` - versioned `/api/v1/...` endpoints.
- `NursingMarketplace.Api/Middleware` - global exception-to-`ProblemResponse` mapping.
- `NursingMarketplace.Api/Authentication` - JWT bearer setup and challenge/forbidden events.
- `NursingMarketplace.Api/Authorization` - authorization policies.
- `NursingMarketplace.Api/Configuration` - startup configuration validation.
- `NursingMarketplace.Api/Extensions` - service-registration and startup extension methods.
- `NursingMarketplace.Api/RateLimiting` - rate-limit policies and rejection responses.
- `NursingMarketplace.Api/Swagger` - Swagger setup and per-operation error examples.
- `NursingMarketplace.Api/Validation` - model-state and manual problem-response factories.
- `NursingMarketplace.Api/Data/SeedAdmin.cs` - initial admin bootstrap.
- `NursingMarketplace.Api/Data/DatabaseInitializationExtensions.cs` - startup migration/seed orchestration.
- `NursingMarketplace.Business/data` - `ApplicationDbContext`, design-time factory, reference seeders.
- `NursingMarketplace.Business/Common` - `BusinessException`, `ValidationCollector`, `RequestValidator`, `IClock`, `Pagination`, `AppRoles`, `AppPolicies`.
- `NursingMarketplace.Business/Services` and `Services/Abstractions` - business logic and interfaces.
- `NursingMarketplace.Business/Migrations` - all schema migrations.
- `docs/` - product context and the implementation plan.

## 4. Source of Truth

Before implementing anything:

1. Read `docs/user-stories.md` for the current phase stories, endpoints, and acceptance criteria.
2. Read `docs/database-schema.md` and `docs/erd.md` for tables and relationships.
3. Read `docs/project-overview.md` only when product/business context is needed.
4. Inspect existing code for the closest pattern before creating a new one.

`docs/user-stories.md` wins over assumptions. If the docs are ambiguous, ask instead of inventing a contract.

## 5. Agent Workflow

### Implementation order

Implement one layer at a time, in this order:

1. **Data** - entities, enums, EF configuration, migration, seed data.
2. **Services** - interfaces, business logic, validation, audit, caching.
3. **Controllers** - routes, authorization, OpenAPI metadata, DTO wiring.
4. **Tests** - service tests, authorization metadata tests, regression coverage.
5. **Verification** - build, tests, migration apply, live smoke test when endpoints changed.

Do not jump ahead and implement the whole phase before verifying. Keep changes small and layer-focused.

### Reuse existing patterns

- Throw `BusinessException` from services; one middleware converts it to `ProblemResponse`.
- Collect all validation errors with `ValidationCollector`; do not short-circuit on the first error.
- Use `RequestValidator` helpers for names, phones, emails, passwords, OTPs, and pagination input.
- Use `IClock.UtcNow`; never call `DateTime.UtcNow` directly in business code.
- Use `IAuditService.LogAsync` for every admin/security-sensitive action.
- Use `PagedResponse<T>` with `Pagination.Normalize` (default 20, max 50).
- Return `ProblemResponse` for errors and `MessageResponse` for simple success messages.
- Use `AppRoles` and `AppPolicies` constants instead of string literals.
- Add XML documentation to public DTOs and controller actions so OpenAPI stays complete.
- Keep EF provider-neutral; use LINQ and parameterized queries. No raw SQL unless unavoidable.

### Architecture rules

- Business services use `ApplicationDbContext` directly; there is no repository layer.
- Api controllers do not query the database directly.
- Public lists hide inactive reference rows; admin lists include them.
- Seed data must be idempotent and safe to run on every startup and in tests.
- Any operation changing more than one table uses a transaction.
- Admin mutations invalidate the relevant `IMemoryCache` keys.
- Add a migration for every model change, then apply it to the dev database.
- Never edit an existing migration that has already been applied; create a new one.

### Program.cs composition

- Treat `Program.cs` as a composition root: create the builder, call service-registration extensions, keep middleware order explicit, run the app.
- Do not keep inline request/response behavior in `Program.cs`; that includes auth challenge/forbidden handlers, model-state factories, rate-limit rejection writers, Swagger setup, configuration validation, and migration/seed logic.
- Put cross-cutting HTTP behavior in `Api/Middleware`.
- Put MVC action/model-state behavior in `Api/Validation` or a named ASP.NET Core factory.
- Put JWT challenge/forbidden behavior in `Api/Authentication` as `JwtBearerEvents`.
- Put rate-limit policies and rejection responses in `Api/RateLimiting`.
- Put DI/configuration helpers in `Api/Extensions`.
- Put authorization policy registration in `Api/Authorization`.
- Put Swagger setup and operation filters in `Api/Swagger`.
- Put startup data initialization in `Api/Data`.
- Keep `app.Use...` middleware ordering visible in `Program.cs`; do not hide it behind a single pipeline extension.
- Prefer named extension methods over large inline lambdas. A `Program.cs` block should normally be a single named call.

### Error response documentation

- The shared `ProblemResponse` schema must not define a global `code` example such as `VALIDATION_ERROR`; it makes every Swagger error response look identical.
- Document the actual stable `code` values for every status on every controller action, for example `400 VALIDATION_ERROR`, `409 USER_EXISTS`, or `429 OTP_COOLDOWN`.
- Describe error responses as `application/problem+json`, matching the middleware and JWT/rate-limit writers.
- Write manual error responses through `ProblemResponseWriter` so status, content type, and schema stay consistent. Framework-generated 404/405/415-style responses are normalized by `UseStatusCodeProblemResponses`.
- Give every documented error response a per-operation example. Use `ProblemResponseExampleAttribute` with `ProblemResponseExampleFilter`; do not rely on generic schema examples.
- Standard global codes are `UNAUTHORIZED` `401`, `FORBIDDEN` `403`, `RATE_LIMITED` `429`, and `INTERNAL_ERROR` `500`.
- Do not return bare `Unauthorized()` from controllers; return a `ProblemResponse`-shaped 401 so docs and runtime agree.
- When a service adds or changes an error code, update the controller XML response text and its Swagger example in the same change.

### Avoid

- Reformatting unrelated files or renaming existing APIs without being asked.
- Adding a new package when the current stack already solves the problem.
- Introducing a second error shape, validation approach, or pagination shape.
- Bypassing authorization with client-supplied roles or IDs.
- Logging secrets, tokens, OTP codes, passwords, or unnecessary personal data.
- Committing `bin/`, `obj/`, local settings, logs, or secrets.

## 6. Commit Policy

**Never commit unless the user explicitly asks.** When asked:

- Do **not** create one large commit for an entire phase.
- Split work into small commits by layer, in order: **data -> services -> controllers -> tests**.
- Keep each commit focused and reviewable. Do not mix unrelated fixes.
- Each commit should build; a block may include the minimum wiring needed to compile.
- Stage only the files belonging to that block. Inspect `git status`, `git diff`, and recent `git log` first.
- Never commit generated files, secrets, local overrides, or personal IDE settings.
- Do not use `git commit --amend`, force-push, or skip hooks unless the user explicitly asks.

### Commit message style

Use Conventional Commits with imperative subjects and layer scopes:

- `feat(data): ...`
- `feat(services): ...`
- `feat(api): ...`
- `test: ...`
- `fix: ...`
- `refactor: ...`
- `chore: ...`
- `docs: ...`
- `security: ...`

Rules:

- Subject line is short and imperative (for example, `feat(api): expose specialty endpoints`).
- Add a body with bullet points for behavior, migrations, and security notes when useful.
- Do **not** use phase numbers or the word "phase" in commit messages.
- Use feature-based names: `add nurse profile entities`, not `phase 3 data`.
- Tests can be a separate commit after the implementation blocks.
- Security hardening gets its own `security:` or `fix:` commit when it is not part of the feature.

Example sequence for a feature:

```
feat(data): add nurse profile entities and migration
feat(services): implement nurse profile workflow
feat(api): expose nurse profile endpoints
test: cover nurse profile workflow and authorization
```

### Pull requests

- Summarize what changed, why, and how it was verified.
- Include the test command and result.
- Call out migrations, config changes, and security-sensitive behavior.
- Link the related issue or story.
- Keep PRs focused; do not bundle multiple unrelated phases.

## 7. Security Principles (OWASP Top 10)

Apply these rules to every change.

### A01 - Broken Access Control

- Deny by default. Every admin route uses `[Authorize(Policy = AppPolicies.RequireAdmin)]`.
- Enforce ownership and role checks in services, not only in controllers.
- Never trust `userId`, `role`, or `actorId` from the request body; use `ICurrentUser`.
- Prevent self-destructive admin actions (for example, an admin cannot deactivate themselves).
- Return `401` for missing/invalid tokens and `403` for insufficient permissions.

### A02 - Cryptographic Failures

- Store secrets only in user secrets or environment variables; never in source or logs.
- Keep `Jwt:Key` at least 32 bytes; never reuse production secrets in tests.
- Hash refresh tokens and OTP codes; never store raw tokens/codes.
- Use HTTPS outside local development.
- Do not invent custom cryptography; use the existing `TokenHasher`, Identity, and JWT utilities.

### A03 - Injection

- Use EF Core LINQ/parameterized queries; avoid raw SQL.
- Validate and normalize every input with `RequestValidator`.
- Avoid string-concatenated SQL, shell commands, or dynamic filters from user input.
- Keep error messages free of internal SQL/provider details.

### A04 - Insecure Design

- Keep business rules in services and enforce state transitions in one place.
- Apply rate limiting to authentication and OTP endpoints.
- Apply least privilege to roles and admin operations.
- Design for abuse cases: repeated OTP requests, refresh-token reuse, self-deactivation, enumeration.
- Aggregate validation errors instead of leaking which check failed first.

### A05 - Security Misconfiguration

- Never enable detailed exception pages or stack traces in production.
- Keep Swagger enabled only in development.
- Configure CORS explicitly when a frontend is added; do not use `AllowAnyOrigin` with credentials.
- Use a least-privilege database account in deployed environments.
- Do not ship default admin passwords; require configuration through secrets.

### A06 - Vulnerable and Outdated Components

- Before adding a package, check whether an existing dependency covers the need.
- Keep NuGet packages current and review `NU1902`/`NU1903` warnings.
- Do not add abandoned or unmaintained packages.
- Do not suppress vulnerability warnings without a documented reason.

### A07 - Identification and Authentication Failures

- Use ASP.NET Identity lockout and password rules; do not bypass them.
- Verify phone/email via OTP before allowing protected flows.
- Rotate refresh tokens, detect reuse, and revoke all tokens on password reset or deactivation.
- Block deactivated accounts at login and refresh time.
- Do not reveal whether an account exists in password-reset or resend-OTP responses.

### A08 - Software and Data Integrity Failures

- Treat webhooks and payment callbacks as untrusted until signature verification is added.
- Use locked dependency versions and trusted package sources.
- Do not deserialize untrusted data into executable types.
- Keep migrations and seed data deterministic and reviewed.

### A09 - Security Logging and Monitoring Failures

- Audit admin actions, authentication events, verification changes, and deactivations.
- Use structured logs; never log passwords, OTP codes, access/refresh tokens, or full PII.
- Keep health checks working; add monitoring/alerting when deployment infrastructure exists.
- Do not swallow exceptions silently in security-sensitive paths.

### A10 - Server-Side Request Forgery (SSRF)

- Never fetch a URL supplied by a user without validation.
- If outbound HTTP is introduced (payments, maps, notifications), use an allowlist of hosts and schemes.
- Do not expose internal service URLs in responses or logs.
- Block redirects to private/internal address ranges when outbound requests become dynamic.

## 8. Definition of Done

A change is done only when:

- [ ] Acceptance criteria from `docs/user-stories.md` are implemented.
- [ ] Validation aggregates all field errors into one `VALIDATION_ERROR` response.
- [ ] Authorization is enforced with the correct role/policy.
- [ ] Audit logging is added for admin/security-sensitive actions.
- [ ] A migration exists and has been applied if the schema changed.
- [ ] Endpoints and DTOs appear in OpenAPI with XML documentation.
- [ ] Documented error codes and per-operation examples match the services.
- [ ] `Program.cs` contains no inline request/response behavior; cross-cutting logic lives in middleware, filters, events, handlers, or extensions.
- [ ] Service tests cover success, validation, authorization, and important edge cases.
- [ ] `dotnet build` succeeds.
- [ ] `dotnet test` passes.
- [ ] No secrets, tokens, OTP codes, or sensitive data were added to code or logs.
- [ ] Unrelated files were not reformatted or modified.

## 9. Current Status

### Completed

- [x] Solution structure: Api, Business, Tests; `Api -> Business` dependency.
- [x] PostgreSQL + EF Core setup, migrations, design-time factory, health check.
- [x] Swagger/OpenAPI with JWT bearer support and XML comments.
- [x] Identity with `Client`, `Nurse`, `Admin` roles.
- [x] Registration, phone/email OTP verification, resend cooldown.
- [x] Login, logout, JWT access tokens, rotating refresh tokens, reuse detection.
- [x] Account lockout, unverified-account blocking, inactive-account blocking.
- [x] Forgot/reset password with OTP and token revocation.
- [x] Account profile read/update and self-deactivation.
- [x] Admin creation and initial admin seeding.
- [x] Audit logging and consistent RFC 7807 error responses.
- [x] Rate limiting for authentication endpoints.
- [x] Reference entities: governorates, cities, specialties, services, service-specialty links.
- [x] Idempotent seed: 27 governorates, main cities, 8 specialties, 6 services.
- [x] Cached public reference endpoints; inactive rows hidden.
- [x] Admin reference management: specialties, services, governorate/city activation.
- [x] Admin user directory, detail, activation, deactivation, refresh-token revocation.
- [x] `RequireAdmin` policy across admin routes.
- [x] Nurse profiles, verification, files, and eligibility.
- [x] Patient profiles with ownership isolation, archive, medical documents, and encrypted care notes.
- [x] Care requests: create, list, detail, update, cancel, and supporting documents.
- [x] Nurse discovery with gender, area, specialty/service, and availability filters; nurse view hides street address and patient name.
- [x] Gender matching enforced in one eligibility service; mismatched direct access returns 404.
- [x] Platform settings with seeded `Request.ExpiryHoursBeforeStart` and a background expiry job.
- [x] Subscription plans, nurse subscriptions, Free-plan bootstrap on approval, and admin manual grants.
- [x] Offer quota engine with daily/per-subscription periods, Cairo reset, snapshots, and expiry job.
- [x] Care offers: submit with quota consumption, duplicate guard, edit/withdraw, nurse offer list, client comparison/sorting/rejection, and closing on request cancel/expiry.
- [x] Bookings: transactional offer acceptance, booking lifecycle (start, dual completion confirmation, cancel), overlap guard, auto-confirm job, patient document access for booked nurse, and suspension flagging for admin review.
- [x] Chat: party-only booking messages, newest-first cursor paging, read receipts, chat attachments, read-only after `Chat.ReadOnlyAfterDays`, and REST plus SignalR chat hub.
- [x] Notifications: persisted Arabic/English notifications, list/unread-count/read endpoints, SignalR notification hub, and batch new-request notifier job.
- [x] Payments: `IPaymentProvider` with Fake and Paymob implementations, booking checkout, signed idempotent webhooks, payment history, admin partial/full refunds, free-window auto refunds, subscription checkout activation, booking settlements with commission snapshots, admin settlement tracking, and admin platform settings.
- [x] Service-level tests, authorization metadata tests, and response-shape tests (195 tests passing).

### Not started

- [ ] Patient addresses.
- [ ] Reviews and ratings.
- [ ] Endpoint-level integration tests.

## 10. Commands

```bash
# Build
dotnet build NursingMarketplace.sln.slnx --nologo

# Test
dotnet test NursingMarketplace.sln.slnx --nologo

# Add migration
dotnet ef migrations add <MigrationName> \
  --project NursingMarketplace.Business \
  --startup-project NursingMarketplace.Api \
  --output-dir Migrations

# Apply migrations (requires ConnectionStrings__DefaultConnection)
dotnet ef database update \
  --project NursingMarketplace.Business \
  --startup-project NursingMarketplace.Api

# Run API
dotnet run --project NursingMarketplace.Api --launch-profile http
```

Local development notes:

- Secrets are managed with user secrets. Do not print or commit their values.
- The development database runs in Docker container `nursing-marketplace-db` on port `5433`.
- If PostgreSQL is needed and the container is stopped, start Docker and run:
  `docker start nursing-marketplace-db`.
- API URLs: `http://localhost:5028`, `/swagger`, `/health`.
- Tests use SQLite in-memory through `TestHost` and seed reference data automatically.
