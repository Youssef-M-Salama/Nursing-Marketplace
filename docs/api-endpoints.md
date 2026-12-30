# API Endpoints

Base URL (local): `http://localhost:5028`

Each endpoint below shows the full route, required authentication, the request shape, and the success response shape. Use this as a walkthrough for building and exploring the project.

## Conventions

- All routes are prefixed with `/api/v1`.
- Authenticated requests need the header `Authorization: Bearer <accessToken>`.
- Request and response bodies are JSON (`application/json`) unless noted.
- Path parameters are part of the URL. When an endpoint has both path parameters and a JSON body, the request block shows the path parameter alongside the body for readability only.
- JSON property names are camelCase.
- Enums are serialized as strings.
- Dates and times are ISO-8601 UTC strings; dates are `"yyyy-MM-dd"`; times are `"HH:mm:ss"`.
- Errors use `application/problem+json`:

```json
{
  "status": 409,
  "code": "NURSE_INVALID_STATUS",
  "title": "Invalid nurse status.",
  "detail": "A nurse profile with status 'Pending' cannot approve the profile.",
  "errors": {
    "field": ["Optional field error."]
  }
}
```

### Auth levels

- **Anonymous** - no token needed.
- **Authenticated** - any valid access token.
- **Client** - role `Client`.
- **Nurse** - role `Nurse`.
- **ApprovedNurse** - role `Nurse` and an approved nurse profile.
- **Admin** - role `Admin` (policy `RequireAdmin`).

### Enum values

```json
{
  "role": ["Client", "Nurse", "Admin"],
  "gender": ["Male", "Female"],
  "otpPurpose": ["VerifyPhone", "VerifyEmail", "ResetPassword"],
  "serviceType": ["HourlyVisit", "LongShift", "LiveIn"],
  "pricingUnit": ["Hour", "Visit", "Shift", "Day", "Month"],
  "patientRelation": ["Self", "Parent", "Spouse", "Child", "Relative", "Other"],
  "requestStatus": ["Open", "Booked", "Expired", "Cancelled"],
  "offerStatus": ["Active", "Accepted", "Rejected", "Withdrawn", "Closed", "Expired"],
  "offerSort": ["Price", "Rating", "Experience"],
  "bookingStatus": ["Confirmed", "InProgress", "Completed", "Cancelled"],
  "nurseStatus": ["Draft", "Pending", "UnderReview", "Approved", "Rejected", "Suspended"],
  "nurseDocumentType": ["License", "SyndicateCard", "Certificate", "Education", "NationalId", "Other"],
  "filePurpose": ["ProfilePicture", "NurseDocument", "MedicalDocument", "RequestDocument", "ChatAttachment"],
  "subscriptionStatus": ["PendingPayment", "Active", "Expired", "Cancelled"],
  "quotaPeriod": ["Daily", "PerSubscription"],
  "paymentPurpose": ["Booking", "Subscription"],
  "paymentStatus": ["Pending", "Paid", "Failed", "Refunded", "PartiallyRefunded"],
  "refundStatus": ["Completed"],
  "settlementStatus": ["Pending", "Paid"]
}
```

### Pagination shape

List endpoints that support paging use this envelope:

```json
{
  "items": [],
  "page": 1,
  "pageSize": 20,
  "total": 0
}
```

`page` defaults to `1`; `pageSize` defaults to `20` and is capped at `50`.

### Page index

1. [Auth](#1-auth)
2. [Account](#2-account)
3. [Reference](#3-reference)
4. [Files](#4-files)
5. [Nurse Profile](#5-nurse-profile)
6. [Nurse Discovery](#6-nurse-discovery)
7. [Patients](#7-patients)
8. [Care Requests](#8-care-requests)
9. [Offers](#9-offers)
10. [Bookings](#10-bookings)
11. [Chat](#11-chat)
12. [Notifications](#12-notifications)
13. [Subscriptions](#13-subscriptions)
14. [Admin](#14-admin)
15. [Payments and Settlements](#15-payments-and-settlements)

---

## 1. Auth

Base route: `/api/v1/auth`

All auth endpoints are anonymous and rate-limited by the `auth` policy.

---

### `POST /api/v1/auth/register`

Register a `Client` or `Nurse` account and send a phone verification OTP.

**Auth:** Anonymous

**Request**

```json
{
  "role": "Client",
  "fullName": "Nour Ahmed",
  "phone": "+201000000001",
  "email": "nour@example.com",
  "password": "password123",
  "preferredLanguage": "en"
}
```

Notes:
- `role` must be `Client` or `Nurse`.
- `phone` accepts Egyptian local format and is normalized to `+20`.
- `email` and `preferredLanguage` are optional; `preferredLanguage` defaults to `ar`.
- `password` must be at least 8 characters.

**Response `201`**

```json
{
  "userId": "3f2b1c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d",
  "otpSent": true,
  "message": "Registration successful. Verify your phone with the code sent."
}
```

---

### `POST /api/v1/auth/verify-otp`

Verify a phone, email, or password-reset OTP.

**Auth:** Anonymous

**Request**

```json
{
  "phone": "+201000000001",
  "code": "123456",
  "purpose": "VerifyPhone"
}
```

`purpose` can be `VerifyPhone`, `VerifyEmail`, or `ResetPassword`.

**Response `200`**

```json
{
  "message": "Verification successful."
}
```

---

### `POST /api/v1/auth/resend-otp`

Resend an OTP. The response never reveals whether an account exists. The same request within the cooldown window returns `429 OTP_COOLDOWN`.

**Auth:** Anonymous

**Request**

```json
{
  "phone": "+201000000001",
  "purpose": "VerifyPhone"
}
```

**Response `200`**

```json
{
  "message": "If the account exists, a code has been sent."
}
```

---

### `POST /api/v1/auth/login`

Sign in with a phone number or email and password. Returns JWT access and refresh tokens.

**Auth:** Anonymous

**Request**

```json
{
  "phoneOrEmail": "+201000000001",
  "password": "password123"
}
```

Possible failures: `401 INVALID_CREDENTIALS`, `403 ACCOUNT_INACTIVE`, `403 ACCOUNT_NOT_VERIFIED`, `423 ACCOUNT_LOCKED`.

**Response `200`**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "opaque-refresh-token",
  "accessTokenExpiresAt": "2026-12-24T12:15:00Z",
  "tokenType": "Bearer"
}
```

---

### `POST /api/v1/auth/refresh`

Rotate a refresh token and get a new access/refresh token pair. The old token is revoked; reuse is detected.

**Auth:** Anonymous

**Request**

```json
{
  "refreshToken": "opaque-refresh-token"
}
```

Possible failures: `401 INVALID_REFRESH_TOKEN`, `401 REFRESH_TOKEN_REVOKED`, `401 REFRESH_TOKEN_EXPIRED`, `403 ACCOUNT_INACTIVE`.

**Response `200`**

```json
{
  "accessToken": "eyJhbGciOiJIUzI1NiIs...",
  "refreshToken": "new-opaque-refresh-token",
  "accessTokenExpiresAt": "2026-12-24T12:30:00Z",
  "tokenType": "Bearer"
}
```

---

### `POST /api/v1/auth/logout`

Revoke a refresh token. The operation is idempotent.

**Auth:** Bearer (authenticated)

**Request**

```json
{
  "refreshToken": "opaque-refresh-token"
}
```

**Response `204`**

No body.

---

### `POST /api/v1/auth/forgot-password`

Send a password-reset OTP when the account exists, without revealing whether it exists.

**Auth:** Anonymous

**Request**

```json
{
  "phone": "+201000000001"
}
```

**Response `200`**

```json
{
  "message": "If the account exists, a reset code has been sent."
}
```

---

### `POST /api/v1/auth/reset-password`

Reset the password using a valid reset OTP. Revokes all active refresh tokens.

**Auth:** Anonymous

**Request**

```json
{
  "phone": "+201000000001",
  "code": "123456",
  "newPassword": "newpassword123"
}
```

**Response `200`**

```json
{
  "message": "Password has been reset."
}
```

---

## 2. Account

Base route: `/api/v1/account`

All account endpoints require a bearer token for any authenticated user.

---

### `GET /api/v1/account/me`

Return the authenticated user's profile.

**Auth:** Bearer (any role)

**Request:** No body.

**Response `200`**

```json
{
  "id": "3f2b1c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d",
  "fullName": "Nour Ahmed",
  "email": "nour@example.com",
  "phoneNumber": "+201000000001",
  "role": "Client",
  "isActive": true,
  "isPhoneVerified": true,
  "isEmailVerified": false,
  "preferredLanguage": "ar",
  "createdAt": "2026-12-01T09:00:00Z",
  "updatedAt": null
}
```

---

### `PUT /api/v1/account/me`

Update full name, email, and preferred language. Omit `email` to keep the current email; send an empty string to clear it. Changing the email sends a verification OTP.

**Auth:** Bearer (any role)

**Request**

```json
{
  "fullName": "Nour Ahmed Ali",
  "email": "nour.ali@example.com",
  "preferredLanguage": "en"
}
```

**Response `200`**

```json
{
  "id": "3f2b1c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d",
  "fullName": "Nour Ahmed Ali",
  "email": "nour.ali@example.com",
  "phoneNumber": "+201000000001",
  "role": "Client",
  "isActive": true,
  "isPhoneVerified": true,
  "isEmailVerified": false,
  "preferredLanguage": "en",
  "createdAt": "2026-12-01T09:00:00Z",
  "updatedAt": "2026-12-24T10:00:00Z"
}
```

---

### `DELETE /api/v1/account/me`

Deactivate the authenticated account and revoke all active refresh tokens.

**Auth:** Bearer (any role)

**Request:** No body.

**Response `204`**

No body.

---

## 3. Reference

Base route: `/api/v1/reference`

Public reference data. Responses are cached in memory and only active rows are returned.

---

### `GET /api/v1/reference/governorates`

List active governorates ordered by English name.

**Auth:** Anonymous

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": 6,
    "nameAr": "القاهرة",
    "nameEn": "Cairo"
  }
]
```

---

### `GET /api/v1/reference/governorates/{id}/cities`

List active cities for an active governorate.

**Auth:** Anonymous

**Request**

```json
{
  "id": 6
}
```

`id` is a path parameter (integer governorate identifier).

**Response `200`**

```json
[
  {
    "id": 61,
    "governorateId": 6,
    "nameAr": "مدينة نصر",
    "nameEn": "Nasr City"
  }
]
```

Returns `404 GOVERNORATE_NOT_FOUND` when the governorate is missing or inactive.

---

### `GET /api/v1/reference/specialties`

List active nursing specialties ordered by English name.

**Auth:** Anonymous

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": 1,
    "nameAr": "تمريض المسنين",
    "nameEn": "Geriatric Nursing",
    "description": null
  }
]
```

---

### `GET /api/v1/reference/services`

List active services. Optionally filter by an active specialty.

**Auth:** Anonymous

**Query (optional)**

```json
{
  "specialtyId": 1
}
```

**Response `200`**

```json
[
  {
    "id": 1,
    "nameAr": "رعاية المسنين",
    "nameEn": "Elderly Care",
    "specialtyIds": [1, 2]
  }
]
```

---

### `GET /api/v1/reference/service-types`

List supported `ServiceType` values.

**Auth:** Anonymous

**Request:** No body.

**Response `200`**

```json
["HourlyVisit", "LongShift", "LiveIn"]
```

---

## 4. Files

Base route: `/api/v1/files`

Private file upload and download. A user may download their own files; an Admin may download any file; a booked nurse may download the patient's medical documents for their booking; and a booking party may download the other party's chat attachments for that booking.

---

### `POST /api/v1/files`

Upload a PDF, JPG, or PNG file up to 10 MB.

**Auth:** Bearer (any role)

**Request**

`Content-Type: multipart/form-data`

```text
file: license.pdf (binary, PDF/JPG/PNG, max 10 MB)
purpose: NurseDocument
```

`purpose` is one of `ProfilePicture`, `NurseDocument`, `MedicalDocument`, `RequestDocument`, `ChatAttachment`.

**Response `201`**

```json
{
  "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
  "purpose": "NurseDocument",
  "fileName": "license.pdf",
  "contentType": "application/pdf",
  "sizeBytes": 245760,
  "createdAt": "2026-12-24T10:05:00Z"
}
```

---

### `GET /api/v1/files/{id}`

Download a stored file. The caller must own the file, be an Admin, be the booked nurse for a patient medical document, or be a booking party for a chat attachment.

**Auth:** Bearer (owner or Admin)

**Request**

```json
{
  "id": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d"
}
```

`id` is a path parameter (file GUID).

**Response `200`**

```text
Status: 200 OK
Content-Type: application/pdf
Content-Disposition: attachment; filename="license.pdf"
Accept-Ranges: bytes

(binary file stream)
```

Returns `403 FILE_FORBIDDEN` when the caller is neither the owner nor an Admin.

---

## 5. Nurse Profile

Base route: `/api/v1/nurse/profile`

All endpoints require role `Nurse`. The nurse profile is created separately from the user account.

---

### `POST /api/v1/nurse/profile`

Create the signed-in nurse's profile in `Draft` status.

**Auth:** Bearer (role `Nurse`)

**Request**

```json
{
  "gender": "Female",
  "birthDate": "1992-04-18",
  "profilePictureFileId": null,
  "education": "Bachelor of Nursing, Cairo University",
  "specialtyId": 1,
  "experienceYears": 6,
  "bio": "Home-care nurse with six years of ICU experience.",
  "governorateId": 1
}
```

**Response `201`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "userId": "11111111-2222-4333-8444-555555555555",
  "fullName": "Mona Hassan",
  "gender": "Female",
  "birthDate": "1992-04-18",
  "profilePictureFileId": null,
  "education": "Bachelor of Nursing, Cairo University",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض رعاية حرجة",
  "specialtyNameEn": "Critical Care",
  "experienceYears": 6,
  "bio": "Home-care nurse with six years of ICU experience.",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "status": "Draft",
  "rejectionReason": null,
  "suspensionReason": null,
  "submittedAt": null,
  "reviewedByUserId": null,
  "reviewedAt": null,
  "averageRating": 0,
  "ratingCount": 0,
  "createdAt": "2026-12-20T10:00:00Z",
  "updatedAt": null,
  "services": [],
  "serviceAreas": [],
  "rates": [],
  "availability": []
}
```

---

### `GET /api/v1/nurse/profile`

Return the signed-in nurse's full profile.

**Auth:** Bearer (role `Nurse`)

**Request:** No body.

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "userId": "11111111-2222-4333-8444-555555555555",
  "fullName": "Mona Hassan",
  "gender": "Female",
  "birthDate": "1992-04-18",
  "profilePictureFileId": null,
  "education": "Bachelor of Nursing, Cairo University",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض رعاية حرجة",
  "specialtyNameEn": "Critical Care",
  "experienceYears": 6,
  "bio": "Home-care nurse with six years of ICU experience.",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "status": "Approved",
  "rejectionReason": null,
  "suspensionReason": null,
  "submittedAt": "2026-12-20T10:30:00Z",
  "reviewedByUserId": "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee",
  "reviewedAt": "2026-12-21T09:00:00Z",
  "averageRating": 0,
  "ratingCount": 0,
  "createdAt": "2026-12-20T10:00:00Z",
  "updatedAt": "2026-12-21T09:00:00Z",
  "services": [
    { "serviceId": 1, "nameAr": "حقن وأدوية", "nameEn": "Injections & Medication" }
  ],
  "serviceAreas": [
    { "cityId": 10, "governorateId": 1, "nameAr": "مدينة نصر", "nameEn": "Nasr City" }
  ],
  "rates": [
    { "serviceType": "HourlyVisit", "pricingUnit": "Hour", "price": 150.00 }
  ],
  "availability": [
    { "dayOfWeek": 1, "startTime": "09:00:00", "endTime": "17:00:00" }
  ]
}
```

---

### `PUT /api/v1/nurse/profile`

Update the signed-in nurse's core profile fields. Sensitive edits on an `Approved` profile move it to `UnderReview`.

**Auth:** Bearer (role `Nurse`)

**Request**

```json
{
  "gender": "Female",
  "birthDate": "1992-04-18",
  "profilePictureFileId": null,
  "education": "Bachelor of Nursing, Cairo University",
  "specialtyId": 1,
  "experienceYears": 7,
  "bio": "Home-care nurse with seven years of ICU experience.",
  "governorateId": 1
}
```

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "fullName": "Mona Hassan",
  "status": "UnderReview",
  "education": "Bachelor of Nursing, Cairo University",
  "experienceYears": 7,
  "bio": "Home-care nurse with seven years of ICU experience.",
  "updatedAt": "2026-12-22T12:00:00Z"
  // remaining fields are the same as GET /api/v1/nurse/profile
}
```

---

### `PUT /api/v1/nurse/profile/services`

Replace the services offered by the nurse.

**Auth:** Bearer (role `Nurse`)

**Request**

```json
{
  "serviceIds": [1, 3]
}
```

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "status": "Approved",
  "services": [
    { "serviceId": 1, "nameAr": "حقن وأدوية", "nameEn": "Injections & Medication" },
    { "serviceId": 3, "nameAr": "رعاية جروح", "nameEn": "Wound Care" }
  ]
  // remaining fields are the same as GET /api/v1/nurse/profile
}
```

---

### `PUT /api/v1/nurse/profile/areas`

Replace the cities covered by the nurse.

**Auth:** Bearer (role `Nurse`)

**Request**

```json
{
  "cityIds": [10, 11]
}
```

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "status": "Approved",
  "serviceAreas": [
    { "cityId": 10, "governorateId": 1, "nameAr": "مدينة نصر", "nameEn": "Nasr City" },
    { "cityId": 11, "governorateId": 1, "nameAr": "مصر الجديدة", "nameEn": "Heliopolis" }
  ]
  // remaining fields are the same as GET /api/v1/nurse/profile
}
```

---

### `PUT /api/v1/nurse/profile/rates`

Replace the nurse's rate cards.

**Auth:** Bearer (role `Nurse`)

**Request**

```json
{
  "rates": [
    { "serviceType": "HourlyVisit", "pricingUnit": "Hour", "price": 150.00 },
    { "serviceType": "LongShift", "pricingUnit": "Shift", "price": 900.00 }
  ]
}
```

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "status": "Approved",
  "rates": [
    { "serviceType": "HourlyVisit", "pricingUnit": "Hour", "price": 150.00 },
    { "serviceType": "LongShift", "pricingUnit": "Shift", "price": 900.00 }
  ]
  // remaining fields are the same as GET /api/v1/nurse/profile
}
```

---

### `PUT /api/v1/nurse/profile/availability`

Replace the nurse's weekly availability slots.

**Auth:** Bearer (role `Nurse`)

**Request**

```json
{
  "slots": [
    { "dayOfWeek": 1, "startTime": "09:00:00", "endTime": "17:00:00" },
    { "dayOfWeek": 3, "startTime": "09:00:00", "endTime": "17:00:00" }
  ]
}
```

`dayOfWeek`: 0 is Sunday, 6 is Saturday.

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "status": "Approved",
  "availability": [
    { "dayOfWeek": 1, "startTime": "09:00:00", "endTime": "17:00:00" },
    { "dayOfWeek": 3, "startTime": "09:00:00", "endTime": "17:00:00" }
  ]
  // remaining fields are the same as GET /api/v1/nurse/profile
}
```

---

### `POST /api/v1/nurse/profile/documents`

Attach a previously uploaded file to the nurse profile as a document.

**Auth:** Bearer (role `Nurse`)

**Request**

```json
{
  "fileId": "33333333-4444-4555-8666-777777777777",
  "type": "License",
  "title": "Nursing license 2026",
  "issueDate": "2024-01-01",
  "expiryDate": "2028-01-01"
}
```

`type` can be `License`, `SyndicateCard`, `Certificate`, `Education`, `NationalId`, or `Other`.

**Response `201`**

```json
{
  "id": "22222222-3333-4444-8555-666666666666",
  "type": "License",
  "title": "Nursing license 2026",
  "fileId": "33333333-4444-4555-8666-777777777777",
  "fileName": "license.pdf",
  "contentType": "application/pdf",
  "issueDate": "2024-01-01",
  "expiryDate": "2028-01-01",
  "createdAt": "2026-12-20T10:15:00Z"
}
```

---

### `GET /api/v1/nurse/profile/documents`

List the nurse's uploaded documents.

**Auth:** Bearer (role `Nurse`)

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": "22222222-3333-4444-8555-666666666666",
    "type": "License",
    "title": "Nursing license 2026",
    "fileId": "33333333-4444-4555-8666-777777777777",
    "fileName": "license.pdf",
    "contentType": "application/pdf",
    "issueDate": "2024-01-01",
    "expiryDate": "2028-01-01",
    "createdAt": "2026-12-20T10:15:00Z"
  }
]
```

---

### `DELETE /api/v1/nurse/profile/documents/{id}`

Delete one of the nurse's documents.

**Auth:** Bearer (role `Nurse`, document owner)

**Request**

```json
{
  "id": "22222222-3333-4444-8555-666666666666"
}
```

`id` is a path parameter (document GUID).

**Response `204`**

No body.

---

### `POST /api/v1/nurse/profile/submit`

Submit the nurse profile for admin review. Status becomes `Pending`.

**Auth:** Bearer (role `Nurse`)

**Request:** No body.

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "status": "Pending",
  "submittedAt": "2026-12-20T10:30:00Z"
  // remaining fields are the same as GET /api/v1/nurse/profile
}
```

---

## 6. Nurse Discovery

Nurse-side discovery and lists.

---

### `GET /api/v1/nurses/{id}`

Return the public profile of an approved nurse. Contact details and documents are excluded.

**Auth:** Anonymous

**Request**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff"
}
```

`id` is a path parameter (nurse profile GUID).

**Response `200`**

```json
{
  "id": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
  "fullName": "Mona Hassan",
  "gender": "Female",
  "education": "Bachelor of Nursing, Cairo University",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض رعاية حرجة",
  "specialtyNameEn": "Critical Care",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "experienceYears": 6,
  "bio": "Home-care nurse with six years of ICU experience.",
  "averageRating": 4.8,
  "ratingCount": 12,
  "services": [
    { "serviceId": 1, "nameAr": "حقن وأدوية", "nameEn": "Injections & Medication" }
  ],
  "serviceAreas": [
    { "cityId": 10, "governorateId": 1, "nameAr": "مدينة نصر", "nameEn": "Nasr City" }
  ],
  "rates": [
    { "serviceType": "HourlyVisit", "pricingUnit": "Hour", "price": 150.00 }
  ],
  "availability": [
    { "dayOfWeek": 1, "startTime": "09:00:00", "endTime": "17:00:00" }
  ]
}
```

Returns `404 NURSE_NOT_FOUND` when missing or not approved.

---

### `GET /api/v1/nurse/requests`

List care requests the signed-in approved nurse is eligible for.

**Auth:** Bearer (ApprovedNurse)

**Query (optional)**

```json
{
  "governorateId": 1,
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "from": "2026-12-24T00:00:00Z",
  "to": "2026-12-31T23:59:59Z",
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "44444444-5555-4666-8777-888888888888",
      "serviceType": "HourlyVisit",
      "specialtyId": 1,
      "specialtyNameAr": "تمريض رعاية حرجة",
      "specialtyNameEn": "Critical Care",
      "serviceId": 1,
      "serviceNameAr": "حقن وأدوية",
      "serviceNameEn": "Injections & Medication",
      "requiredQualifications": "ICU experience",
      "governorateId": 1,
      "governorateNameAr": "القاهرة",
      "governorateNameEn": "Cairo",
      "cityId": 10,
      "cityNameAr": "مدينة نصر",
      "cityNameEn": "Nasr City",
      "startAt": "2026-12-25T08:00:00Z",
      "endAt": "2026-12-25T12:00:00Z",
      "budget": 600.00,
      "expiresAt": "2026-12-24T20:00:00Z",
      "createdAt": "2026-12-23T09:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

### `GET /api/v1/nurse/requests/{id}`

Return care request details to an eligible approved nurse. Street address and patient name are never returned.

**Auth:** Bearer (ApprovedNurse)

**Request**

```json
{
  "id": "44444444-5555-4666-8777-888888888888"
}
```

`id` is a path parameter (care request GUID).

**Response `200`**

```json
{
  "id": "44444444-5555-4666-8777-888888888888",
  "patientGender": "Female",
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض رعاية حرجة",
  "specialtyNameEn": "Critical Care",
  "serviceId": 1,
  "serviceNameAr": "حقن وأدوية",
  "serviceNameEn": "Injections & Medication",
  "requiredQualifications": "ICU experience",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "cityId": 10,
  "cityNameAr": "مدينة نصر",
  "cityNameEn": "Nasr City",
  "startAt": "2026-12-25T08:00:00Z",
  "endAt": "2026-12-25T12:00:00Z",
  "scheduleNotes": "Morning visits only",
  "budget": 600.00,
  "instructions": "Medication reminders and mobility assistance.",
  "expiresAt": "2026-12-24T20:00:00Z",
  "createdAt": "2026-12-23T09:00:00Z",
  "updatedAt": null
}
```

Returns `404 REQUEST_NOT_FOUND` when the request is missing or the nurse is not eligible.

---

### `GET /api/v1/nurse/offers`

List the signed-in nurse's offers.

**Auth:** Bearer (ApprovedNurse)

**Query (optional)**

```json
{
  "status": "Active",
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "55555555-6666-4777-8888-999999999999",
      "careRequestId": "44444444-5555-4666-8777-888888888888",
      "nurseProfileId": "0f1e2d3c-4b5a-4697-8899-aabbccddeeff",
      "price": 450.00,
      "pricingUnit": "Visit",
      "availabilityNote": "Available from 8am to 2pm daily.",
      "intro": "Home-care nurse with five years of experience.",
      "notes": "I can also assist with mobility exercises.",
      "status": "Active",
      "serviceType": "HourlyVisit",
      "specialtyId": 1,
      "specialtyNameAr": "تمريض رعاية حرجة",
      "specialtyNameEn": "Critical Care",
      "serviceId": 1,
      "serviceNameAr": "حقن وأدوية",
      "serviceNameEn": "Injections & Medication",
      "cityId": 10,
      "cityNameAr": "مدينة نصر",
      "cityNameEn": "Nasr City",
      "startAt": "2026-12-25T08:00:00Z",
      "endAt": "2026-12-25T12:00:00Z",
      "budget": 600.00,
      "careRequestStatus": "Open",
      "expiresAt": "2026-12-24T20:00:00Z",
      "createdAt": "2026-12-23T10:00:00Z",
      "updatedAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

## 7. Patients

Base route: `/api/v1/patients`

All endpoints require role `Client`. A client can only access their own patient profiles.

---

### `POST /api/v1/patients`

Create a patient profile for the signed-in client.

**Auth:** Bearer (role `Client`)

**Request**

```json
{
  "fullName": "Sara Ahmed",
  "gender": "Female",
  "birthDate": "1958-02-14",
  "relation": "Parent",
  "careNotes": "Needs assistance with mobility and medication reminders.",
  "consentGiven": true
}
```

`relation` can be `Self`, `Parent`, `Spouse`, `Child`, `Relative`, or `Other`.

**Response `201`**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "clientUserId": "bbbbbbbb-cccc-4ddd-8eee-ffffffffffff",
  "fullName": "Sara Ahmed",
  "gender": "Female",
  "birthDate": "1958-02-14",
  "relation": "Parent",
  "careNotes": "Needs assistance with mobility and medication reminders.",
  "consentGiven": true,
  "consentAt": "2026-12-20T10:00:00Z",
  "isArchived": false,
  "createdAt": "2026-12-20T10:00:00Z",
  "updatedAt": null,
  "documents": []
}
```

---

### `GET /api/v1/patients`

List the signed-in client's active (non-archived) patient profiles.

**Auth:** Bearer (role `Client`)

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": "66666666-7777-4888-8999-aaaaaaaaaaaa",
    "clientUserId": "bbbbbbbb-cccc-4ddd-8eee-ffffffffffff",
    "fullName": "Sara Ahmed",
    "gender": "Female",
    "birthDate": "1958-02-14",
    "relation": "Parent",
    "careNotes": "Needs assistance with mobility and medication reminders.",
    "consentGiven": true,
    "consentAt": "2026-12-20T10:00:00Z",
    "isArchived": false,
    "createdAt": "2026-12-20T10:00:00Z",
    "updatedAt": null,
    "documents": []
  }
]
```

---

### `GET /api/v1/patients/{id}`

Return one of the signed-in client's non-archived patient profiles with documents.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa"
}
```

`id` is a path parameter (patient profile GUID).

**Response `200`**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "clientUserId": "bbbbbbbb-cccc-4ddd-8eee-ffffffffffff",
  "fullName": "Sara Ahmed",
  "gender": "Female",
  "birthDate": "1958-02-14",
  "relation": "Parent",
  "careNotes": "Needs assistance with mobility and medication reminders.",
  "consentGiven": true,
  "consentAt": "2026-12-20T10:00:00Z",
  "isArchived": false,
  "createdAt": "2026-12-20T10:00:00Z",
  "updatedAt": "2026-12-21T08:00:00Z",
  "documents": [
    {
      "id": "77777777-8888-4999-8aaa-bbbbbbbbbbbb",
      "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
      "fileId": "88888888-9999-4aaa-8bbb-cccccccccccc",
      "fileName": "blood-test.pdf",
      "contentType": "application/pdf",
      "title": "Blood test results",
      "createdAt": "2026-12-21T08:05:00Z"
    }
  ]
}
```

Returns `404 PATIENT_PROFILE_NOT_FOUND` when missing, archived, or not owned.

---

### `PUT /api/v1/patients/{id}`

Update one of the signed-in client's patient profiles.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "fullName": "Sara Ahmed",
  "gender": "Female",
  "birthDate": "1958-02-14",
  "relation": "Parent",
  "careNotes": "Needs assistance with mobility and medication reminders.",
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa"
}
```

`id` is a path parameter. The body fields are the editable patient fields.

**Response `200`**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "clientUserId": "bbbbbbbb-cccc-4ddd-8eee-ffffffffffff",
  "fullName": "Sara Ahmed",
  "gender": "Female",
  "birthDate": "1958-02-14",
  "relation": "Parent",
  "careNotes": "Needs assistance with mobility and medication reminders.",
  "consentGiven": true,
  "consentAt": "2026-12-20T10:00:00Z",
  "isArchived": false,
  "createdAt": "2026-12-20T10:00:00Z",
  "updatedAt": "2026-12-22T09:00:00Z",
  "documents": []
}
```

---

### `DELETE /api/v1/patients/{id}`

Archive one of the signed-in client's patient profiles.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa"
}
```

`id` is a path parameter.

**Response `204`**

No body.

---

### `POST /api/v1/patients/{id}/documents`

Attach an uploaded medical file to an owned patient profile.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "fileId": "88888888-9999-4aaa-8bbb-cccccccccccc",
  "title": "Blood test results"
}
```

`id` is a path parameter.

**Response `201`**

```json
{
  "id": "77777777-8888-4999-8aaa-bbbbbbbbbbbb",
  "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "fileId": "88888888-9999-4aaa-8bbb-cccccccccccc",
  "fileName": "blood-test.pdf",
  "contentType": "application/pdf",
  "title": "Blood test results",
  "createdAt": "2026-12-21T08:05:00Z"
}
```

---

### `GET /api/v1/patients/{id}/documents`

List the documents attached to an owned patient profile.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa"
}
```

`id` is a path parameter.

**Response `200`**

```json
[
  {
    "id": "77777777-8888-4999-8aaa-bbbbbbbbbbbb",
    "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
    "fileId": "88888888-9999-4aaa-8bbb-cccccccccccc",
    "fileName": "blood-test.pdf",
    "contentType": "application/pdf",
    "title": "Blood test results",
    "createdAt": "2026-12-21T08:05:00Z"
  }
]
```

---

### `DELETE /api/v1/patients/{id}/documents/{documentId}`

Delete a document from an owned patient profile.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "documentId": "77777777-8888-4999-8aaa-bbbbbbbbbbbb"
}
```

Both values are path parameters.

**Response `204`**

No body.

---

## 8. Care Requests

Base route: `/api/v1/requests`

All endpoints require role `Client` and ownership of the request.

---

### `POST /api/v1/requests`

Create an `Open` care request for one of the client's non-archived patients.

**Auth:** Bearer (role `Client`)

**Request**

```json
{
  "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "serviceId": 2,
  "requiredQualifications": "Two years of home-care experience",
  "governorateId": 1,
  "cityId": 1,
  "addressLine": "12 El Nasr Street, Apt 4",
  "latitude": 30.0511,
  "longitude": 31.3656,
  "startAt": "2027-01-15T08:00:00Z",
  "endAt": "2027-01-15T16:00:00Z",
  "scheduleNotes": "Every day 8am-4pm",
  "budget": 750.00,
  "instructions": "Please assist with mobility and medication reminders."
}
```

**Response `201`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "patientFullName": "Sara Ahmed",
  "patientGender": "Female",
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض منزلي",
  "specialtyNameEn": "Home Nursing",
  "serviceId": 2,
  "serviceNameAr": "رعاية المسنين",
  "serviceNameEn": "Elderly Care",
  "requiredQualifications": "Two years of home-care experience",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "cityId": 1,
  "cityNameAr": "مدينة نصر",
  "cityNameEn": "Nasr City",
  "addressLine": "12 El Nasr Street, Apt 4",
  "latitude": 30.0511,
  "longitude": 31.3656,
  "startAt": "2027-01-15T08:00:00Z",
  "endAt": "2027-01-15T16:00:00Z",
  "scheduleNotes": "Every day 8am-4pm",
  "budget": 750.00,
  "instructions": "Please assist with mobility and medication reminders.",
  "status": "Open",
  "expiresAt": "2027-01-15T06:00:00Z",
  "createdAt": "2026-12-24T10:00:00Z",
  "updatedAt": null,
  "documents": []
}
```

---

### `GET /api/v1/requests`

List the client's own care requests.

**Auth:** Bearer (role `Client`)

**Query (optional)**

```json
{
  "status": "Open",
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
      "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
      "patientFullName": "Sara Ahmed",
      "serviceType": "HourlyVisit",
      "specialtyId": 1,
      "specialtyNameAr": "تمريض منزلي",
      "specialtyNameEn": "Home Nursing",
      "cityId": 1,
      "cityNameAr": "مدينة نصر",
      "cityNameEn": "Nasr City",
      "startAt": "2027-01-15T08:00:00Z",
      "endAt": "2027-01-15T16:00:00Z",
      "budget": 750.00,
      "status": "Open",
      "expiresAt": "2027-01-15T06:00:00Z",
      "createdAt": "2026-12-24T10:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

### `GET /api/v1/requests/{id}`

Return the full care request including attached documents.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01"
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "patientFullName": "Sara Ahmed",
  "patientGender": "Female",
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض منزلي",
  "specialtyNameEn": "Home Nursing",
  "serviceId": 2,
  "serviceNameAr": "رعاية المسنين",
  "serviceNameEn": "Elderly Care",
  "requiredQualifications": "Two years of home-care experience",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "cityId": 1,
  "cityNameAr": "مدينة نصر",
  "cityNameEn": "Nasr City",
  "addressLine": "12 El Nasr Street, Apt 4",
  "latitude": 30.0511,
  "longitude": 31.3656,
  "startAt": "2027-01-15T08:00:00Z",
  "endAt": "2027-01-15T16:00:00Z",
  "scheduleNotes": "Every day 8am-4pm",
  "budget": 750.00,
  "instructions": "Please assist with mobility and medication reminders.",
  "status": "Open",
  "expiresAt": "2027-01-15T06:00:00Z",
  "createdAt": "2026-12-24T10:00:00Z",
  "updatedAt": "2026-12-24T10:05:00Z",
  "documents": [
    {
      "requestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
      "fileId": "55555555-5555-7555-8555-555555555555",
      "fileName": "medical-report.pdf",
      "contentType": "application/pdf",
      "createdAt": "2026-12-24T10:05:00Z"
    }
  ]
}
```

---

### `PUT /api/v1/requests/{id}`

Update the client's own request while it is `Open`. Non-open requests return `409 REQUEST_NOT_OPEN`.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "serviceId": 2,
  "requiredQualifications": "Two years of home-care experience",
  "governorateId": 1,
  "cityId": 1,
  "addressLine": "14 El Nasr Street, Apt 4",
  "latitude": 30.0511,
  "longitude": 31.3656,
  "startAt": "2027-01-15T08:00:00Z",
  "endAt": "2027-01-15T16:00:00Z",
  "scheduleNotes": "Every day 8am-4pm",
  "budget": 800.00,
  "instructions": "Please assist with mobility and medication reminders."
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "patientProfileId": "66666666-7777-4888-8999-aaaaaaaaaaaa",
  "patientFullName": "Sara Ahmed",
  "patientGender": "Female",
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض منزلي",
  "specialtyNameEn": "Home Nursing",
  "serviceId": 2,
  "serviceNameAr": "رعاية المسنين",
  "serviceNameEn": "Elderly Care",
  "requiredQualifications": "Two years of home-care experience",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "cityId": 1,
  "cityNameAr": "مدينة نصر",
  "cityNameEn": "Nasr City",
  "addressLine": "14 El Nasr Street, Apt 4",
  "latitude": 30.0511,
  "longitude": 31.3656,
  "startAt": "2027-01-15T08:00:00Z",
  "endAt": "2027-01-15T16:00:00Z",
  "scheduleNotes": "Every day 8am-4pm",
  "budget": 800.00,
  "instructions": "Please assist with mobility and medication reminders.",
  "status": "Open",
  "expiresAt": "2027-01-15T06:00:00Z",
  "createdAt": "2026-12-24T10:00:00Z",
  "updatedAt": "2026-12-24T10:10:00Z",
  "documents": []
}
```

---

### `POST /api/v1/requests/{id}/cancel`

Cancel the client's own `Open` request and close its active offers.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "message": "Care request cancelled."
}
```

---

### `POST /api/v1/requests/{id}/documents`

Attach a previously uploaded file to the client's own `Open` request.

**Auth:** Bearer (role `Client`, owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "fileId": "55555555-5555-7555-8555-555555555555"
}
```

`id` is a path parameter.

**Response `201`**

```json
{
  "requestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "fileId": "55555555-5555-7555-8555-555555555555",
  "fileName": "medical-report.pdf",
  "contentType": "application/pdf",
  "createdAt": "2026-12-24T10:05:00Z"
}
```

---

## 9. Offers

Offer submission and management. Nurses use `ApprovedNurse`; clients act on their own requests.

---

### `POST /api/v1/requests/{requestId}/offers`

Submit an offer on an eligible open care request and consume one offer quota atomically.

**Auth:** Bearer (ApprovedNurse)

**Request**

```json
{
  "requestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "price": 450.00,
  "pricingUnit": "Visit",
  "availabilityNote": "Available from 8am to 2pm daily.",
  "intro": "Home-care nurse with five years of experience.",
  "notes": "I can also assist with mobility exercises."
}
```

`requestId` is a path parameter. `pricingUnit` can be `Hour`, `Visit`, `Shift`, `Day`, or `Month`.

**Response `201`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
  "careRequestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "nurseProfileId": "33333333-3333-7333-8333-333333333333",
  "price": 450.00,
  "pricingUnit": "Visit",
  "availabilityNote": "Available from 8am to 2pm daily.",
  "intro": "Home-care nurse with five years of experience.",
  "notes": "I can also assist with mobility exercises.",
  "status": "Active",
  "createdAt": "2026-12-24T10:05:00Z",
  "updatedAt": null
}
```

Guards: duplicate active offer, gender mismatch, availability mismatch, and quota exhaustion.

---

### `PUT /api/v1/offers/{id}`

Update one of the nurse's active offers. Non-active offers return `409 OFFER_NOT_ACTIVE`.

**Auth:** Bearer (ApprovedNurse, offer owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
  "price": 500.00,
  "pricingUnit": "Visit",
  "availabilityNote": "Available from 9am to 3pm daily.",
  "intro": "Home-care nurse with five years of experience.",
  "notes": "I can also assist with mobility exercises."
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
  "careRequestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "nurseProfileId": "33333333-3333-7333-8333-333333333333",
  "price": 500.00,
  "pricingUnit": "Visit",
  "availabilityNote": "Available from 9am to 3pm daily.",
  "intro": "Home-care nurse with five years of experience.",
  "notes": "I can also assist with mobility exercises.",
  "status": "Active",
  "createdAt": "2026-12-24T10:05:00Z",
  "updatedAt": "2026-12-24T10:15:00Z"
}
```

---

### `POST /api/v1/offers/{id}/withdraw`

Withdraw one of the nurse's active offers. Quota is not refunded unless configured.

**Auth:** Bearer (ApprovedNurse, offer owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "message": "Offer withdrawn."
}
```

---

### `GET /api/v1/requests/{requestId}/offers`

List offers on the client's own care request for comparison.

**Auth:** Bearer (role `Client`, request owner)

**Request**

```json
{
  "requestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01"
}
```

`requestId` is a path parameter.

**Query (optional)**

```json
{
  "sort": "Price",
  "page": 1,
  "pageSize": 20
}
```

`sort` can be `Price` (default), `Rating`, or `Experience`.

**Response `200`**

```json
{
  "items": [
    {
      "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
      "careRequestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
      "nurseProfileId": "33333333-3333-7333-8333-333333333333",
      "nurseFullName": "Mona Adel",
      "price": 450.00,
      "pricingUnit": "Visit",
      "availabilityNote": "Available from 8am to 2pm daily.",
      "intro": "Home-care nurse with five years of experience.",
      "notes": "I can also assist with mobility exercises.",
      "status": "Active",
      "nurseAverageRating": 4.8,
      "nurseRatingCount": 24,
      "nurseExperienceYears": 5,
      "specialtyId": 1,
      "specialtyNameAr": "تمريض منزلي",
      "specialtyNameEn": "Home Nursing",
      "createdAt": "2026-12-24T10:05:00Z",
      "updatedAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

### `POST /api/v1/offers/{id}/reject`

Reject an active offer on the client's own care request.

**Auth:** Bearer (role `Client`, request owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "message": "Offer rejected."
}
```

---

### `POST /api/v1/offers/{id}/accept`

Accept an active offer. Transactionally creates a `Confirmed` booking, marks the offer `Accepted`, marks the request `Booked`, and closes competing active offers.

**Auth:** Bearer (role `Client`, request owner)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02"
}
```

`id` is a path parameter. No body.

**Response `201`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "careRequestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "offerId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
  "clientUserId": "22222222-2222-7222-8222-222222222222",
  "clientFullName": "Nour Hassan",
  "nurseProfileId": "33333333-3333-7333-8333-333333333333",
  "nurseUserId": "44444444-4444-7444-8444-444444444444",
  "nurseFullName": "Mona Adel",
  "patientProfileId": "11111111-1111-7111-8111-111111111111",
  "patientFullName": "Sara Ahmed",
  "patientGender": "Female",
  "patientBirthDate": "1958-02-14",
  "patientRelation": "Parent",
  "serviceType": "HourlyVisit",
  "specialtyId": 1,
  "specialtyNameAr": "تمريض منزلي",
  "specialtyNameEn": "Home Nursing",
  "serviceId": 2,
  "serviceNameAr": "رعاية المسنين",
  "serviceNameEn": "Elderly Care",
  "price": 450.00,
  "pricingUnit": "Visit",
  "startAt": "2027-01-15T08:00:00Z",
  "endAt": "2027-01-15T16:00:00Z",
  "addressLine": "12 El Nasr Street, Apt 4",
  "cityId": 1,
  "cityNameAr": "مدينة نصر",
  "cityNameEn": "Nasr City",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "status": "Confirmed",
  "startedAt": null,
  "clientConfirmedAt": null,
  "nurseConfirmedAt": null,
  "completedAt": null,
  "cancelledByUserId": null,
  "cancelReason": null,
  "cancelledAt": null,
  "isFlaggedForReview": false,
  "createdAt": "2026-12-24T10:20:00Z",
  "updatedAt": null
}
```

---

## 10. Bookings

Base route: `/api/v1/bookings`

Booking endpoints are available to the booking's client, its nurse, or an Admin.

---

### `GET /api/v1/bookings`

List the signed-in client's or nurse's bookings.

**Auth:** Bearer (role `Client` or `Nurse`)

**Query (optional)**

```json
{
  "status": "Confirmed",
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
      "careRequestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
      "offerId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
      "clientUserId": "22222222-2222-7222-8222-222222222222",
      "nurseProfileId": "33333333-3333-7333-8333-333333333333",
      "nurseFullName": "Mona Adel",
      "patientProfileId": "11111111-1111-7111-8111-111111111111",
      "patientFullName": "Sara Ahmed",
      "serviceType": "HourlyVisit",
      "price": 450.00,
      "pricingUnit": "Visit",
      "startAt": "2027-01-15T08:00:00Z",
      "endAt": "2027-01-15T16:00:00Z",
      "cityId": 1,
      "cityNameAr": "مدينة نصر",
      "cityNameEn": "Nasr City",
      "status": "Confirmed",
      "isFlaggedForReview": false,
      "createdAt": "2026-12-24T10:20:00Z",
      "updatedAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

### `GET /api/v1/bookings/{id}`

Return full booking details including full address and patient details.

**Auth:** Bearer (booking's client, nurse, or Admin)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03"
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "careRequestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "offerId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
  "status": "Confirmed",
  // remaining fields are the full BookingResponse shape shown under
  // POST /api/v1/offers/{id}/accept
  "clientFullName": "Nour Hassan",
  "nurseFullName": "Mona Adel",
  "patientFullName": "Sara Ahmed",
  "addressLine": "12 El Nasr Street, Apt 4",
  "price": 450.00,
  "pricingUnit": "Visit",
  "startAt": "2027-01-15T08:00:00Z",
  "endAt": "2027-01-15T16:00:00Z"
}
```

Returns `404 BOOKING_NOT_FOUND` when the booking does not exist or the caller is not a party/admin.

---

### `POST /api/v1/bookings/{id}/start`

Mark the nurse's `Confirmed` booking as `InProgress` and set `startedAt`.

**Auth:** Bearer (role `Nurse`, booking's nurse)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "status": "InProgress",
  "startedAt": "2027-01-15T08:05:00Z",
  // remaining fields are the same as GET /api/v1/bookings/{id}
  "clientConfirmedAt": null,
  "nurseConfirmedAt": null,
  "completedAt": null
}
```

---

### `POST /api/v1/bookings/{id}/confirm-completion`

Record the caller's completion confirmation on an `InProgress` booking.

- A client confirmation completes the booking immediately.
- A nurse confirmation alone leaves the booking `InProgress` until the client confirms or auto-confirm runs.

**Auth:** Bearer (role `Client` or `Nurse`, booking party)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03"
}
```

`id` is a path parameter. No body.

**Response `200`** (client confirmation case)

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "status": "Completed",
  "startedAt": "2027-01-15T08:05:00Z",
  "clientConfirmedAt": "2027-01-15T16:00:00Z",
  "nurseConfirmedAt": null,
  "completedAt": "2027-01-15T16:00:00Z",
  // remaining fields are the same as GET /api/v1/bookings/{id}
  "updatedAt": "2027-01-15T16:00:00Z"
}
```

For a nurse-only confirmation the response has `"status": "InProgress"` and `"nurseConfirmedAt"` set.

---

### `POST /api/v1/bookings/{id}/cancel`

Cancel a booking with a required reason.

- Client/Nurse parties can cancel their own `Confirmed` bookings.
- An Admin can also cancel `InProgress` bookings.

**Auth:** Bearer (role `Client`, `Nurse`, or `Admin`)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "reason": "The patient was admitted to hospital."
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "status": "Cancelled",
  "cancelledByUserId": "22222222-2222-7222-8222-222222222222",
  "cancelReason": "The patient was admitted to hospital.",
  "cancelledAt": "2026-12-24T11:00:00Z",
  // remaining fields are the same as GET /api/v1/bookings/{id}
  "updatedAt": "2026-12-24T11:00:00Z"
}
```

---

### `GET /api/v1/bookings/{id}/patient-documents`

List patient medical document metadata for the nurse's own booking.

**Auth:** Bearer (role `Nurse`, booking's nurse)

**Request**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03"
}
```

`id` is a path parameter.

**Response `200`**

```json
[
  {
    "id": "66666666-6666-7666-8666-666666666666",
    "patientProfileId": "11111111-1111-7111-8111-111111111111",
    "fileId": "55555555-5555-7555-8555-555555555555",
    "fileName": "blood-test.pdf",
    "contentType": "application/pdf",
    "title": "Blood test results",
    "createdAt": "2026-12-20T09:00:00Z"
  }
]
```

---

## 11. Chat

Chat endpoints are available to the booking's client and nurse. Messages are plain text (maximum 2000 characters) and/or a file uploaded with purpose `ChatAttachment` (PDF/JPG/PNG, maximum 10 MB). Messages are stored newest first.

---

### `GET /api/v1/bookings/{id}/messages`

List messages for a booking, newest first, with optional cursor paging for older messages.

**Auth:** Bearer (role `Client` or `Nurse`, booking party)

**Query (optional)**

```json
{
  "before": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "limit": 20
}
```

`before` is a message identifier used as a cursor for older messages. `limit` defaults to `20` and is capped at `50`.

**Response `200`**

```json
{
  "items": [
    {
      "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
      "bookingId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
      "senderUserId": "33333333-3333-7333-8333-333333333333",
      "senderFullName": "Test Nurse",
      "body": "I will arrive at 9 AM.",
      "fileId": null,
      "fileName": null,
      "contentType": null,
      "sentAt": "2026-12-24T09:00:00Z",
      "readAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

Errors: `401 UNAUTHORIZED`; `403 FORBIDDEN` or `CHAT_FORBIDDEN`; `404 BOOKING_NOT_FOUND` or `MESSAGE_NOT_FOUND` (when `before` does not belong to the booking).

---

### `POST /api/v1/bookings/{id}/messages`

Send a message through REST. This is the same service used by the SignalR `SendMessage` hub method.

**Auth:** Bearer (role `Client` or `Nurse`, booking party)

**Request**

```json
{
  "body": "I will arrive at 9 AM.",
  "fileId": null
}
```

`body` or `fileId` is required. `fileId` must reference a file owned by the sender with purpose `ChatAttachment`.

**Response `201`**

```json
{
  "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03",
  "bookingId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "senderUserId": "22222222-2222-7222-8222-222222222222",
  "senderFullName": "Test Actor",
  "body": "I will arrive at 9 AM.",
  "fileId": null,
  "fileName": null,
  "contentType": null,
  "sentAt": "2026-12-24T09:00:00Z",
  "readAt": null
}
```

Errors: `400 VALIDATION_ERROR` (`body`, `fileId`); `401 UNAUTHORIZED`; `403 FORBIDDEN` or `CHAT_FORBIDDEN`; `404 BOOKING_NOT_FOUND`; `409 CHAT_READ_ONLY` when the booking is `Completed` or `Cancelled` and more than `Chat.ReadOnlyAfterDays` (default `7`) have passed.

---

### `POST /api/v1/bookings/{id}/messages/read`

Mark messages sent by the other party as read, optionally up to a cursor message. The sender receives a `MessageRead` event.

**Auth:** Bearer (role `Client` or `Nurse`, booking party)

**Request (optional body)**

```json
{
  "upToMessageId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03"
}
```

Omit `upToMessageId` or send `{}` to mark all unread messages from the other party.

**Response `200`**

```json
{
  "bookingId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a01",
  "messageIds": [
    "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a03"
  ],
  "readAt": "2026-12-24T09:05:00Z",
  "readByUserId": "33333333-3333-7333-8333-333333333333"
}
```

Errors: `401 UNAUTHORIZED`; `403 FORBIDDEN` or `CHAT_FORBIDDEN`; `404 BOOKING_NOT_FOUND` or `MESSAGE_NOT_FOUND`.

---

### SignalR chat hub

**Hub:** `/hubs/chat`

Connect with JWT in the query string: `/hubs/chat?access_token=<accessToken>`.

**Client methods**

```text
JoinBooking(bookingId)
SendMessage(bookingId, body, fileId?)
MarkRead(bookingId, upToMessageId?)
```

Every hub call re-checks that the user is a booking party. `JoinBooking` adds the connection to group `booking-{bookingId}`.

**Server events**

```text
ReceiveMessage  (ChatMessageResponse)
MessageRead     (ChatReadResponse)
```

---

## 12. Notifications

In-app notifications are created for key events with Arabic and English text. All endpoints require an authenticated user.

---

### `GET /api/v1/notifications`

List the signed-in user's notifications, newest first.

**Auth:** Bearer (any role)

**Query (optional)**

```json
{
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a04",
      "type": "OfferReceived",
      "titleAr": "عرض جديد",
      "titleEn": "New offer",
      "bodyAr": "لقد استلمت عرضاً جديداً على طلب الرعاية الخاص بك.",
      "bodyEn": "You have received a new offer on your care request.",
      "data": {
        "offerId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a02",
        "careRequestId": "0195a1b2-c3d4-7e5f-8a9b-0c1d2e3f4a00"
      },
      "isRead": false,
      "createdAt": "2026-12-24T09:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

`data` is null when no deep-link payload exists. Common `type` values: `NurseReviewStarted`, `NurseApproved`, `NurseRejected`, `NurseSuspended`, `NurseUnsuspended`, `NewRequest`, `OfferReceived`, `OfferAccepted`, `OfferClosed`, `BookingStarted`, `BookingCompleted`, `BookingCancelled`, `NewChatMessage`.

Errors: `401 UNAUTHORIZED`.

---

### `GET /api/v1/notifications/unread-count`

Return the number of unread notifications for the signed-in user.

**Auth:** Bearer (any role)

**Request:** No body.

**Response `200`**

```json
{
  "count": 3
}
```

Errors: `401 UNAUTHORIZED`.

---

### `POST /api/v1/notifications/{id}/read`

Mark one notification belonging to the signed-in user as read.

**Auth:** Bearer (any role)

**Request:** No body.

**Response `200`**

```json
{
  "message": "Notification marked as read."
}
```

Errors: `401 UNAUTHORIZED`; `404 NOTIFICATION_NOT_FOUND`.

---

### `POST /api/v1/notifications/read-all`

Mark all notifications of the signed-in user as read.

**Auth:** Bearer (any role)

**Request:** No body.

**Response `200`**

```json
{
  "message": "All notifications marked as read."
}
```

Errors: `401 UNAUTHORIZED`.

---

### SignalR notifications hub

**Hub:** `/hubs/notifications`

Connect with JWT in the query string: `/hubs/notifications?access_token=<accessToken>`.

The connection joins group `user-{userId}`. Online users receive notifications instantly through the server event `ReceiveNotification` with the `NotificationResponse` payload. Offline users see the persisted row on their next list load.

---

## 13. Subscriptions

Subscriptions and offer quota. All endpoints require `ApprovedNurse`.

---

### `GET /api/v1/subscription-plans`

List active subscription plans available to approved nurses.

**Auth:** Bearer (ApprovedNurse)

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": 2,
    "name": "Monthly",
    "price": 199,
    "durationDays": 30,
    "offerQuota": 5,
    "isUnlimited": false,
    "quotaPeriod": "Daily"
  }
]
```

---

### `GET /api/v1/nurse/subscription`

Return the signed-in nurse's current subscription snapshot.

**Auth:** Bearer (ApprovedNurse)

**Request:** No body.

**Response `200`**

```json
{
  "id": "7c8d9e0f-1a2b-4c3d-8e4f-5a6b7c8d9e0f",
  "planId": 1,
  "planName": "Free",
  "price": 0,
  "offerQuota": 3,
  "isUnlimited": false,
  "quotaPeriod": "PerSubscription",
  "startsAt": "2026-12-01T09:00:00Z",
  "endsAt": null,
  "status": "Active",
  "createdAt": "2026-12-01T09:00:00Z"
}
```

---

### `GET /api/v1/nurse/subscription/quota`

Return the signed-in nurse's remaining offer quota for the current period.

**Auth:** Bearer (ApprovedNurse)

**Request:** No body.

**Response `200`**

```json
{
  "planName": "Monthly",
  "used": 2,
  "limit": 5,
  "remaining": 3,
  "isUnlimited": false,
  "period": "Daily",
  "resetsAt": "2026-12-25T00:00:00Z"
}
```

---

### `POST /api/v1/nurse/subscription`

Subscribe the signed-in nurse to a plan. Free plans activate immediately; paid plans create a `PendingPayment` subscription and a pending `Payment` and return provider checkout details.

**Auth:** Bearer (ApprovedNurse)

**Request**

```json
{
  "planId": 2
}
```

Possible failures: `404 PLAN_NOT_FOUND`, `409 PLAN_INACTIVE`, `409 PLAN_IS_FREE` (the Free plan is applied automatically), `409 PAYMENT_PROVIDER_NOT_CONFIGURED`, `503 PAYMENT_PROVIDER_ERROR`.

**Response `201`**

```json
{
  "subscription": {
    "id": "8d9e0f1a-2b3c-4d5e-9f6a-7b8c9d0e1f2a",
    "planId": 2,
    "planName": "Monthly",
    "price": 199,
    "offerQuota": 5,
    "isUnlimited": false,
    "quotaPeriod": "Daily",
    "startsAt": "2026-12-24T10:10:00Z",
    "endsAt": "2027-01-23T10:10:00Z",
    "status": "PendingPayment",
    "createdAt": "2026-12-24T10:10:00Z"
  },
  "payment": {
    "paymentId": "2c1d0e9f-8a7b-4c6d-9e8f-7a6b5c4d3e2f",
    "purpose": "Subscription",
    "bookingId": null,
    "nurseSubscriptionId": "8d9e0f1a-2b3c-4d5e-9f6a-7b8c9d0e1f2a",
    "amount": 199,
    "currency": "EGP",
    "provider": "Fake",
    "providerReference": "fake-2c1d0e9f8a7b4c6d9e8f7a6b5c4d3e2f",
    "status": "Pending",
    "checkoutUrl": "https://checkout.fake-payments.local/pay/fake-2c1d0e9f8a7b4c6d9e8f7a6b5c4d3e2f",
    "createdAt": "2026-12-24T10:10:00Z"
  }
}
```

The subscription becomes `Active` with start and end dates once the provider confirms the payment via webhook.

---

### `POST /api/v1/nurse/subscription/cancel`

Cancel the signed-in nurse's pending or active paid subscription. The Free plan returns `409 CANNOT_CANCEL_FREE_SUBSCRIPTION`.

**Auth:** Bearer (ApprovedNurse)

**Request:** No body.

**Response `200`**

```json
{
  "message": "Subscription cancelled."
}
```

---

## 14. Admin

All admin endpoints require role `Admin` (policy `RequireAdmin`).

- Admin mutations write an audit log entry.
- Reference mutations invalidate the relevant `IMemoryCache` keys.

---

### 14.1 Admin admins

#### `POST /api/v1/admin/admins`

Create an active, pre-verified Admin account.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "fullName": "Mona Hassan",
  "phone": "+201000000002",
  "email": "mona@example.com",
  "password": "password123"
}
```

**Response `201`**

```json
{
  "id": "3f1c2a9e-8b7d-4c21-9f6a-1e2d3c4b5a69",
  "fullName": "Mona Hassan",
  "email": "mona@example.com",
  "phoneNumber": "+201000000002",
  "role": "Admin",
  "isActive": true,
  "isPhoneVerified": true,
  "isEmailVerified": true,
  "preferredLanguage": "ar",
  "createdAt": "2026-01-15T10:20:30Z",
  "updatedAt": null
}
```

---

### 14.2 Admin users

#### `GET /api/v1/admin/users`

List users with optional search, role, and active-state filters.

**Auth:** Bearer (Admin)

**Query (optional)**

```json
{
  "search": "nour",
  "role": "Nurse",
  "isActive": true,
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "9c0a1b2c-3d4e-4f50-8a6b-7c8d9e0f1a2b",
      "fullName": "Nour Ahmed",
      "phoneNumber": "+201000000001",
      "email": "nour@example.com",
      "role": "Nurse",
      "isActive": true,
      "isPhoneVerified": true,
      "isEmailVerified": false,
      "preferredLanguage": "ar",
      "createdAt": "2026-01-10T08:15:00Z",
      "updatedAt": null
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 42
}
```

---

#### `GET /api/v1/admin/users/{id}`

Return a single user profile.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "9c0a1b2c-3d4e-4f50-8a6b-7c8d9e0f1a2b"
}
```

`id` is a path parameter (user GUID).

**Response `200`**

```json
{
  "id": "9c0a1b2c-3d4e-4f50-8a6b-7c8d9e0f1a2b",
  "fullName": "Nour Ahmed",
  "email": "nour@example.com",
  "phoneNumber": "+201000000001",
  "role": "Nurse",
  "isActive": true,
  "isPhoneVerified": true,
  "isEmailVerified": false,
  "preferredLanguage": "ar",
  "createdAt": "2026-01-10T08:15:00Z",
  "updatedAt": "2026-01-12T11:00:00Z"
}
```

Returns `404 USER_NOT_FOUND` when missing.

---

#### `POST /api/v1/admin/users/{id}/activate`

Activate a deactivated user account.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "9c0a1b2c-3d4e-4f50-8a6b-7c8d9e0f1a2b"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "id": "9c0a1b2c-3d4e-4f50-8a6b-7c8d9e0f1a2b",
  "fullName": "Nour Ahmed",
  "email": "nour@example.com",
  "phoneNumber": "+201000000001",
  "role": "Nurse",
  "isActive": true,
  "isPhoneVerified": true,
  "isEmailVerified": false,
  "preferredLanguage": "ar",
  "createdAt": "2026-01-10T08:15:00Z",
  "updatedAt": "2026-01-16T09:30:00Z"
}
```

---

#### `POST /api/v1/admin/users/{id}/deactivate`

Deactivate a user account and revoke refresh tokens. Administrators cannot deactivate themselves (`403 CANNOT_DEACTIVATE_SELF`).

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "9c0a1b2c-3d4e-4f50-8a6b-7c8d9e0f1a2b"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "id": "9c0a1b2c-3d4e-4f50-8a6b-7c8d9e0f1a2b",
  "fullName": "Nour Ahmed",
  "email": "nour@example.com",
  "phoneNumber": "+201000000001",
  "role": "Nurse",
  "isActive": false,
  "isPhoneVerified": true,
  "isEmailVerified": false,
  "preferredLanguage": "ar",
  "createdAt": "2026-01-10T08:15:00Z",
  "updatedAt": "2026-01-16T09:35:00Z"
}
```

---

### 14.3 Admin nurses

#### `GET /api/v1/admin/nurses`

List nurse profiles with an optional status filter.

**Auth:** Bearer (Admin)

**Query (optional)**

```json
{
  "status": "Pending",
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
      "userId": "8a7b6c5d-4e3f-4a2b-9c1d-0e2f3a4b5c6d",
      "fullName": "Sara Mohamed",
      "phoneNumber": "+201234567890",
      "email": "sara@example.com",
      "gender": "Female",
      "specialtyId": 2,
      "specialtyNameEn": "Geriatric Nursing",
      "governorateId": 1,
      "governorateNameEn": "Cairo",
      "status": "Pending",
      "experienceYears": 5,
      "averageRating": 0,
      "ratingCount": 0,
      "createdAt": "2026-01-12T10:00:00Z",
      "submittedAt": "2026-01-14T12:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 7
}
```

---

#### `GET /api/v1/admin/nurses/{id}`

Return full nurse profile with documents, services, service areas, rates, and availability.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f"
}
```

`id` is a path parameter (nurse profile GUID).

**Response `200`**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "userId": "8a7b6c5d-4e3f-4a2b-9c1d-0e2f3a4b5c6d",
  "fullName": "Sara Mohamed",
  "phoneNumber": "+201234567890",
  "email": "sara@example.com",
  "gender": "Female",
  "birthDate": "1992-05-10",
  "profilePictureFileId": null,
  "education": "BSc Nursing, Cairo University",
  "specialtyId": 2,
  "specialtyNameAr": "تمريض المسنين",
  "specialtyNameEn": "Geriatric Nursing",
  "experienceYears": 5,
  "bio": "Home nursing specialist.",
  "governorateId": 1,
  "governorateNameAr": "القاهرة",
  "governorateNameEn": "Cairo",
  "status": "Pending",
  "rejectionReason": null,
  "suspensionReason": null,
  "submittedAt": "2026-01-14T12:00:00Z",
  "reviewedByUserId": null,
  "reviewedAt": null,
  "averageRating": 0,
  "ratingCount": 0,
  "createdAt": "2026-01-12T10:00:00Z",
  "updatedAt": "2026-01-14T12:00:00Z",
  "documents": [
    {
      "id": "c1d2e3f4-a5b6-4c7d-8e9f-0a1b2c3d4e5f",
      "type": "License",
      "title": "Nursing license 2026",
      "fileId": "d1e2f3a4-b5c6-4d7e-8f9a-0b1c2d3e4f5a",
      "fileName": "license.pdf",
      "contentType": "application/pdf",
      "issueDate": "2024-01-01",
      "expiryDate": "2027-01-01",
      "createdAt": "2026-01-12T10:05:00Z"
    }
  ],
  "services": [
    { "serviceId": 2, "nameAr": "رعاية المسنين", "nameEn": "Elderly Care" }
  ],
  "serviceAreas": [
    { "cityId": 3, "governorateId": 1, "nameAr": "مدينة نصر", "nameEn": "Nasr City" }
  ],
  "rates": [
    { "serviceType": "HourlyVisit", "pricingUnit": "Hour", "price": 150 }
  ],
  "availability": [
    { "dayOfWeek": 0, "startTime": "09:00:00", "endTime": "17:00:00" }
  ]
}
```

Returns `404 NURSE_NOT_FOUND` when missing.

---

#### `POST /api/v1/admin/nurses/{id}/start-review`

Move a `Pending` nurse profile to `UnderReview`.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "status": "UnderReview",
  // remaining fields are the same as GET /api/v1/admin/nurses/{id}
  "reviewedByUserId": null,
  "reviewedAt": null
}
```

Invalid status transition returns `409 NURSE_INVALID_STATUS`.

---

#### `POST /api/v1/admin/nurses/{id}/approve`

Approve an `UnderReview` nurse profile and bootstrap the Free subscription plan.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "status": "Approved",
  // remaining fields are the same as GET /api/v1/admin/nurses/{id}
  "reviewedByUserId": "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee",
  "reviewedAt": "2026-01-16T10:00:00Z"
}
```

Invalid status transition returns `409 NURSE_INVALID_STATUS`.

---

#### `POST /api/v1/admin/nurses/{id}/reject`

Reject an `UnderReview` nurse profile with a mandatory reason.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "reason": "The license document has expired."
}
```

`id` is a path parameter. `reason` must be 1-1000 characters.

**Response `200`**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "status": "Rejected",
  "rejectionReason": "The license document has expired.",
  // remaining fields are the same as GET /api/v1/admin/nurses/{id}
  "reviewedByUserId": "aaaaaaaa-bbbb-4ccc-8ddd-eeeeeeeeeeee",
  "reviewedAt": "2026-01-16T10:05:00Z"
}
```

---

#### `POST /api/v1/admin/nurses/{id}/suspend`

Suspend an `Approved` nurse profile with a mandatory reason. The nurse's confirmed bookings are flagged for admin review.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "reason": "Repeated cancellations reported by clients."
}
```

`id` is a path parameter. `reason` must be 1-1000 characters.

**Response `200`**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "status": "Suspended",
  "suspensionReason": "Repeated cancellations reported by clients.",
  // remaining fields are the same as GET /api/v1/admin/nurses/{id}
  "updatedAt": "2026-01-16T11:00:00Z"
}
```

---

#### `POST /api/v1/admin/nurses/{id}/unsuspend`

Reinstate a `Suspended` nurse profile back to `Approved`.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f"
}
```

`id` is a path parameter. No body.

**Response `200`**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "status": "Approved",
  // remaining fields are the same as GET /api/v1/admin/nurses/{id}
  "updatedAt": "2026-01-16T12:00:00Z"
}
```

---

#### `POST /api/v1/admin/nurses/{id}/subscription`

Manually grant a subscription plan to a nurse.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
  "planId": 2
}
```

`id` is the nurse profile GUID in the path.

**Response `200`**

```json
{
  "id": "e2f3a4b5-c6d7-4e8f-9a0b-1c2d3e4f5a6b",
  "planId": 2,
  "planName": "Monthly",
  "price": 199,
  "offerQuota": 5,
  "isUnlimited": false,
  "quotaPeriod": "Daily",
  "startsAt": "2026-01-16T10:00:00Z",
  "endsAt": "2026-02-15T10:00:00Z",
  "status": "Active",
  "createdAt": "2026-01-16T10:00:00Z"
}
```

Returns `404 NURSE_NOT_FOUND` or `404 PLAN_NOT_FOUND`.

---

### 14.4 Admin bookings

#### `GET /api/v1/admin/bookings/flagged`

List bookings flagged for review after a nurse suspension.

**Auth:** Bearer (Admin)

**Query (optional)**

```json
{
  "page": 1,
  "pageSize": 20
}
```

**Response `200`**

```json
{
  "items": [
    {
      "id": "f1a2b3c4-d5e6-4f7a-8b9c-0d1e2f3a4b5c",
      "careRequestId": "a1b2c3d4-e5f6-4a7b-8c9d-0e1f2a3b4c5d",
      "offerId": "b2c3d4e5-f6a7-4b8c-9d0e-1f2a3b4c5d6e",
      "clientUserId": "c3d4e5f6-a7b8-4c9d-8e0f-2a3b4c5d6e7f",
      "clientFullName": "Nour Ahmed",
      "nurseProfileId": "b7d1e2f3-4a5b-4c6d-8e7f-9a0b1c2d3e4f",
      "nurseFullName": "Sara Mohamed",
      "patientProfileId": "d4e5f6a7-b8c9-4d0e-9f1a-3b4c5d6e7f8a",
      "patientFullName": "Omar Ahmed",
      "serviceType": "HourlyVisit",
      "price": 150,
      "pricingUnit": "Hour",
      "startAt": "2026-01-17T09:00:00Z",
      "endAt": "2026-01-17T11:00:00Z",
      "status": "Confirmed",
      "isFlaggedForReview": true,
      "cancelReason": null,
      "createdAt": "2026-01-16T14:00:00Z",
      "updatedAt": "2026-01-16T15:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

### 14.5 Admin subscription plans

#### `GET /api/v1/admin/subscription-plans`

List every subscription plan, including inactive and Free plans.

**Auth:** Bearer (Admin)

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": 1,
    "name": "Free",
    "price": 0,
    "durationDays": null,
    "offerQuota": 3,
    "isUnlimited": false,
    "quotaPeriod": "PerSubscription",
    "isFree": true,
    "isActive": true,
    "createdAt": "2026-01-01T00:00:00Z",
    "updatedAt": null
  }
]
```

---

#### `POST /api/v1/admin/subscription-plans`

Create a subscription plan.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "name": "Monthly",
  "price": 199,
  "durationDays": 30,
  "offerQuota": 5,
  "isUnlimited": false,
  "quotaPeriod": "Daily",
  "isActive": true
}
```

**Response `201`**

```json
{
  "id": 2,
  "name": "Monthly",
  "price": 199,
  "durationDays": 30,
  "offerQuota": 5,
  "isUnlimited": false,
  "quotaPeriod": "Daily",
  "isFree": false,
  "isActive": true,
  "createdAt": "2026-01-16T10:00:00Z",
  "updatedAt": null
}
```

---

#### `PUT /api/v1/admin/subscription-plans/{id}`

Update a subscription plan. Existing subscriptions keep their snapshot terms.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 2,
  "name": "Monthly Plus",
  "price": 249,
  "durationDays": 30,
  "offerQuota": 8,
  "isUnlimited": false,
  "quotaPeriod": "Daily",
  "isActive": true
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 2,
  "name": "Monthly Plus",
  "price": 249,
  "durationDays": 30,
  "offerQuota": 8,
  "isUnlimited": false,
  "quotaPeriod": "Daily",
  "isFree": false,
  "isActive": true,
  "createdAt": "2026-01-16T10:00:00Z",
  "updatedAt": "2026-01-17T10:00:00Z"
}
```

Returns `404 PLAN_NOT_FOUND` when missing.

---

#### `PATCH /api/v1/admin/subscription-plans/{id}/active`

Activate or deactivate a subscription plan.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 2,
  "isActive": false
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 2,
  "name": "Monthly",
  "price": 199,
  "durationDays": 30,
  "offerQuota": 5,
  "isUnlimited": false,
  "quotaPeriod": "Daily",
  "isFree": false,
  "isActive": false,
  "createdAt": "2026-01-16T10:00:00Z",
  "updatedAt": "2026-01-18T10:00:00Z"
}
```

---

### 14.6 Admin reference data

#### `GET /api/v1/admin/governorates`

List every governorate including inactive ones.

**Auth:** Bearer (Admin)

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": 1,
    "nameAr": "القاهرة",
    "nameEn": "Cairo",
    "isActive": true
  }
]
```

---

#### `PATCH /api/v1/admin/governorates/{id}/active`

Activate or deactivate a governorate.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 1,
  "isActive": false
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 1,
  "nameAr": "القاهرة",
  "nameEn": "Cairo",
  "isActive": false
}
```

Returns `404 GOVERNORATE_NOT_FOUND` when missing.

---

#### `GET /api/v1/admin/cities`

List every city including inactive ones.

**Auth:** Bearer (Admin)

**Query (optional)**

```json
{
  "governorateId": 1
}
```

**Response `200`**

```json
[
  {
    "id": 3,
    "governorateId": 1,
    "nameAr": "مدينة نصر",
    "nameEn": "Nasr City",
    "isActive": true
  }
]
```

---

#### `PATCH /api/v1/admin/cities/{id}/active`

Activate or deactivate a city.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 3,
  "isActive": false
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 3,
  "governorateId": 1,
  "nameAr": "مدينة نصر",
  "nameEn": "Nasr City",
  "isActive": false
}
```

Returns `404 CITY_NOT_FOUND` when missing.

---

#### `GET /api/v1/admin/specialties`

List every specialty including inactive ones.

**Auth:** Bearer (Admin)

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": 2,
    "nameAr": "تمريض المسنين",
    "nameEn": "Geriatric Nursing",
    "description": "Nursing care for elderly patients.",
    "isActive": true
  }
]
```

---

#### `POST /api/v1/admin/specialties`

Create a specialty.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "nameAr": "تمريض المسنين",
  "nameEn": "Geriatric Nursing",
  "description": "Nursing care for elderly patients."
}
```

**Response `201`**

```json
{
  "id": 9,
  "nameAr": "تمريض المسنين",
  "nameEn": "Geriatric Nursing",
  "description": "Nursing care for elderly patients.",
  "isActive": true
}
```

Returns `409 SPECIALTY_EXISTS` on duplicate names.

---

#### `PUT /api/v1/admin/specialties/{id}`

Update a specialty's names and description.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 9,
  "nameAr": "تمريض المسنين",
  "nameEn": "Geriatric Nursing",
  "description": "Updated description."
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 9,
  "nameAr": "تمريض المسنين",
  "nameEn": "Geriatric Nursing",
  "description": "Updated description.",
  "isActive": true
}
```

Returns `404 SPECIALTY_NOT_FOUND` or `409 SPECIALTY_EXISTS`.

---

#### `PATCH /api/v1/admin/specialties/{id}/active`

Activate or deactivate a specialty.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 9,
  "isActive": false
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 9,
  "nameAr": "تمريض المسنين",
  "nameEn": "Geriatric Nursing",
  "description": "Nursing care for elderly patients.",
  "isActive": false
}
```

---

#### `GET /api/v1/admin/services`

List every service including inactive ones, with linked specialty identifiers.

**Auth:** Bearer (Admin)

**Request:** No body.

**Response `200`**

```json
[
  {
    "id": 2,
    "nameAr": "رعاية المسنين",
    "nameEn": "Elderly Care",
    "isActive": true,
    "specialtyIds": [2, 6]
  }
]
```

---

#### `POST /api/v1/admin/services`

Create a service and link it to one or more specialties.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "nameAr": "رعاية المسنين",
  "nameEn": "Elderly Care",
  "specialtyIds": [2, 6]
}
```

**Response `201`**

```json
{
  "id": 7,
  "nameAr": "رعاية المسنين",
  "nameEn": "Elderly Care",
  "isActive": true,
  "specialtyIds": [2, 6]
}
```

Returns `409 SERVICE_EXISTS` on duplicate names.

---

#### `PUT /api/v1/admin/services/{id}`

Update a service and replace its specialty links.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 7,
  "nameAr": "رعاية المسنين",
  "nameEn": "Elderly Care",
  "specialtyIds": [2, 6]
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 7,
  "nameAr": "رعاية المسنين",
  "nameEn": "Elderly Care",
  "isActive": true,
  "specialtyIds": [2, 6]
}
```

Returns `404 SERVICE_NOT_FOUND` or `409 SERVICE_EXISTS`.

---

#### `PATCH /api/v1/admin/services/{id}/active`

Activate or deactivate a service.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "id": 7,
  "isActive": false
}
```

`id` is a path parameter.

**Response `200`**

```json
{
  "id": 7,
  "nameAr": "رعاية المسنين",
  "nameEn": "Elderly Care",
  "isActive": false,
  "specialtyIds": [2, 6]
}
```

---

## 15. Payments and Settlements

Payments are created in `Pending` state with an amount taken from the server-side booking or plan. Payment status changes only through signed provider webhooks. Booking completion creates a nurse settlement snapshot; cancellation inside the free-cancel window automatically refunds the paid amount.

### `POST /api/v1/bookings/{id}/payments`

Create a pending payment for the signed-in client's booking and return provider checkout details.

**Auth:** Bearer (Client)

**Request:** No body. `id` is a path parameter.

Possible failures: `404 BOOKING_NOT_FOUND`, `409 BOOKING_NOT_PAYABLE`, `409 PAYMENT_ALREADY_PAID`, `409 PAYMENT_PROVIDER_NOT_CONFIGURED`, `503 PAYMENT_PROVIDER_ERROR`.

**Response `201`**

```json
{
  "paymentId": "2c1d0e9f-8a7b-4c6d-9e8f-7a6b5c4d3e2f",
  "purpose": "Booking",
  "bookingId": "7a6b5c4d-3e2f-4a1b-9c8d-7e6f5a4b3c2d",
  "nurseSubscriptionId": null,
  "amount": 450,
  "currency": "EGP",
  "provider": "Fake",
  "providerReference": "fake-2c1d0e9f8a7b4c6d9e8f7a6b5c4d3e2f",
  "status": "Pending",
  "checkoutUrl": "https://checkout.fake-payments.local/pay/fake-2c1d0e9f8a7b4c6d9e8f7a6b5c4d3e2f",
  "createdAt": "2026-12-24T10:10:00Z"
}
```

---

### `POST /api/v1/webhooks/payments/{provider}`

Process a signed provider callback. The raw JSON body is verified with the provider signature before parsing. Replayed events with the same provider event identifier are acknowledged with `processed: false` and no state change.

**Auth:** Anonymous, provider signature required. Signature is read from `X-Webhook-Signature`, `X-Signature`, or the `hmac`/`signature` query parameter.

**Request**

```json
{
  "eventId": "event-1",
  "providerReference": "fake-2c1d0e9f8a7b4c6d9e8f7a6b5c4d3e2f",
  "status": "Paid"
}
```

For the `Fake` provider the signature is hex HMAC-SHA256 of the raw payload using `Payments:FakeWebhookSecret` (an optional `sha256=` prefix is accepted). The `Paymob` provider verifies its transaction HMAC-SHA512.

Possible failures: `400 INVALID_WEBHOOK_SIGNATURE`, `400 INVALID_WEBHOOK_PAYLOAD`, `404 PAYMENT_PROVIDER_NOT_FOUND`.

**Response `200`**

```json
{
  "processed": true,
  "message": "Webhook processed."
}
```

---

### `GET /api/v1/payments?page=&pageSize=`

List the signed-in user's own payments, newest first.

**Auth:** Bearer (any authenticated user)

**Response `200`**

```json
{
  "items": [
    {
      "id": "2c1d0e9f-8a7b-4c6d-9e8f-7a6b5c4d3e2f",
      "purpose": "Booking",
      "bookingId": "7a6b5c4d-3e2f-4a1b-9c8d-7e6f5a4b3c2d",
      "nurseSubscriptionId": null,
      "payerUserId": "9e8f7a6b-5c4d-3e2f-4a1b-9c8d7e6f5a4b",
      "amount": 450,
      "currency": "EGP",
      "provider": "Fake",
      "providerReference": "fake-2c1d0e9f8a7b4c6d9e8f7a6b5c4d3e2f",
      "status": "Paid",
      "paidAt": "2026-12-24T10:15:00Z",
      "createdAt": "2026-12-24T10:10:00Z",
      "updatedAt": "2026-12-24T10:15:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

### `GET /api/v1/bookings/{id}/payments`

List payments for a booking. Visible to the booking's client, its nurse, and admins; other users receive `404 BOOKING_NOT_FOUND`.

**Auth:** Bearer (booking party or Admin)

**Response `200`** — array of payment objects shaped as above.

---

### `POST /api/v1/admin/payments/{id}/refund`

Refund part or all of a paid payment. Refund amount must be greater than zero and no more than the paid amount minus earlier completed refunds. Payment status becomes `PartiallyRefunded` or `Refunded`.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "amount": 100,
  "reason": "Service could not be delivered."
}
```

Possible failures: `400 VALIDATION_ERROR`, `404 PAYMENT_NOT_FOUND`, `409 PAYMENT_NOT_REFUNDABLE`, `409 REFUND_EXCEEDS_PAID_AMOUNT`, `409 REFUND_FAILED`, `409 PAYMENT_PROVIDER_NOT_CONFIGURED`, `503 PAYMENT_PROVIDER_ERROR`.

**Response `200`**

```json
{
  "id": "6f5e4d3c-2b1a-4c9d-8e7f-6a5b4c3d2e1f",
  "paymentId": "2c1d0e9f-8a7b-4c6d-9e8f-7a6b5c4d3e2f",
  "amount": 100,
  "reason": "Service could not be delivered.",
  "status": "Completed",
  "providerReference": "fake-refund-6f5e4d3c2b1a4c9d8e7f6a5b4c3d2e1f",
  "createdByUserId": "1a2b3c4d-5e6f-4a7b-8c9d-0e1f2a3b4c5d",
  "createdAt": "2026-12-24T10:20:00Z"
}
```

---

### `GET /api/v1/admin/settlements?status=&page=&pageSize=`

List nurse settlements, optionally filtered by `Pending` or `Paid`.

**Auth:** Bearer (Admin)

Possible failures: `400 VALIDATION_ERROR` when `status` is invalid.

**Response `200`**

```json
{
  "items": [
    {
      "id": "3c2d1e0f-9a8b-4c7d-8e6f-5a4b3c2d1e0f",
      "bookingId": "7a6b5c4d-3e2f-4a1b-9c8d-7e6f5a4b3c2d",
      "nurseProfileId": "5a4b3c2d-1e0f-4a9b-8c7d-6e5f4a3b2c1d",
      "nurseFullName": "Mona Hassan",
      "grossAmount": 450,
      "commissionPercent": 10,
      "commissionAmount": 45,
      "netAmount": 405,
      "status": "Pending",
      "paidAt": null,
      "payoutReference": null,
      "createdAt": "2026-12-24T14:00:00Z"
    }
  ],
  "page": 1,
  "pageSize": 20,
  "total": 1
}
```

---

### `POST /api/v1/admin/settlements/{id}/mark-paid`

Mark a pending settlement as paid and record the payout reference.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "payoutReference": "PAYOUT-2026-0001"
}
```

Possible failures: `400 VALIDATION_ERROR`, `404 SETTLEMENT_NOT_FOUND`, `409 SETTLEMENT_ALREADY_PAID`.

**Response `200`** — updated settlement object with `"status": "Paid"`, `paidAt`, and `payoutReference`.

---

### `GET /api/v1/admin/settings`

Return platform settings including commission, request expiry, auto-confirm, free-cancel, chat read-only days, quota time zone, and quota refund flag.

**Auth:** Bearer (Admin)

**Response `200`**

```json
{
  "commissionPercent": 0,
  "requestExpiryHoursBeforeStart": 2,
  "bookingAutoConfirmHours": 24,
  "bookingFreeCancelHours": 24,
  "chatReadOnlyAfterDays": 7,
  "quotaTimeZone": "Africa/Cairo",
  "quotaRefundOnWithdraw": false
}
```

---

### `PUT /api/v1/admin/settings`

Update one or more settings. Omitted fields stay unchanged. Commission must be between 0 and 100, `requestExpiryHoursBeforeStart` and `bookingFreeCancelHours` must be zero or greater, `bookingAutoConfirmHours` and `chatReadOnlyAfterDays` must be greater than zero, and `quotaTimeZone` must be a valid IANA time zone.

**Auth:** Bearer (Admin)

**Request**

```json
{
  "commissionPercent": 10,
  "bookingFreeCancelHours": 48
}
```

Possible failures: `400 VALIDATION_ERROR` with field-specific errors.

**Response `200`** — full settings object shaped as `GET /api/v1/admin/settings`.

---

## Suggested learning flow

1. Register a `Client` and a `Nurse`: `POST /api/v1/auth/register`.
2. Verify both phones: `POST /api/v1/auth/verify-otp`; log in: `POST /api/v1/auth/login`.
3. Browse reference data: governorates, cities, specialties, services.
4. Nurse builds the profile: create profile, set services, areas, rates, availability, upload a file, attach a document, submit.
5. Admin reviews the nurse: list pending nurses, start review, approve (Free subscription is bootstrapped).
6. Nurse checks subscription and quota: `GET /api/v1/nurse/subscription`, `GET /api/v1/nurse/subscription/quota`.
7. Client creates a patient and a care request.
8. Nurse discovers eligible requests and submits an offer.
9. Client compares offers, rejects some, and accepts one (creates a booking).
10. Nurse starts the booking: `POST /api/v1/bookings/{id}/start`.
11. Client and nurse confirm completion: `POST /api/v1/bookings/{id}/confirm-completion` (creates a pending nurse settlement).
12. Client pays a booking: `POST /api/v1/bookings/{id}/payments`; simulate the signed provider callback with `POST /api/v1/webhooks/payments/Fake`.
13. Review payments, refunds, settlements, and platform settings as Admin.
14. Explore cancellations, admin flagged bookings, and admin reference management from the same patterns.



