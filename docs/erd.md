# Nursing Marketplace — ERD (grows phase by phase)

*Each phase has its own diagram. **Phase N = everything from Phase N−1 + what Phase N adds.** The Phase 11 diagram is the final model.*
*Only keys and a few key columns are shown. Full columns are in `database-schema.md`.*

**How to read the diagrams**
- The first column of every **new** entity carries the comment `NEW in phase N`, so you can spot what was added.
- In the diagram source, a `%% NEW in phase N` comment line sits above each relationship added in that phase (the table above each diagram lists them too).
- `||--o{` one-to-many · `||--o|` one-to-zero-or-one · `PK` primary key · `FK` foreign key.
- Diagrams use Mermaid (GitHub, GitLab, VS Code preview, Notion, mermaid.live). For the big ones, open in mermaid.live and zoom.

## Growth at a Glance

| Phase | Name | Migration | New entities | Total entities |
|---|---|---|---|---|
| 1 | Foundation & Authentication | `InitialCreate` → `Phase01_Reliability` | 4 | 4 |
| 2 | Reference Data & Admin Basics | `Phase02_Reference` | 5 | 9 |
| 3 | Nurse Profile & Verification | `Phase03_NurseProfile` | 7 | 16 |
| 4 | Patient Profiles | `Phase04_Patients` | 2 | 18 |
| 5 | Care Requests & Discovery | `Phase05_Requests` | 3 | 21 |
| 6 | Subscriptions & Offer Quotas | `Phase06_Subscriptions` | 3 | 24 |
| 7 | Offers | `Phase07_Offers` | 1 | 25 |
| 8 | Accept Offer & Bookings | `Phase08_Bookings` | 1 | 26 |
| 9 | Chat & Notifications | `Phase09_Chat` | 2 | 28 |
| 10 | Payments | `Phase10_Payments` | 4 | 32 |
| 11 | Reviews, Complaints & Admin Reports | `Phase11_ReviewsComplaints` | 4 | 36 |

---

## Phase 1 — Foundation & Authentication

*Users can register and log in. Security tables exist.*

**Total entities after this phase: 4 domain entities** (plus 6 ASP.NET Identity framework tables omitted from the diagram)

| 🆕 New entities in this phase |
|---|
| `USERS`, `REFRESH_TOKENS`, `OTP_CODES`, `AUDIT_LOGS` |

> ASP.NET Identity adds `AspNetRoles`, `AspNetRoleClaims`, `AspNetUserClaims`, `AspNetUserLogins`, `AspNetUserRoles`, and `AspNetUserTokens`. Roles are stored there, so `USERS` has no `Role` column.

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `USERS` → `REFRESH_TOKENS` | has (one-to-many) |
| `USERS` → `OTP_CODES` | has (one-to-many) |
| `USERS` → `AUDIT_LOGS` | acts in (one-to-many) |

```mermaid
erDiagram
    %% NEW in phase 1
    USERS ||--o{ REFRESH_TOKENS : "has"
    %% NEW in phase 1
    USERS ||--o{ OTP_CODES : "has"
    %% NEW in phase 1
    USERS ||--o{ AUDIT_LOGS : "acts in"

    USERS {
        guid Id PK "NEW in phase 1"
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK "NEW in phase 1"
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK "NEW in phase 1"
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK "NEW in phase 1"
        guid ActorUserId FK
        string Action
    }
```

---

## Phase 2 — Reference Data & Admin Basics

*Lookup lists (places, specialties, services) that every later phase points to.*

**Total entities after this phase: 9**

| 🆕 New entities in this phase |
|---|
| `GOVERNORATES`, `CITIES`, `SPECIALTIES`, `SERVICES`, `SERVICE_SPECIALTIES` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `GOVERNORATES` → `CITIES` | contains (one-to-many) |
| `SPECIALTIES` → `SERVICE_SPECIALTIES` | groups (one-to-many) |
| `SERVICES` → `SERVICE_SPECIALTIES` | belongs to (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    %% NEW in phase 2
    GOVERNORATES ||--o{ CITIES : "contains"
    %% NEW in phase 2
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    %% NEW in phase 2
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK "NEW in phase 2"
    }
    CITIES {
        int Id PK "NEW in phase 2"
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK "NEW in phase 2"
    }
    SERVICES {
        int Id PK "NEW in phase 2"
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK "NEW in phase 2"
        int SpecialtyId PK
    }
```

---

## Phase 3 — Nurse Profile & Verification

*Nurses get a profile, documents, rates, and availability. File storage starts.*

**Total entities after this phase: 16**

| 🆕 New entities in this phase |
|---|
| `FILES`, `NURSE_PROFILES`, `NURSE_DOCUMENTS`, `NURSE_SERVICES`, `NURSE_SERVICE_AREAS`, `NURSE_RATES`, `NURSE_AVAILABILITY` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `USERS` → `FILES` | owns (one-to-many) |
| `USERS` → `NURSE_PROFILES` | is a nurse (one-to-one at most) |
| `GOVERNORATES` → `NURSE_PROFILES` | based in (one-to-many) |
| `SPECIALTIES` → `NURSE_PROFILES` | specializes in (one-to-many) |
| `NURSE_PROFILES` → `NURSE_DOCUMENTS` | uploads (one-to-many) |
| `FILES` → `NURSE_DOCUMENTS` | stored as (one-to-many) |
| `NURSE_PROFILES` → `NURSE_SERVICES` | offers (one-to-many) |
| `SERVICES` → `NURSE_SERVICES` | offered by (one-to-many) |
| `NURSE_PROFILES` → `NURSE_SERVICE_AREAS` | covers (one-to-many) |
| `CITIES` → `NURSE_SERVICE_AREAS` | covered by (one-to-many) |
| `NURSE_PROFILES` → `NURSE_RATES` | prices (one-to-many) |
| `NURSE_PROFILES` → `NURSE_AVAILABILITY` | works on (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    %% NEW in phase 3
    USERS ||--o{ FILES : "owns"
    %% NEW in phase 3
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    %% NEW in phase 3
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    %% NEW in phase 3
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    %% NEW in phase 3
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    %% NEW in phase 3
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    %% NEW in phase 3
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    %% NEW in phase 3
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    %% NEW in phase 3
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    %% NEW in phase 3
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    %% NEW in phase 3
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    %% NEW in phase 3
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK "NEW in phase 3"
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK "NEW in phase 3"
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK "NEW in phase 3"
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK "NEW in phase 3"
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK "NEW in phase 3"
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK "NEW in phase 3"
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK "NEW in phase 3"
        guid NurseProfileId FK
        int DayOfWeek
    }
```

---

## Phase 4 — Patient Profiles

*Clients manage the people they request care for.*

**Total entities after this phase: 18**

| 🆕 New entities in this phase |
|---|
| `PATIENT_PROFILES`, `PATIENT_DOCUMENTS` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `USERS` → `PATIENT_PROFILES` | manages (one-to-many) |
| `PATIENT_PROFILES` → `PATIENT_DOCUMENTS` | has (one-to-many) |
| `FILES` → `PATIENT_DOCUMENTS` | stored as (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    %% NEW in phase 4
    USERS ||--o{ PATIENT_PROFILES : "manages"
    %% NEW in phase 4
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    %% NEW in phase 4
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK "NEW in phase 4"
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK "NEW in phase 4"
        guid PatientProfileId FK
        guid FileId FK
    }
```

---

## Phase 5 — Care Requests & Discovery

*Clients publish requests. Platform settings start.*

**Total entities after this phase: 21**

| 🆕 New entities in this phase |
|---|
| `CARE_REQUESTS`, `REQUEST_DOCUMENTS`, `PLATFORM_SETTINGS` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `USERS` → `CARE_REQUESTS` | creates (one-to-many) |
| `PATIENT_PROFILES` → `CARE_REQUESTS` | is cared in (one-to-many) |
| `SPECIALTIES` → `CARE_REQUESTS` | requires (one-to-many) |
| `SERVICES` → `CARE_REQUESTS` | requires (one-to-many) |
| `GOVERNORATES` → `CARE_REQUESTS` | located in (one-to-many) |
| `CITIES` → `CARE_REQUESTS` | located in (one-to-many) |
| `CARE_REQUESTS` → `REQUEST_DOCUMENTS` | attaches (one-to-many) |
| `FILES` → `REQUEST_DOCUMENTS` | stored as (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    %% NEW in phase 5
    USERS ||--o{ CARE_REQUESTS : "creates"
    %% NEW in phase 5
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    %% NEW in phase 5
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    %% NEW in phase 5
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    %% NEW in phase 5
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    %% NEW in phase 5
    CITIES ||--o{ CARE_REQUESTS : "located in"
    %% NEW in phase 5
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    %% NEW in phase 5
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK
        guid PatientProfileId FK
        guid FileId FK
    }
    CARE_REQUESTS {
        guid Id PK "NEW in phase 5"
        guid ClientUserId FK
        guid PatientProfileId FK
        int SpecialtyId FK
        int ServiceId FK
        int GovernorateId FK
        int CityId FK
        string PatientGender
        string Status
        datetime ExpiresAt
    }
    REQUEST_DOCUMENTS {
        guid RequestId PK "NEW in phase 5"
        guid FileId PK
    }
    PLATFORM_SETTINGS {
        string Key PK "NEW in phase 5"
        string Value
    }
```

---

## Phase 6 — Subscriptions & Offer Quotas

*Plans, nurse subscriptions, and quota usage.*

**Total entities after this phase: 24**

| 🆕 New entities in this phase |
|---|
| `SUBSCRIPTION_PLANS`, `NURSE_SUBSCRIPTIONS`, `OFFER_USAGE` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `SUBSCRIPTION_PLANS` → `NURSE_SUBSCRIPTIONS` | bought as (one-to-many) |
| `NURSE_PROFILES` → `NURSE_SUBSCRIPTIONS` | holds (one-to-many) |
| `NURSE_SUBSCRIPTIONS` → `OFFER_USAGE` | consumes (one-to-many) |
| `NURSE_PROFILES` → `OFFER_USAGE` | uses (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    USERS ||--o{ CARE_REQUESTS : "creates"
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    CITIES ||--o{ CARE_REQUESTS : "located in"
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"
    %% NEW in phase 6
    SUBSCRIPTION_PLANS ||--o{ NURSE_SUBSCRIPTIONS : "bought as"
    %% NEW in phase 6
    NURSE_PROFILES ||--o{ NURSE_SUBSCRIPTIONS : "holds"
    %% NEW in phase 6
    NURSE_SUBSCRIPTIONS ||--o{ OFFER_USAGE : "consumes"
    %% NEW in phase 6
    NURSE_PROFILES ||--o{ OFFER_USAGE : "uses"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK
        guid PatientProfileId FK
        guid FileId FK
    }
    CARE_REQUESTS {
        guid Id PK
        guid ClientUserId FK
        guid PatientProfileId FK
        int SpecialtyId FK
        int ServiceId FK
        int GovernorateId FK
        int CityId FK
        string PatientGender
        string Status
        datetime ExpiresAt
    }
    REQUEST_DOCUMENTS {
        guid RequestId PK
        guid FileId PK
    }
    PLATFORM_SETTINGS {
        string Key PK
        string Value
    }
    SUBSCRIPTION_PLANS {
        int Id PK "NEW in phase 6"
        int OfferQuota
        bool IsUnlimited
        bool IsFree
    }
    NURSE_SUBSCRIPTIONS {
        guid Id PK "NEW in phase 6"
        guid NurseProfileId FK
        int PlanId FK
        string Status
    }
    OFFER_USAGE {
        guid Id PK "NEW in phase 6"
        guid NurseSubscriptionId FK
        guid NurseProfileId FK
        guid OfferId
        string PeriodKey
    }
```

---

## Phase 7 — Offers

*Nurses submit offers on requests. Quota usage now links to the offer.*

**Total entities after this phase: 25**

| 🆕 New entities in this phase |
|---|
| `OFFERS` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `CARE_REQUESTS` → `OFFERS` | receives (one-to-many) |
| `NURSE_PROFILES` → `OFFERS` | submits (one-to-many) |
| `OFFERS` → `OFFER_USAGE` | counted by (one-to-one at most) |

> ✏️ **Change to an existing table:** `OFFER_USAGE.OfferId` existed since Phase 6 as a plain column. In Phase 7 (after `OFFERS` exists) the migration adds the foreign key to `OFFERS`.

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    USERS ||--o{ CARE_REQUESTS : "creates"
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    CITIES ||--o{ CARE_REQUESTS : "located in"
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"
    SUBSCRIPTION_PLANS ||--o{ NURSE_SUBSCRIPTIONS : "bought as"
    NURSE_PROFILES ||--o{ NURSE_SUBSCRIPTIONS : "holds"
    NURSE_SUBSCRIPTIONS ||--o{ OFFER_USAGE : "consumes"
    NURSE_PROFILES ||--o{ OFFER_USAGE : "uses"
    %% NEW in phase 7
    CARE_REQUESTS ||--o{ OFFERS : "receives"
    %% NEW in phase 7
    NURSE_PROFILES ||--o{ OFFERS : "submits"
    %% NEW in phase 7
    OFFERS ||--o| OFFER_USAGE : "counted by"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK
        guid PatientProfileId FK
        guid FileId FK
    }
    CARE_REQUESTS {
        guid Id PK
        guid ClientUserId FK
        guid PatientProfileId FK
        int SpecialtyId FK
        int ServiceId FK
        int GovernorateId FK
        int CityId FK
        string PatientGender
        string Status
        datetime ExpiresAt
    }
    REQUEST_DOCUMENTS {
        guid RequestId PK
        guid FileId PK
    }
    PLATFORM_SETTINGS {
        string Key PK
        string Value
    }
    SUBSCRIPTION_PLANS {
        int Id PK
        int OfferQuota
        bool IsUnlimited
        bool IsFree
    }
    NURSE_SUBSCRIPTIONS {
        guid Id PK
        guid NurseProfileId FK
        int PlanId FK
        string Status
    }
    OFFER_USAGE {
        guid Id PK
        guid NurseSubscriptionId FK
        guid NurseProfileId FK
        guid OfferId FK
        string PeriodKey
    }
    OFFERS {
        guid Id PK "NEW in phase 7"
        guid CareRequestId FK
        guid NurseProfileId FK
        decimal Price
        string Status
    }
```

---

## Phase 8 — Accept Offer & Bookings

*An accepted offer becomes a booking. MVP point.*

**Total entities after this phase: 26**

| 🆕 New entities in this phase |
|---|
| `BOOKINGS` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `CARE_REQUESTS` → `BOOKINGS` | becomes (one-to-one at most) |
| `OFFERS` → `BOOKINGS` | accepted into (one-to-one at most) |
| `USERS` → `BOOKINGS` | books as client (one-to-many) |
| `NURSE_PROFILES` → `BOOKINGS` | serves in (one-to-many) |
| `PATIENT_PROFILES` → `BOOKINGS` | is cared in (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    USERS ||--o{ CARE_REQUESTS : "creates"
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    CITIES ||--o{ CARE_REQUESTS : "located in"
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"
    SUBSCRIPTION_PLANS ||--o{ NURSE_SUBSCRIPTIONS : "bought as"
    NURSE_PROFILES ||--o{ NURSE_SUBSCRIPTIONS : "holds"
    NURSE_SUBSCRIPTIONS ||--o{ OFFER_USAGE : "consumes"
    NURSE_PROFILES ||--o{ OFFER_USAGE : "uses"
    CARE_REQUESTS ||--o{ OFFERS : "receives"
    NURSE_PROFILES ||--o{ OFFERS : "submits"
    OFFERS ||--o| OFFER_USAGE : "counted by"
    %% NEW in phase 8
    CARE_REQUESTS ||--o| BOOKINGS : "becomes"
    %% NEW in phase 8
    OFFERS ||--o| BOOKINGS : "accepted into"
    %% NEW in phase 8
    USERS ||--o{ BOOKINGS : "books as client"
    %% NEW in phase 8
    NURSE_PROFILES ||--o{ BOOKINGS : "serves in"
    %% NEW in phase 8
    PATIENT_PROFILES ||--o{ BOOKINGS : "is cared in"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK
        guid PatientProfileId FK
        guid FileId FK
    }
    CARE_REQUESTS {
        guid Id PK
        guid ClientUserId FK
        guid PatientProfileId FK
        int SpecialtyId FK
        int ServiceId FK
        int GovernorateId FK
        int CityId FK
        string PatientGender
        string Status
        datetime ExpiresAt
    }
    REQUEST_DOCUMENTS {
        guid RequestId PK
        guid FileId PK
    }
    PLATFORM_SETTINGS {
        string Key PK
        string Value
    }
    SUBSCRIPTION_PLANS {
        int Id PK
        int OfferQuota
        bool IsUnlimited
        bool IsFree
    }
    NURSE_SUBSCRIPTIONS {
        guid Id PK
        guid NurseProfileId FK
        int PlanId FK
        string Status
    }
    OFFER_USAGE {
        guid Id PK
        guid NurseSubscriptionId FK
        guid NurseProfileId FK
        guid OfferId FK
        string PeriodKey
    }
    OFFERS {
        guid Id PK
        guid CareRequestId FK
        guid NurseProfileId FK
        decimal Price
        string Status
    }
    BOOKINGS {
        guid Id PK "NEW in phase 8"
        guid CareRequestId FK
        guid OfferId FK
        guid ClientUserId FK
        guid NurseProfileId FK
        guid PatientProfileId FK
        string Status
    }
```

---

## Phase 9 — Chat & Notifications

*Chat per booking and in-app notifications.*

**Total entities after this phase: 28**

| 🆕 New entities in this phase |
|---|
| `CHAT_MESSAGES`, `NOTIFICATIONS` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `BOOKINGS` → `CHAT_MESSAGES` | has chat (one-to-many) |
| `USERS` → `CHAT_MESSAGES` | sends (one-to-many) |
| `FILES` → `CHAT_MESSAGES` | attached to (one-to-many) |
| `USERS` → `NOTIFICATIONS` | receives (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    USERS ||--o{ CARE_REQUESTS : "creates"
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    CITIES ||--o{ CARE_REQUESTS : "located in"
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"
    SUBSCRIPTION_PLANS ||--o{ NURSE_SUBSCRIPTIONS : "bought as"
    NURSE_PROFILES ||--o{ NURSE_SUBSCRIPTIONS : "holds"
    NURSE_SUBSCRIPTIONS ||--o{ OFFER_USAGE : "consumes"
    NURSE_PROFILES ||--o{ OFFER_USAGE : "uses"
    CARE_REQUESTS ||--o{ OFFERS : "receives"
    NURSE_PROFILES ||--o{ OFFERS : "submits"
    OFFERS ||--o| OFFER_USAGE : "counted by"
    CARE_REQUESTS ||--o| BOOKINGS : "becomes"
    OFFERS ||--o| BOOKINGS : "accepted into"
    USERS ||--o{ BOOKINGS : "books as client"
    NURSE_PROFILES ||--o{ BOOKINGS : "serves in"
    PATIENT_PROFILES ||--o{ BOOKINGS : "is cared in"
    %% NEW in phase 9
    BOOKINGS ||--o{ CHAT_MESSAGES : "has chat"
    %% NEW in phase 9
    USERS ||--o{ CHAT_MESSAGES : "sends"
    %% NEW in phase 9
    FILES ||--o{ CHAT_MESSAGES : "attached to"
    %% NEW in phase 9
    USERS ||--o{ NOTIFICATIONS : "receives"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK
        guid PatientProfileId FK
        guid FileId FK
    }
    CARE_REQUESTS {
        guid Id PK
        guid ClientUserId FK
        guid PatientProfileId FK
        int SpecialtyId FK
        int ServiceId FK
        int GovernorateId FK
        int CityId FK
        string PatientGender
        string Status
        datetime ExpiresAt
    }
    REQUEST_DOCUMENTS {
        guid RequestId PK
        guid FileId PK
    }
    PLATFORM_SETTINGS {
        string Key PK
        string Value
    }
    SUBSCRIPTION_PLANS {
        int Id PK
        int OfferQuota
        bool IsUnlimited
        bool IsFree
    }
    NURSE_SUBSCRIPTIONS {
        guid Id PK
        guid NurseProfileId FK
        int PlanId FK
        string Status
    }
    OFFER_USAGE {
        guid Id PK
        guid NurseSubscriptionId FK
        guid NurseProfileId FK
        guid OfferId FK
        string PeriodKey
    }
    OFFERS {
        guid Id PK
        guid CareRequestId FK
        guid NurseProfileId FK
        decimal Price
        string Status
    }
    BOOKINGS {
        guid Id PK
        guid CareRequestId FK
        guid OfferId FK
        guid ClientUserId FK
        guid NurseProfileId FK
        guid PatientProfileId FK
        string Status
    }
    CHAT_MESSAGES {
        guid Id PK "NEW in phase 9"
        guid BookingId FK
        guid SenderUserId FK
        guid FileId FK
        datetime ReadAt
    }
    NOTIFICATIONS {
        guid Id PK "NEW in phase 9"
        guid UserId FK
        bool IsRead
    }
```

---

## Phase 10 — Payments

*Payments, webhooks, refunds, and nurse settlements.*

**Total entities after this phase: 32**

| 🆕 New entities in this phase |
|---|
| `PAYMENTS`, `PAYMENT_EVENTS`, `REFUNDS`, `SETTLEMENTS` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `BOOKINGS` → `PAYMENTS` | paid by (one-to-many) |
| `NURSE_SUBSCRIPTIONS` → `PAYMENTS` | paid by (one-to-many) |
| `USERS` → `PAYMENTS` | pays (one-to-many) |
| `PAYMENTS` → `PAYMENT_EVENTS` | confirmed by (one-to-many) |
| `PAYMENTS` → `REFUNDS` | refunded by (one-to-many) |
| `BOOKINGS` → `SETTLEMENTS` | settled by (one-to-one at most) |
| `NURSE_PROFILES` → `SETTLEMENTS` | is owed (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    USERS ||--o{ CARE_REQUESTS : "creates"
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    CITIES ||--o{ CARE_REQUESTS : "located in"
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"
    SUBSCRIPTION_PLANS ||--o{ NURSE_SUBSCRIPTIONS : "bought as"
    NURSE_PROFILES ||--o{ NURSE_SUBSCRIPTIONS : "holds"
    NURSE_SUBSCRIPTIONS ||--o{ OFFER_USAGE : "consumes"
    NURSE_PROFILES ||--o{ OFFER_USAGE : "uses"
    CARE_REQUESTS ||--o{ OFFERS : "receives"
    NURSE_PROFILES ||--o{ OFFERS : "submits"
    OFFERS ||--o| OFFER_USAGE : "counted by"
    CARE_REQUESTS ||--o| BOOKINGS : "becomes"
    OFFERS ||--o| BOOKINGS : "accepted into"
    USERS ||--o{ BOOKINGS : "books as client"
    NURSE_PROFILES ||--o{ BOOKINGS : "serves in"
    PATIENT_PROFILES ||--o{ BOOKINGS : "is cared in"
    BOOKINGS ||--o{ CHAT_MESSAGES : "has chat"
    USERS ||--o{ CHAT_MESSAGES : "sends"
    FILES ||--o{ CHAT_MESSAGES : "attached to"
    USERS ||--o{ NOTIFICATIONS : "receives"
    %% NEW in phase 10
    BOOKINGS ||--o{ PAYMENTS : "paid by"
    %% NEW in phase 10
    NURSE_SUBSCRIPTIONS ||--o{ PAYMENTS : "paid by"
    %% NEW in phase 10
    USERS ||--o{ PAYMENTS : "pays"
    %% NEW in phase 10
    PAYMENTS ||--o{ PAYMENT_EVENTS : "confirmed by"
    %% NEW in phase 10
    PAYMENTS ||--o{ REFUNDS : "refunded by"
    %% NEW in phase 10
    BOOKINGS ||--o| SETTLEMENTS : "settled by"
    %% NEW in phase 10
    NURSE_PROFILES ||--o{ SETTLEMENTS : "is owed"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK
        guid PatientProfileId FK
        guid FileId FK
    }
    CARE_REQUESTS {
        guid Id PK
        guid ClientUserId FK
        guid PatientProfileId FK
        int SpecialtyId FK
        int ServiceId FK
        int GovernorateId FK
        int CityId FK
        string PatientGender
        string Status
        datetime ExpiresAt
    }
    REQUEST_DOCUMENTS {
        guid RequestId PK
        guid FileId PK
    }
    PLATFORM_SETTINGS {
        string Key PK
        string Value
    }
    SUBSCRIPTION_PLANS {
        int Id PK
        int OfferQuota
        bool IsUnlimited
        bool IsFree
    }
    NURSE_SUBSCRIPTIONS {
        guid Id PK
        guid NurseProfileId FK
        int PlanId FK
        string Status
    }
    OFFER_USAGE {
        guid Id PK
        guid NurseSubscriptionId FK
        guid NurseProfileId FK
        guid OfferId FK
        string PeriodKey
    }
    OFFERS {
        guid Id PK
        guid CareRequestId FK
        guid NurseProfileId FK
        decimal Price
        string Status
    }
    BOOKINGS {
        guid Id PK
        guid CareRequestId FK
        guid OfferId FK
        guid ClientUserId FK
        guid NurseProfileId FK
        guid PatientProfileId FK
        string Status
    }
    CHAT_MESSAGES {
        guid Id PK
        guid BookingId FK
        guid SenderUserId FK
        guid FileId FK
        datetime ReadAt
    }
    NOTIFICATIONS {
        guid Id PK
        guid UserId FK
        bool IsRead
    }
    PAYMENTS {
        guid Id PK "NEW in phase 10"
        guid BookingId FK
        guid NurseSubscriptionId FK
        guid PayerUserId FK
        string Purpose
        string Status
        decimal Amount
    }
    PAYMENT_EVENTS {
        guid Id PK "NEW in phase 10"
        guid PaymentId FK
        string ProviderEventId
    }
    REFUNDS {
        guid Id PK "NEW in phase 10"
        guid PaymentId FK
        decimal Amount
    }
    SETTLEMENTS {
        guid Id PK "NEW in phase 10"
        guid BookingId FK
        guid NurseProfileId FK
        decimal NetAmount
        string Status
    }
```

---

## Phase 11 — Reviews, Complaints & Admin Reports

*Trust and moderation. The model is complete.*

**Total entities after this phase: 36**

| 🆕 New entities in this phase |
|---|
| `REVIEWS`, `REVIEW_REPORTS`, `COMPLAINTS`, `COMPLAINT_COMMENTS` |

| 🆕 New relationships in this phase | Meaning |
|---|---|
| `BOOKINGS` → `REVIEWS` | reviewed by (one-to-many) |
| `USERS` → `REVIEWS` | writes (one-to-many) |
| `REVIEWS` → `REVIEW_REPORTS` | reported by (one-to-many) |
| `USERS` → `REVIEW_REPORTS` | reports (one-to-many) |
| `BOOKINGS` → `COMPLAINTS` | complained about (one-to-many) |
| `USERS` → `COMPLAINTS` | files (one-to-many) |
| `COMPLAINTS` → `COMPLAINT_COMMENTS` | discusses (one-to-many) |
| `USERS` → `COMPLAINT_COMMENTS` | writes (one-to-many) |

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    USERS ||--o{ CARE_REQUESTS : "creates"
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    CITIES ||--o{ CARE_REQUESTS : "located in"
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"
    SUBSCRIPTION_PLANS ||--o{ NURSE_SUBSCRIPTIONS : "bought as"
    NURSE_PROFILES ||--o{ NURSE_SUBSCRIPTIONS : "holds"
    NURSE_SUBSCRIPTIONS ||--o{ OFFER_USAGE : "consumes"
    NURSE_PROFILES ||--o{ OFFER_USAGE : "uses"
    CARE_REQUESTS ||--o{ OFFERS : "receives"
    NURSE_PROFILES ||--o{ OFFERS : "submits"
    OFFERS ||--o| OFFER_USAGE : "counted by"
    CARE_REQUESTS ||--o| BOOKINGS : "becomes"
    OFFERS ||--o| BOOKINGS : "accepted into"
    USERS ||--o{ BOOKINGS : "books as client"
    NURSE_PROFILES ||--o{ BOOKINGS : "serves in"
    PATIENT_PROFILES ||--o{ BOOKINGS : "is cared in"
    BOOKINGS ||--o{ CHAT_MESSAGES : "has chat"
    USERS ||--o{ CHAT_MESSAGES : "sends"
    FILES ||--o{ CHAT_MESSAGES : "attached to"
    USERS ||--o{ NOTIFICATIONS : "receives"
    BOOKINGS ||--o{ PAYMENTS : "paid by"
    NURSE_SUBSCRIPTIONS ||--o{ PAYMENTS : "paid by"
    USERS ||--o{ PAYMENTS : "pays"
    PAYMENTS ||--o{ PAYMENT_EVENTS : "confirmed by"
    PAYMENTS ||--o{ REFUNDS : "refunded by"
    BOOKINGS ||--o| SETTLEMENTS : "settled by"
    NURSE_PROFILES ||--o{ SETTLEMENTS : "is owed"
    %% NEW in phase 11
    BOOKINGS ||--o{ REVIEWS : "reviewed by"
    %% NEW in phase 11
    USERS ||--o{ REVIEWS : "writes"
    %% NEW in phase 11
    REVIEWS ||--o{ REVIEW_REPORTS : "reported by"
    %% NEW in phase 11
    USERS ||--o{ REVIEW_REPORTS : "reports"
    %% NEW in phase 11
    BOOKINGS ||--o{ COMPLAINTS : "complained about"
    %% NEW in phase 11
    USERS ||--o{ COMPLAINTS : "files"
    %% NEW in phase 11
    COMPLAINTS ||--o{ COMPLAINT_COMMENTS : "discusses"
    %% NEW in phase 11
    USERS ||--o{ COMPLAINT_COMMENTS : "writes"

    USERS {
        guid Id PK
        string FullName
        string PhoneNumber
        string Email
        bool IsActive
    }
    REFRESH_TOKENS {
        guid Id PK
        guid UserId FK
    }
    OTP_CODES {
        guid Id PK
        guid UserId FK
        string Purpose
    }
    AUDIT_LOGS {
        guid Id PK
        guid ActorUserId FK
        string Action
    }
    GOVERNORATES {
        int Id PK
    }
    CITIES {
        int Id PK
        int GovernorateId FK
    }
    SPECIALTIES {
        int Id PK
    }
    SERVICES {
        int Id PK
    }
    SERVICE_SPECIALTIES {
        int ServiceId PK
        int SpecialtyId PK
    }
    FILES {
        guid Id PK
        guid OwnerUserId FK
        string Purpose
    }
    NURSE_PROFILES {
        guid Id PK
        guid UserId FK
        int SpecialtyId FK
        int GovernorateId FK
        string Gender
        string Status
    }
    NURSE_DOCUMENTS {
        guid Id PK
        guid NurseProfileId FK
        guid FileId FK
        string Type
    }
    NURSE_SERVICES {
        guid NurseProfileId PK
        int ServiceId PK
    }
    NURSE_SERVICE_AREAS {
        guid NurseProfileId PK
        int CityId PK
    }
    NURSE_RATES {
        guid Id PK
        guid NurseProfileId FK
        string ServiceType
        decimal Price
    }
    NURSE_AVAILABILITY {
        guid Id PK
        guid NurseProfileId FK
        int DayOfWeek
    }
    PATIENT_PROFILES {
        guid Id PK
        guid ClientUserId FK
        string Gender
    }
    PATIENT_DOCUMENTS {
        guid Id PK
        guid PatientProfileId FK
        guid FileId FK
    }
    CARE_REQUESTS {
        guid Id PK
        guid ClientUserId FK
        guid PatientProfileId FK
        int SpecialtyId FK
        int ServiceId FK
        int GovernorateId FK
        int CityId FK
        string PatientGender
        string Status
        datetime ExpiresAt
    }
    REQUEST_DOCUMENTS {
        guid RequestId PK
        guid FileId PK
    }
    PLATFORM_SETTINGS {
        string Key PK
        string Value
    }
    SUBSCRIPTION_PLANS {
        int Id PK
        int OfferQuota
        bool IsUnlimited
        bool IsFree
    }
    NURSE_SUBSCRIPTIONS {
        guid Id PK
        guid NurseProfileId FK
        int PlanId FK
        string Status
    }
    OFFER_USAGE {
        guid Id PK
        guid NurseSubscriptionId FK
        guid NurseProfileId FK
        guid OfferId FK
        string PeriodKey
    }
    OFFERS {
        guid Id PK
        guid CareRequestId FK
        guid NurseProfileId FK
        decimal Price
        string Status
    }
    BOOKINGS {
        guid Id PK
        guid CareRequestId FK
        guid OfferId FK
        guid ClientUserId FK
        guid NurseProfileId FK
        guid PatientProfileId FK
        string Status
    }
    CHAT_MESSAGES {
        guid Id PK
        guid BookingId FK
        guid SenderUserId FK
        guid FileId FK
        datetime ReadAt
    }
    NOTIFICATIONS {
        guid Id PK
        guid UserId FK
        bool IsRead
    }
    PAYMENTS {
        guid Id PK
        guid BookingId FK
        guid NurseSubscriptionId FK
        guid PayerUserId FK
        string Purpose
        string Status
        decimal Amount
    }
    PAYMENT_EVENTS {
        guid Id PK
        guid PaymentId FK
        string ProviderEventId
    }
    REFUNDS {
        guid Id PK
        guid PaymentId FK
        decimal Amount
    }
    SETTLEMENTS {
        guid Id PK
        guid BookingId FK
        guid NurseProfileId FK
        decimal NetAmount
        string Status
    }
    REVIEWS {
        guid Id PK "NEW in phase 11"
        guid BookingId FK
        guid ReviewerUserId FK
        guid RevieweeUserId FK
        string Direction
        int Rating
    }
    REVIEW_REPORTS {
        guid Id PK "NEW in phase 11"
        guid ReviewId FK
        guid ReporterUserId FK
    }
    COMPLAINTS {
        guid Id PK "NEW in phase 11"
        guid BookingId FK
        guid FiledByUserId FK
        guid AgainstUserId FK
        guid AssignedAdminId FK
        string Status
    }
    COMPLAINT_COMMENTS {
        guid Id PK "NEW in phase 11"
        guid ComplaintId FK
        guid AuthorUserId FK
    }
```

---

## Final Model — Names Only (compact overview)

The whole system with relationships only, for a quick look at how everything connects.

```mermaid
erDiagram
    USERS ||--o{ REFRESH_TOKENS : "has"
    USERS ||--o{ OTP_CODES : "has"
    USERS ||--o{ AUDIT_LOGS : "acts in"
    GOVERNORATES ||--o{ CITIES : "contains"
    SPECIALTIES ||--o{ SERVICE_SPECIALTIES : "groups"
    SERVICES ||--o{ SERVICE_SPECIALTIES : "belongs to"
    USERS ||--o{ FILES : "owns"
    USERS ||--o| NURSE_PROFILES : "is a nurse"
    GOVERNORATES ||--o{ NURSE_PROFILES : "based in"
    SPECIALTIES ||--o{ NURSE_PROFILES : "specializes in"
    NURSE_PROFILES ||--o{ NURSE_DOCUMENTS : "uploads"
    FILES ||--o{ NURSE_DOCUMENTS : "stored as"
    NURSE_PROFILES ||--o{ NURSE_SERVICES : "offers"
    SERVICES ||--o{ NURSE_SERVICES : "offered by"
    NURSE_PROFILES ||--o{ NURSE_SERVICE_AREAS : "covers"
    CITIES ||--o{ NURSE_SERVICE_AREAS : "covered by"
    NURSE_PROFILES ||--o{ NURSE_RATES : "prices"
    NURSE_PROFILES ||--o{ NURSE_AVAILABILITY : "works on"
    USERS ||--o{ PATIENT_PROFILES : "manages"
    PATIENT_PROFILES ||--o{ PATIENT_DOCUMENTS : "has"
    FILES ||--o{ PATIENT_DOCUMENTS : "stored as"
    USERS ||--o{ CARE_REQUESTS : "creates"
    PATIENT_PROFILES ||--o{ CARE_REQUESTS : "is cared in"
    SPECIALTIES ||--o{ CARE_REQUESTS : "requires"
    SERVICES ||--o{ CARE_REQUESTS : "requires"
    GOVERNORATES ||--o{ CARE_REQUESTS : "located in"
    CITIES ||--o{ CARE_REQUESTS : "located in"
    CARE_REQUESTS ||--o{ REQUEST_DOCUMENTS : "attaches"
    FILES ||--o{ REQUEST_DOCUMENTS : "stored as"
    SUBSCRIPTION_PLANS ||--o{ NURSE_SUBSCRIPTIONS : "bought as"
    NURSE_PROFILES ||--o{ NURSE_SUBSCRIPTIONS : "holds"
    NURSE_SUBSCRIPTIONS ||--o{ OFFER_USAGE : "consumes"
    NURSE_PROFILES ||--o{ OFFER_USAGE : "uses"
    CARE_REQUESTS ||--o{ OFFERS : "receives"
    NURSE_PROFILES ||--o{ OFFERS : "submits"
    OFFERS ||--o| OFFER_USAGE : "counted by"
    CARE_REQUESTS ||--o| BOOKINGS : "becomes"
    OFFERS ||--o| BOOKINGS : "accepted into"
    USERS ||--o{ BOOKINGS : "books as client"
    NURSE_PROFILES ||--o{ BOOKINGS : "serves in"
    PATIENT_PROFILES ||--o{ BOOKINGS : "is cared in"
    BOOKINGS ||--o{ CHAT_MESSAGES : "has chat"
    USERS ||--o{ CHAT_MESSAGES : "sends"
    FILES ||--o{ CHAT_MESSAGES : "attached to"
    USERS ||--o{ NOTIFICATIONS : "receives"
    BOOKINGS ||--o{ PAYMENTS : "paid by"
    NURSE_SUBSCRIPTIONS ||--o{ PAYMENTS : "paid by"
    USERS ||--o{ PAYMENTS : "pays"
    PAYMENTS ||--o{ PAYMENT_EVENTS : "confirmed by"
    PAYMENTS ||--o{ REFUNDS : "refunded by"
    BOOKINGS ||--o| SETTLEMENTS : "settled by"
    NURSE_PROFILES ||--o{ SETTLEMENTS : "is owed"
    BOOKINGS ||--o{ REVIEWS : "reviewed by"
    USERS ||--o{ REVIEWS : "writes"
    REVIEWS ||--o{ REVIEW_REPORTS : "reported by"
    USERS ||--o{ REVIEW_REPORTS : "reports"
    BOOKINGS ||--o{ COMPLAINTS : "complained about"
    USERS ||--o{ COMPLAINTS : "files"
    COMPLAINTS ||--o{ COMPLAINT_COMMENTS : "discusses"
    USERS ||--o{ COMPLAINT_COMMENTS : "writes"
```

> `PLATFORM_SETTINGS` has no relationships. It stores admin-editable configuration (commission, expiry hours, quota timezone, etc.).

## Main Business Flow

```mermaid
flowchart LR
    C[Client] -->|owns| P[Patient Profile]
    P -->|gender copied to| R[Care Request]
    N[Approved Nurse] -->|submits, uses quota| O[Offer]
    R --> O
    O -->|accepted| B[Booking]
    B --> CH[Chat]
    B --> PAY[Payment]
    PAY --> S[Settlement to Nurse]
    B --> RV[Review]
    B --> CP[Complaint]
```
