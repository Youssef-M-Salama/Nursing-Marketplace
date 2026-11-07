# Nursing Marketplace — Project Overview

## 1. Project Description

A digital marketplace that connects patients and their representatives with professional nurses who provide nursing and home-care services across Egypt.

The platform allows patients to publish care requests, receive offers from nurses, compare profiles and prices, and book the most suitable nurse.

It also provides nurses with an opportunity to find work, offer their services, manage bookings, and communicate with patients.

**Main idea:** One platform where patients can find nurses and nurses can find work.

## 2. Project Objectives

- Make finding professional nurses easier.
- Give nurses more opportunities to find work.
- Provide a transparent way to compare nurses and offers.
- Support different home-care and nursing services.
- Improve trust through professional verification.
- Keep communication and booking transactions inside the platform.
- Build a scalable platform that can expand across Egypt.

## 3. Target Market

**Initial target market:** Egypt.

The platform is designed to support different governorates, with the possibility of launching gradually by area.

### Main users

| User | Responsibility |
|---|---|
| Patient | Requests nursing services |
| Patient Representative | Creates requests on behalf of a patient |
| Nurse | Provides services and submits offers |
| Admin | Manages and monitors the platform |

## 4. Nursing Services

The platform supports three main service models:

1. **Hourly Visits:** A nurse provides care for a specified number of hours.
2. **Long Shifts:** For example, 8-hour, 12-hour, or 24-hour shifts.
3. **Live-in / Long-term Care:** Continuous or recurring nursing care.

### Suggested Nursing Specialties

| Specialty | Description |
|---|---|
| Geriatric Nursing | Nursing care for elderly patients |
| Medical-Surgical Nursing | Medical and post-surgical care |
| Pediatric Nursing | Nursing care for children |
| Maternal & Neonatal Nursing | Care for mothers and newborns |
| Critical Care & Emergency Nursing | Critical and emergency nursing care |
| Community & Family Health Nursing | Family and community healthcare |
| Psychiatric & Mental Health Nursing | Mental health nursing |
| Other Specializations | Dialysis, oncology, operating-room nursing, etc. |

*This is a proposed platform classification, not a confirmed official Egyptian licensing taxonomy.*

## 5. Core Platform Features

### 5.1 Authentication & Accounts

- Register and log in.
- Support different user roles.
- Manage account information.
- Password recovery.
- Secure authentication and authorization.

### 5.2 Nurse Profiles

Each nurse can create a professional profile containing:

- Full name and contact information.
- Gender and profile picture.
- Education and qualifications.
- Nursing specialty.
- Experience.
- Training and certificates.
- Professional license and relevant documents.
- Services offered.
- Availability and working schedule.
- Governorate, location, and service area.
- Pricing.
- Professional biography.

**Verification process:**

`Pending → Under Review → Approved / Rejected → Suspended`

Nurses must be reviewed and approved by the administration before offering services.

### 5.3 Patient Profiles

- Create and manage patient profiles.
- Allow a representative to manage a patient's requests.
- Store necessary patient information.
- Specify relevant care requirements.

The account owner and the actual patient may be different people.

### 5.4 Care Requests

Patients or their representatives can publish nursing requests.

A request may contain:

- Patient information.
- Required service and specialty.
- Required qualifications.
- Patient gender.
- Location and address.
- Date and time.
- Duration and schedule.
- Budget.
- Additional instructions.
- Optional supporting documents.

### 5.5 Nurse Discovery & Offers

The marketplace follows this workflow:

1. Patient publishes a care request.
2. Eligible nurses discover the request.
3. Nurses submit offers.
4. Patient compares offers and nurse profiles.
5. Patient accepts one offer.
6. A booking is created.

An offer may contain:

- Proposed price.
- Pricing unit (hour, visit, shift, day, or month).
- Nurse experience.
- Availability.
- Short introduction.
- Additional notes.

### 5.6 Subscriptions & Offer Limits

The proposed business model allows nurses to subscribe to plans that determine how many offers they can submit.

| Plan | Proposed offer limit |
|---|---|
| Free | 2 offers per day |
| Monthly | 5 or more offers |
| Yearly | Potentially unlimited offers |

The subscription system should be configurable through Admin APIs.

Admins should be able to change:

- Plan name.
- Price.
- Duration.
- Offer quota.
- Unlimited offer option.
- Plan availability.

Offer limits must not be hardcoded in the application.

### 5.7 Booking Management

After a patient accepts an offer, a booking is created.

The platform should support:

- Booking details.
- Booking status.
- Scheduled date and time.
- Communication between the parties.
- Cancellation.
- Completion confirmation.
- Reviews and complaints.

### 5.8 Real-Time Communication

Patients and nurses can communicate inside the platform.

Proposed features:

- Real-time chat.
- Text messages.
- Supported file attachments.
- Message timestamps.
- Read status.
- Booking-related notifications.

Chat should be connected to a booking to keep communication organized.

**Suggested technology:** SignalR.

### 5.9 Payments

The platform aims to keep payment transactions inside the application.

Potential features:

- Online payments.
- Payment status tracking.
- Payment history.
- Refund management.
- Booking payment records.
- Nurse settlement management.

The payment provider must be selected after checking its support for Egyptian payments and marketplace payouts.

Collecting a payment does not automatically mean the provider supports escrow or delayed nurse payouts.

### 5.10 Reviews & Ratings

After a completed booking:

- Patients can review nurses.
- Nurses can potentially review patients.
- Ratings are connected to completed bookings.
- Admins can monitor reported reviews.

### 5.11 Admin Dashboard

Admins should be able to manage the platform through administrative APIs and a dashboard.

Main responsibilities:

- Manage users and accounts.
- Review and verify nurses.
- Approve, reject, or suspend profiles.
- Manage specialties and services.
- Manage subscriptions and pricing.
- Configure offer quotas.
- Monitor requests and offers.
- Manage bookings.
- Monitor payments and refunds.
- Handle complaints and disputes.
- View reports and platform statistics.
- Review audit logs.

## 6. Important Business Rules

These rules are part of the platform's business logic and must be enforced by the backend.

### 6.1 Gender Compatibility

The platform has a mandatory gender-matching rule:

- Female nurses can serve female patients only.
- Male nurses can serve male patients only.
- Cross-gender assignments are prohibited.

**Important:** Matching depends on the actual patient receiving care, not the account owner.

Example: If a son creates a request for his mother, the system uses the mother's gender when matching nurses.

The rule must be enforced during:

- Request discovery.
- Offer submission.
- Offer acceptance.
- Booking creation.

It must not be possible to bypass this rule by modifying frontend requests or calling APIs directly.

### 6.2 Nurse Eligibility

- Only approved nurses can submit offers.
- Nurses must meet the required qualifications for the requested service.
- Nurses must satisfy the location and availability requirements.
- Suspended nurses cannot receive new bookings.

### 6.3 Offer Rules

- A nurse cannot submit duplicate active offers for the same request.
- Expired requests cannot receive offers.
- An accepted offer creates a booking.
- Other offers should be closed after an offer is accepted.

### 6.4 Subscription Rules

- Offer quotas depend on the nurse's active subscription.
- Quotas are managed dynamically by the admin.
- Usage must be tracked.
- Subscription terms should be preserved for existing subscribers when plans change.
- The quota reset timezone and cancellation rules must be defined.

### 6.5 Patient Privacy

- Only collect necessary patient information.
- Protect medical and personal data.
- Restrict access to authorized users.
- Keep sensitive documents secure.
- Obtain appropriate consent when collecting patient information.

## 7. Competitor Research

We researched Egyptian nursing and healthcare platforms to understand the existing market, their business models, and potential opportunities.

**Research limitation:** This is desk research based on publicly available websites and app listings. It is not a complete hands-on test of every competitor. Some features are unclear or not publicly documented.

### 7.1 Main Competitors

#### 1. Tamreedk (تمريضك)

Website: https://tamreedk.com/

A direct competitor with a similar marketplace approach.

Publicly advertised features:

- Patients publish nursing requests.
- Nurses submit offers.
- Patients compare and negotiate.
- Live location tracking.
- In-app wallet.
- Cash payment after service using a completion code.
- Transaction tracking.

**What we learned:** Its request-and-offer workflow is especially relevant to our project.

#### 2. CURE (كيور)

Website: https://cureztyx.com/

A home healthcare and nursing platform.

Publicly advertised features:

- Nurse network.
- Professional document verification.
- Geographic matching.
- Nurse working areas and schedules.
- Home visits.
- Long shifts.
- 24-hour live-in nursing.
- Weekly and monthly care.
- Published pricing.

**What we learned:** We should pay attention to nurse verification, scheduling, and different service durations.

#### 3. 7keema (حكيمة)

A home nursing service platform.

Publicly advertised features:

- Home nursing teams.
- Different caregiver categories.
- Male and female nurse selection.
- Immediate and scheduled bookings.

**What we learned:** Gender selection and flexible booking are important considerations.

#### 4. Shiftat (شيفتات)

Website: https://shiftat.com/

A medical shift marketplace. It is not a direct home-nursing competitor, but it is a useful workflow reference.

Publicly advertised features:

- Organizations publish shifts.
- Professionals apply for shifts.
- Compare profiles, ratings, and experience.
- Specialty and date filtering.
- Secure chat after selection.

**What we learned:** Its professional shift marketplace can help us design nurse discovery and offer management.

#### 5. Nabdak (نبضك)

A home nursing service platform.

Publicly advertised services include:

- Injections and cannula.
- Wound dressing.
- Post-operative care.
- Elderly care.
- Post-ICU care.

It also advertises limited service areas and cash/e-wallet payment options.

**What we learned:** Defining services clearly and organizing service coverage are important.

#### 6. Tamreed (تمريض)

A managed home healthcare provider.

Publicly advertised services include:

- Home nursing.
- Elderly companionship.
- ICU nursing at home.
- Medical equipment.
- Physiotherapy.
- Radiology.

**What we learned:** There is demand for different types of home healthcare services beyond ordinary nursing visits.

#### 7. Hospitalia

A broader healthcare marketplace.

Publicly advertised services include:

- Home nursing.
- Home doctors.
- Radiology and laboratories.
- Physiotherapy.
- Provider profiles.
- Online and cash payments.

**What we learned:** A healthcare marketplace can potentially expand into additional services in the future.

#### 8. Yosr Care (يسر كير)

A managed healthcare coordination model.

Publicly described workflow:

- Patient submits a request.
- A coordinator reviews the case and location.
- A suitable independent provider is recommended.
- Details and fees are shared.
- The service is followed up.

It also describes checking provider documents and qualifications.

**What we learned:** Human coordination and provider verification can help establish trust, especially during early operations.

#### 9. Enaya (عناية)

A home healthcare application.

Publicly advertised features include:

- Verified nurses.
- Booking and tracking.
- Nurse profiles.
- Ratings.
- Transparent pricing.
- Elderly, newborn, and post-surgery care.

Its Google Play listing showed 5K+ downloads at the time of our research. This is a rounded download band, not a measure of active users or completed bookings.

**What we learned:** Booking, tracking, and trust are important parts of the customer experience.

#### 10. Dackatra (دكاترة)

A broader healthcare marketplace with multiple medical categories and a nurse registration path.

**What we learned:** There may be opportunities to expand the platform to additional healthcare professionals later.

#### 11. B-Home by ABC Hospital

A hospital-managed home healthcare service.

**What we learned:** Hospital-backed home healthcare is another existing service model.

#### 12. Eidak (إيدك)

Not a healthcare competitor. It is a general services marketplace and a useful business-model reference.

Its marketplace approach includes:

- Customers publish tasks and budgets.
- Providers submit offers.
- Customers compare prices and profiles.
- Communication and progress tracking.
- Payment protection features advertised by the platform.

**What we learned:** Its general marketplace workflow can inspire how we organize requests, offers, communication, and transactions.

## 8. Competitor Comparison Matrix

The following matrix compares publicly advertised information, not independently verified product behavior.

### Legend

- 🟢 Publicly advertised or confirmed.
- 🟡 Partially advertised or unclear.
- ⚪ Not established in the public information we reviewed.
- 🔵 Proposed feature for our platform.

| Feature | Tamreedk | CURE | 7keema | Shiftat | Our Platform |
|---|:---:|:---:|:---:|:---:|:---:|
| Patient requests | 🟢 | 🟢 | 🟢 | 🟢 | 🔵 |
| Nurse offers | 🟢 | 🟡 | ⚪ | 🟢 | 🔵 |
| Nurse profiles | 🟢 | 🟢 | 🟡 | 🟢 | 🔵 |
| Professional verification | 🟡 | 🟢 | 🟢 | 🟡 | 🔵 |
| Home visits | 🟢 | 🟢 | 🟢 | ⚪ | 🔵 |
| Long shifts | 🟡 | 🟢 | 🟡 | 🟢 | 🔵 |
| Live-in nursing | 🟡 | 🟢 | 🟡 | ⚪ | 🔵 |
| Gender selection | ⚪ | ⚪ | 🟢 | ⚪ | 🔵 |
| Real-time chat | 🟡 | 🟡 | ⚪ | 🟢 | 🔵 |
| Ratings and reviews | 🟡 | 🟡 | 🟡 | 🟢 | 🔵 |
| Location matching | 🟢 | 🟢 | 🟡 | 🟡 | 🔵 |
| Nurse subscriptions | ⚪ | ⚪ | ⚪ | ⚪ | 🔵 |
| Dynamic offer quotas | ⚪ | ⚪ | ⚪ | ⚪ | 🔵 |
| In-app payments | 🟢 | 🟡 | 🟡 | ⚪ | 🔵 |
| Admin configuration | ⚪ | ⚪ | ⚪ | ⚪ | 🔵 |

**Important:** ⚪ means we did not establish the feature from the reviewed public information. It does not prove that the competitor does not offer it.

## 9. Competitive Positioning

Our platform aims to combine the strengths of different marketplace models.

### Main proposed differentiators

1. **Open Nurse Marketplace:** Patients publish requests and nurses compete by submitting offers.
2. **Flexible Nursing Services:** Hourly visits, long shifts, and live-in care.
3. **Professional Verification:** Manual review of nurse qualifications and documents.
4. **Strict Gender Matching:** Enforced by the backend.
5. **Dynamic Subscription Plans:** Admins can configure offer limits and subscription prices.
6. **In-App Communication:** Booking-related chat between patients and nurses.
7. **Integrated Booking and Payments:** Keep transactions and booking history inside the platform.
8. **Nationwide Direction:** Designed to support expansion across Egypt.

These are proposed product advantages. They should be validated with real patients and nurses before being treated as proven competitive advantages.

## 10. Business Model

### Proposed revenue model

The initial business model focuses on nurse subscriptions.

| Revenue Source | Description |
|---|---|
| Free Plan | Limited daily offers |
| Monthly Subscription | Higher offer quota |
| Yearly Subscription | Potentially unlimited offers |
| Future Commission | Possible percentage from completed bookings |
| Future Premium Features | Additional tools or visibility for nurses |

### Important business consideration

Subscriptions can make it harder to attract nurses if the platform does not yet have enough patient requests.

A possible launch strategy:

1. Attract and verify nurses.
2. Build patient demand.
3. Encourage successful bookings.
4. Introduce or expand paid plans as the marketplace grows.

This strategy should be tested rather than assumed.

## 11. Technical Overview

### Backend

**ASP.NET Core Web API** (`NursingMarketplace.Api` + `NursingMarketplace.Business`)

Implemented foundation: ASP.NET Identity (users/roles), JWT access + rotating refresh tokens, phone/email OTP, account management, admin creation, audit logging, ProblemDetails errors, rate limiting, health checks, Swagger/OpenAPI, and startup migrations/seeding.

The OpenAPI document is served at `/swagger/v1/swagger.json`. XML documentation from both projects is included, response DTOs declare required vs nullable fields, and operation IDs follow `Controller_Action` so the frontend can generate typed request/response objects and clients.

Responsibilities:

- Authentication and authorization.
- Business logic.
- User and nurse management.
- Patient and care request management.
- Nurse matching.
- Offer management.
- Subscription and quota management.
- Booking management.
- Payment integration.
- Admin APIs.
- Notifications.

### Frontend

**React**

Responsibilities:

- Patient interface.
- Nurse interface.
- Admin dashboard.
- Forms and profile management.
- Request discovery and offer comparison.
- Booking and chat interfaces.

### Database

PostgreSQL is used for local development (`Npgsql.EntityFrameworkCore.PostgreSQL`); EF model configuration stays provider-neutral so the final production database decision remains open. The relational schema currently manages:

- Users and roles.
- Nurse profiles and qualifications.
- Patient profiles.
- Specialties and services.
- Care requests.
- Offers.
- Subscription plans and subscriptions.
- Offer usage.
- Bookings.
- Messages.
- Payments.
- Reviews and complaints.

The final production database technology will be decided during System Design. The schema is documented in `database-schema.md` and `erd.md`.

### Cloud & Infrastructure

**AWS**

Planned responsibilities:

- Hosting the backend and frontend.
- Database hosting.
- Secure file storage.
- Application configuration.
- Logging and monitoring.
- Backups.

### Real-Time Communication

**SignalR**

Planned for:

- Real-time chat.
- Live notifications.
- Booking-related updates.

## 12. Non-Functional Considerations

The system should be designed with:

- **Security:** Protect accounts, documents, and patient data.
- **Privacy:** Restrict access to sensitive information.
- **Performance:** Keep search and booking operations responsive.
- **Scalability:** Support increasing numbers of patients and nurses.
- **Reliability:** Handle booking and payment operations safely.
- **Maintainability:** Keep the code organized and easy to extend.
- **Availability:** Make the platform dependable.
- **Usability:** Provide a clear Arabic-first experience, with English support as needed.
- **Backup & Recovery:** Protect important data against loss.

These are initial design goals. Detailed measurable requirements will be defined later.

## 13. Risks & Important Considerations

### Professional and Legal Compliance

Nursing services involve healthcare responsibilities. The platform must verify the applicable Egyptian licensing, professional registration, and service-specific requirements.

A syndicate card alone should not automatically be treated as authorization for every nursing procedure.

### Patient Safety

- Match nurses to services they are qualified to provide.
- Verify professional documents.
- Provide a way to report incidents and complaints.
- Make clear that the platform is not a substitute for emergency medical services.

### Payments

The selected payment provider must be checked for:

- Egyptian payment support.
- Refunds.
- Marketplace payouts.
- Nurse settlements.
- Transaction tracking.

### Marketplace Growth

The platform needs both sides:

- Enough verified nurses to serve patients.
- Enough patient requests to give nurses a reason to participate.

### Privacy and Security

Medical and personal information must be protected with appropriate access controls, secure storage, and clear consent procedures.

## 14. Project Development Roadmap

We will develop the project in the following phases:

1. **Discovery & Planning** — Understand the problem, users, market, competitors, and business model.
2. **Functional Requirements** — Define what the system must do.
3. **Non-Functional Requirements** — Define how securely, reliably, and efficiently it must work.
4. **System Design & Database** — Design architecture, database, APIs, and application structure.
5. **Implementation** — Build the backend, frontend, and integrations.
6. **Testing** — Verify functionality, security, performance, and reliability.
7. **Deployment & Maintenance** — Deploy to AWS, monitor the application, and release updates.

**Current stage:** Discovery & Planning.

**Next stage:** Functional Requirements.

We will work through each phase separately instead of trying to design and implement everything at once.

## 15. Research Sources

The following public websites and app listings were used as starting points for competitor research:

- Tamreedk: https://tamreedk.com/
- CURE: https://cureztyx.com/
- Shiftat: https://shiftat.com/
- 7keema: Public website and Google Play listing.
- Nabdak: Public website and app information.
- Tamreed: Public website and service information.
- Hospitalia: Public website.
- Yosr Care: Public website.
- Enaya: Google Play listing and public app information.
- Dackatra: Public website.
- B-Home: ABC Hospital service information.
- Eidak: Public website and marketplace information.

Competitor descriptions and feature comparisons reflect the information available during our research. Company-reported figures and marketing claims have not been independently audited.