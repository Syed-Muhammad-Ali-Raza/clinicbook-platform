# ClinicBook API Documentation

## Overview

The ClinicBook API is a RESTful HTTP API built with ASP.NET Core.

- **Base path:** `/api/v1`
- **Format:** JSON request/response bodies
- **Errors:** RFC 7807 Problem Details (`application/problem+json`) with a `traceId`
- **Docs UI (development):** `/swagger`
- **OpenAPI spec:** `/swagger/v1/swagger.json`
- **Public app (GitHub Pages SPA):** https://syed-muhammad-ali-raza.github.io/clinicbook-platform/
- **Same-origin alternative:** https://clinicbook-platform.onrender.com
- **Deployed API base URL:** `https://clinicbook-platform.onrender.com/api/v1`
- **SignalR hub:** `https://clinicbook-platform.onrender.com/api/v1/hubs/notifications`

## Authentication & session (Phase 2)

- **Session model:** HttpOnly cookie-based JWT. Tokens are never returned in response bodies for storage in browser JS storage. The GitHub Pages split deployment uses `SameSite=None; Secure`; a single-origin deployment may use `Strict` instead.
  - Access token cookie: `cb_access` (HttpOnly, Secure in non-dev, `Path=/api`, short-lived; ~15 min)
  - Refresh token cookie: `cb_refresh` (HttpOnly, Secure in non-dev, `Path=/api/v1/auth`, longer-lived; ~14 days)
  - CSRF cookie: `cb_csrf` (`Path=/`, host-only on the API domain)
- **CSRF protection:** Unsafe methods (`POST`, `PUT`, `PATCH`, `DELETE`) require a valid `Origin`/`Referer` (when present) and a matching double-submit token: cookie `cb_csrf` must equal header `X-CSRF-TOKEN` (configurable). Call `GET /api/v1/auth/csrf` first; the response includes `csrfToken` in JSON so cross-origin SPAs can cache it in memory. Successful login and refresh responses also include the rotated `csrfToken`.
- **Refresh rotation & reuse detection:** Refresh tokens are opaque, stored server-side as SHA-256 hashes in token families. Each refresh rotates the token; presenting a revoked/rotated refresh token revokes the entire token family and forces re-login.
- **Rate limiting:** Strict limits on auth-sensitive endpoints (login/register/verify/forgot/reset), separate policy for refresh, and a global per-user/per-IP limiter. Exceeded limits return `429 Too Many Requests`.
- **Authorization:** Authenticated endpoints require a valid access cookie; unauthenticated requests receive `401`.

## Health endpoints

| Method | Path | Description | Auth |
| --- | --- | --- | --- |
| GET | `/health/live` | Liveness probe (process is running) | None |
| GET | `/health/ready` | Readiness probe (dependencies such as PostgreSQL/Redis when configured) | None |

## Auth endpoints

Base: `/api/v1/auth`

| Method | Path | Description | Auth | CSRF / Notes |
| --- | --- | --- | --- | --- |
| GET | `/csrf` | Ensures/returns a CSRF token for double-submit protection | None | Safe (no CSRF header required) |
| POST | `/register` | Registers a new user (Patient role by default) and triggers email verification flow | None | Required; rate-limited (`auth-strict`) |
| POST | `/login` | Authenticates user and sets auth cookies; may return MFA challenge | None | Required; rate-limited (`auth-strict`) |
| POST | `/refresh` | Rotates refresh token and issues a new access token (cookies) | None (uses refresh cookie) | Required; rate-limited (`auth-refresh`) |
| POST | `/logout` | Revokes current refresh token (if present) and clears auth cookies | None | Required |
| POST | `/verify-email` | Confirms a user's email address with verification token | None | Required; rate-limited (`auth-strict`) |
| POST | `/forgot-password` | Initiates password reset (generic response) | None | Required; rate-limited (`auth-strict`) |
| POST | `/reset-password` | Resets password with token and revokes active refresh tokens | None | Required; rate-limited (`auth-strict`) |
| GET | `/me` | Returns the current authenticated user | Required | Safe |
| GET | `/mfa/setup` | Returns TOTP shared key/otpauth URI for authenticator setup | Required | Safe |
| POST | `/mfa/enable` | Verifies TOTP code and enables MFA; returns recovery codes | Required | Required |
| POST | `/mfa/disable` | Disables MFA for the current user | Required | Required |

### Common request/response notes

- **`POST /register`** body: `{ "email", "password", "firstName", "lastName", "phoneNumber?" }` → `201 Created` with `{ "user", "message" }` on success.
- **`POST /login`** body: `{ "email", "password", "twoFactorCode?", "recoveryCode?" }` → `200 OK` with `{ "user", "requiresMfa": false }` and auth cookies set on success, or `{ "user", "requiresMfa": true, "reason" }` when MFA is required/not satisfied.
- **`POST /refresh`**: no body required (uses `cb_refresh` cookie) → `200 OK` with rotated cookies and `{ "user" }`; `401` if missing/invalid/expired/reused (cookies cleared on failure).
- **`GET /me`**: `200 OK` with `{ "user": { "id", "email", "firstName", "lastName", "emailConfirmed", "roles", "clinicId", "mfaEnabled" } }`.
- **MFA**: `POST /mfa/enable` body `{ "code" }` returns `{ "recoveryCodes": [...] }` on success.
- **Errors**: `400` validation, `401` unauthorized/invalid credentials or session, `403` CSRF/origin/forbidden, `409` conflict (e.g. email in use), `429` rate limited, `5xx` unexpected. Error responses use Problem Details and include `traceId`.

## Provider and scheduling endpoints (Phase 3)

### Clinics

Base: `/api/v1/clinics`

| Method | Path | Description | Auth |
| --- | --- | --- | --- |
| GET | `/` | List clinics (paged, optional `search`) | None |
| GET | `/{id}` | Get clinic by id | None |
| POST | `/` | Create clinic | Admin |
| GET | `/{clinicId}/holidays` | List clinic holidays | None |
| POST | `/{clinicId}/holidays` | Create holiday | Admin, ClinicManager |
| DELETE | `/{clinicId}/holidays/{holidayId}` | Delete holiday | Admin, ClinicManager |

### Specialties

Base: `/api/v1/specialties`

| Method | Path | Description | Auth |
| --- | --- | --- | --- |
| GET | `/` | List specialties | None |
| POST | `/` | Create specialty | Admin, ClinicManager |

### Providers

Base: `/api/v1/providers`

| Method | Path | Description | Auth |
| --- | --- | --- | --- |
| GET | `/` | List providers (paged; `search`, `clinicId`, `specialtyId`) | None |
| GET | `/{id}` | Get provider details | None |
| POST | `/` | Create provider | Admin, ClinicManager |
| PUT | `/{id}` | Update provider | Admin, ClinicManager |
| GET | `/{id}/schedule` | Get provider weekly schedule | None |
| GET | `/{id}/slots?date=YYYY-MM-DD&serviceId={guid}&timeZone={iana}` | Get available slots (30s cached; `timeZone` optional) | None |
| PUT | `/{id}/schedule` | Replace provider weekly schedule (with breaks) | Admin, ClinicManager, Doctor (own) |
| GET | `/{id}/time-off` | List provider time off | Admin, ClinicManager, Doctor, Receptionist |
| POST | `/{id}/time-off` | Create provider time off | Admin, ClinicManager, Doctor (own) |
| DELETE | `/{id}/time-off/{timeOffId}` | Delete provider time off | Admin, ClinicManager, Doctor (own) |

#### Provider availability

`GET /api/v1/providers/{id}/slots`

| Query parameter | Required | Description |
| --- | --- | --- |
| `date` | Yes | Requested date (`YYYY-MM-DD`) in the clinic's local calendar. |
| `serviceId` | Yes | Service whose duration and provider/clinic scope determine slot length. |
| `timeZone` | No | IANA/Windows time zone for `displayStart`/`displayEnd`; defaults to the clinic time zone. |

Responses: `200` with `providerId`, `date`, `serviceId`, `timeZoneId`, and `slots[]` (each slot includes `startUtc`, `endUtc`, `displayStart`, `displayEnd`, `clinicLocalStart`, and `clinicLocalEnd`); `400` for invalid/out-of-range queries or a service not offered by the provider; `404` for an unknown/inactive provider or missing service/clinic. Availability is cached for 30 seconds and invalidated when schedules, breaks, time off, holidays, or services change.

### Services

Base: `/api/v1/services`

| Method | Path | Description | Auth |
| --- | --- | --- | --- |
| GET | `/` | List services (paged; `clinicId`, `providerId`, `isActive`) | None |
| POST | `/` | Create service | Admin, ClinicManager |

## Appointment endpoints (Phase 5)

Base: `/api/v1/appointments`

All endpoints require authentication. Patients can access only their own appointments; staff roles (`Admin`, `ClinicManager`, `Doctor`, `Receptionist`) can access appointments in their clinic scope. Unsafe methods require CSRF protection. Mutation endpoints use the `booking` rate-limit policy.

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| POST | `/hold` | Rechecks availability, acquires a short-lived slot lock, and creates a `Held` appointment plus tracked `SlotHold` | Patient/staff; `Idempotency-Key` header recommended; `201 Created` |
| POST | `/{id}/confirm` | Confirms an appointment once payment requirements are satisfied; free appointments confirm directly | Owner/staff; `200 OK` |
| POST | `/{id}/cancel` | Cancels an appointment, releases the hold, and issues a policy-based refund when a captured payment exists | Owner/staff; `200 OK` |
| POST | `/{id}/reschedule` | Moves an unpaid `Held` appointment to another available slot | Owner/staff; `200 OK` |
| GET | `?page=1&pageSize=20` | Lists appointments belonging to the current patient (page size capped at 100) | Patient/staff; `200 OK` |
| GET | `/{id}` | Gets an appointment by id | Owner/staff; `200 OK` |

Request bodies:

- `POST /hold`: `{ "providerId": "guid", "serviceId": "guid", "startUtc": "ISO-8601" }`
- `POST /{id}/cancel`: `{ "reason": "Patient request" }`
- `POST /{id}/reschedule`: `{ "startUtc": "ISO-8601" }`

Appointment responses include `id`, `clinicId`, `providerId`, `serviceId`, `patientId`, `startUtc`, `endUtc`, `status`, `priceMinor`, `currencyCode`, `confirmedAtUtc`, `cancellationReason`, and `rescheduleCount`.

Status values: `Held`, `PendingPayment`, `Confirmed`, `Completed`, `Cancelled`, `NoShow`, `Expired`. Transitions are enforced in the `Appointment` entity. Availability responses subtract active appointments and unexpired holds; availability is invalidated after booking, cancellation, rescheduling, and hold expiry.

Errors: `400` validation, `401` unauthenticated, `403` IDOR/scope violation, `404` unknown appointment/provider/service, `409` slot conflict or invalid state transition, `422` FluentValidation failure, `429` rate limited.

> Hold expiry is implemented as the internal `ExpireSlotHoldsCommand`; it is invoked by a background job in Phase 7 and is not exposed as a public HTTP endpoint.

## Payment endpoints (Phase 6)

Base: `/api/v1/payments`

Unsafe methods require CSRF protection except the Stripe webhook. Card details never reach this API; Stripe hosts checkout.

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| POST | `/checkout` | Creates a Stripe Checkout Session for a held paid appointment and moves the appointment to `PendingPayment` | Owner/staff; `Idempotency-Key` header required; `200 OK` |
| POST | `/webhook` | Verifies Stripe signature, records the event id, and confirms the appointment or refunds late payments for expired/cancelled/no-show appointments | Anonymous; `Stripe-Signature` header required; idempotent; `200 OK` |
| POST | `/{id}/refund` | Issues a full or partial refund through Stripe and records a `Refund` | `Admin` or `ClinicManager` only; clinic scope enforced; `200 OK` |

Request bodies:

- `POST /checkout`: `{ "appointmentId": "guid" }` with header `Idempotency-Key: <client-generated-key>`
- `POST /{id}/refund`: `{ "amountMinor": 5000, "reason": "Administrative refund" }` (omit `amountMinor` to refund the remaining balance)

Responses: checkout returns `{ "paymentId", "checkoutUrl", "status" }`; refund returns `{ "id", "paymentId", "amountMinor", "status", "stripeRefundId" }`; webhook returns `{ "processed", "duplicate" }`. The webhook never trusts the redirect; only a verified webhook can confirm payment. Duplicate event ids are ignored.

Stripe credentials are read from `Stripe__SecretKey` and `Stripe__WebhookSecret`; no card data or secrets are stored in the application database.

## Notification endpoints (Phase 7)

Base: `/api/v1/notifications`

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| GET | `` | Lists the current user's in-app notifications, newest first | Owner only; `page` and `pageSize` (max 100); `200 OK` |
| GET | `/preferences` | Returns the current user's notification preferences | Owner only; returns defaults when none saved; `200 OK` |
| PUT | `/preferences` | Creates or updates email/SMS/in-app and reminder preferences | Owner only; CSRF required; `200 OK` |
| POST | `/{id}/read` | Marks one notification as read | Owner only; CSRF required; `204 No Content` |

Notification responses include `id`, `userId`, `channel`, `title`, `message`, `status`, `createdAtUtc`, `sentAtUtc`, `readAtUtc`, `relatedEntityType`, and `relatedEntityId`. Preference updates accept `{ "emailEnabled": true, "smsEnabled": false, "inAppEnabled": true, "reminder24hEnabled": true, "reminder2hEnabled": true }`.

Delivery is preference-aware and channel-based: email uses `IEmailSender`, SMS uses `ISmsSender` (logging implementation by default), and in-app notifications are persisted and pushed over SignalR. Notification delivery failures are recorded on the in-app record and do not fail the originating request.

## Real-time notifications (Phase 7)

Authenticated SignalR hub: `/api/v1/hubs/notifications`.

The hub uses the same HttpOnly access-token cookie as the REST API. On connect, the user is added to `user:{userId}` and, when the user is linked to a provider, `provider:{providerId}`. The server sends the `notificationReceived` event with the notification payload to the user group.

SignalR `negotiate` is a POST, so the CSRF middleware validates the Origin/Referer but does not require the double-submit token for that single path. When Redis is configured, the hub uses the StackExchange.Redis backplane so events reach clients connected to any API instance.

## Scheduled jobs (Phase 7, internal)

Hangfire runs these idempotent recurring jobs when a PostgreSQL connection string is configured; the dashboard is mounted at `/hangfire` and is restricted to `Admin` users:

| Job | Schedule | Purpose |
| --- | --- | --- |
| `expire-slot-holds` | Every minute | Expires stale holds and held appointments, then invalidates availability caches |
| `process-outbox` | Every minute | Publishes pending integration events from `OutboxMessages` in batches |
| `appointment-reminders` | Every minute | Schedules and sends 24-hour and 2-hour reminders with duplicate suppression |
| `mark-no-shows` | Hourly | Marks confirmed appointments past their end time plus the grace window as `NoShow` |
| `cleanup-expired-data` | Daily | Removes expired refresh tokens and aged audit, notification, and outbox records |

Domain events are written to `OutboxMessages` in the same database transaction as the originating change. The outbox processor publishes them afterwards, so notification delivery is retry-safe and cannot be lost on a process crash between commit and dispatch.

## Medical notes and attachments (Phase 8)

Base: `/api/v1/appointments/{appointmentId}/medical-notes` and `/api/v1/appointments/{appointmentId}/attachments`.

All endpoints enforce resource-based authorization in handlers: patients may read only their own records, doctors only their own patients, clinic managers/receptionists only within their clinic scope, and admins globally. Only doctors, clinic managers, and admins may write notes or upload files. Every create, update, archive, list, and download is written to the audit log without note content or file names.

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| POST | `/medical-notes` | Creates an encrypted note | Write access; CSRF required; `201 Created` |
| GET | `/medical-notes` | Lists notes for an appointment | Read access; `page`/`pageSize` (max 100); decrypted for authorized caller |
| GET | `/medical-notes/{noteId}` | Reads one note | Read access; decrypted for authorized caller |
| PUT | `/medical-notes/{noteId}` | Updates a note | Write access; CSRF required |
| DELETE | `/medical-notes/{noteId}` | Archives a note | Write access; CSRF required; `204 No Content` |
| POST | `/attachments` | Uploads an encrypted attachment | Multipart `file`; CSRF required; `Idempotency-Key`; `201 Created` |
| GET | `/attachments` | Lists attachment metadata | Read access; file names decrypted for authorized caller |
| GET | `/attachments/{attachmentId}/download-url` | Creates a short-lived signed URL | Read access; `10` minute lifetime by default |
| GET | `/attachments/{attachmentId}/content?expires=...&signature=...` | Downloads decrypted content | Signed URL must be unexpired and unmodified; `403` on tampering/expiry |
| DELETE | `/attachments/{attachmentId}` | Archives an attachment and deletes stored bytes | Write access; CSRF required; `204 No Content` |

Uploads are limited to `10,000,000` bytes and validated against an extension/MIME/magic-byte allow-list (`.pdf`, `.png`, `.jpg`, `.jpeg`, `.docx`). Files are scanned through `IVirusScanner` (a no-op hook is registered by default), encrypted with AES-GCM before storage, given random storage keys outside the web root, and served only through the authorized content endpoint. Repeating an upload with the same `Idempotency-Key` returns the original attachment metadata.

## Admin endpoints (Phase 9)

Base: `/api/v1/admin`

All endpoints require authentication and the `Admin` role. Handlers repeat the role check through `IAuthorizedRequest`, and report/user/clinic queries additionally enforce the caller's clinic scope when the caller has one. Unsafe methods require CSRF protection. Report reads, user-directory searches, user updates, and clinic mutations are written to `AuditLogs` without storing personal, medical, or token data in the audit details.

### Reports

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| GET | `/reports/overview` | Dashboard KPIs (revenue by currency, bookings, completed appointments, utilization, no-show rate) | Admin; `200 OK` |
| GET | `/reports/revenue` | Revenue totals and daily points grouped by ISO currency | Admin; `200 OK` |
| GET | `/reports/no-shows` | Completed/no-show counts and rate | Admin; `200 OK` |
| GET | `/reports/utilization` | Booked versus available provider minutes | Admin; `200 OK` |

Common query parameters:

- `fromUtc`, `toUtc`: optional ISO-8601 UTC instants. When omitted, the window defaults to the last 30 days ending now. `toUtc` must be after `fromUtc`, and the window cannot exceed 365 days.
- `clinicId`: optional clinic filter. A clinic-scoped caller cannot request another clinic.
- `providerId`: supported by `/reports/utilization` only.

Report semantics:

- Revenue uses succeeded/partially-refunded/refunded payments whose `PaidAtUtc` falls inside the window and whose appointment belongs to the selected clinic. Amounts are grouped by currency; no FX conversion is performed. `netMinor = grossMinor - refundedMinor`.
- No-show rate is `noShows / (completed + noShows) * 100`, rounded to two decimals, and is `0` when there are no finalized appointments.
- Utilization is `bookedMinutes / availableMinutes * 100`. `availableMinutes` is derived from active provider working schedules minus breaks, time off, and clinic holidays, converted from each clinic's IANA time zone to UTC. Values above 100 are possible if overbooking occurs.

### Audit trail

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| GET | `/audit-logs` | Searches the audit trail | Admin; paged; `200 OK` |

Filters: `fromUtc`, `toUtc`, `userId`, `action` (prefix match), `outcome`, `entityType`, `entityId`, `page`, `pageSize` (maximum 100). Responses use `PagedResult<AuditLogDto>` with `items`, `totalCount`, `page`, `pageSize`, `totalPages`, `hasNextPage`, and `hasPreviousPage`.

### User management

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| GET | `/users` | Lists identity users | Admin; paged; `200 OK` |
| PUT | `/users/{id}` | Replaces roles and updates clinic scope/active state | Admin; CSRF required; `200 OK` |

`GET /users` filters: `search` (email/first/last name), `role`, `clinicId`, `isActive`, `page`, `pageSize`. `isActive=false` returns soft-deleted users; omitting it returns active users only.

`PUT /users/{id}` body: `{ "roles": ["Patient"], "clinicId": null, "isActive": true }`. Roles must be non-empty, unique, and one of `Admin`, `ClinicManager`, `Doctor`, `Receptionist`, `Patient`. Administrators cannot modify their own account through this endpoint. Disabling a user revokes all active refresh tokens.

### Clinic management

| Method | Path | Description | Auth / Notes |
| --- | --- | --- | --- |
| PUT | `/clinics/{id}` | Updates clinic profile and active state | Admin; CSRF required; `200 OK` |
| DELETE | `/clinics/{id}` | Soft-deletes a clinic | Admin; CSRF required; `204 No Content` |

`PUT /clinics/{id}` body: `{ "name", "address?", "phone?", "email?", "timeZone", "isActive" }`. Unknown clinics return `404`.

### Errors

- `400` for invalid report windows, page sizes, roles, or clinic fields.
- `401` unauthenticated, `403` non-admin/out-of-scope/CSRF failure, `404` unknown clinic/user, `409` concurrency conflict on clinic updates/deletes.

## Web client (Phase 10)

The React/TypeScript/Vite client lives in `src/clinicbook-web` and consumes only the endpoints documented here.

- **Auth:** all requests use `credentials: 'include'`; no JWT or refresh token is stored in JavaScript. The app learns identity from `GET /api/v1/auth/me`.
- **CSRF:** unsafe requests call `GET /api/v1/auth/csrf`, read `cb_csrf`, and send it as `X-CSRF-TOKEN`.
- **Idempotency:** booking holds and Stripe checkout create a fresh `Idempotency-Key` header per attempt.
- **Pages:** provider search/detail, booking wizard and result pages, patient dashboard/appointments, doctor schedule, notifications, and admin reports/audit/users.
- **Real-time:** authenticated SignalR connection to `/api/v1/hubs/notifications` with the `notificationReceived` event.
- **Local development:** `npm run dev` serves on `http://localhost:5173` and proxies `/api` to `http://localhost:8080`.
