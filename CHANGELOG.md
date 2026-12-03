# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
- GitHub Pages frontend deployment with SPA deep-link fallback, absolute Render API build defaults, automatic Pages enablement, and automatic deployment from `main`.
- Cross-origin API support for the GitHub Pages SPA: configurable cookie SameSite mode, explicit CORS/CSRF origin allow-listing, and CSRF/token rotation values returned in auth JSON responses.
- Free full-stack deployment blueprint for Render, Neon Postgres, and Upstash Redis in `render.yaml` and `docs/deployment.md`.
- Single-origin production image that builds the Vite SPA into `docker/Dockerfile.api` and serves SPA routes from ASP.NET Core with an HTML-specific content security policy.
- Optional startup EF Core migrations and reverse-proxy forwarded-header support for hosted deployments.
- README screenshot gallery with in-repo product UI previews for provider search, booking/checkout, doctor scheduling, and admin analytics.
- Phase 1 (Foundation): initial solution structure following Clean Architecture (`Domain`, `Application`, `Infrastructure`, `Api`) with test projects.
- Central package management (`Directory.Packages.props`), shared build props, `.editorconfig`, and repository hygiene files.
- Domain building blocks: `BaseEntity`, `AuditableEntity`, `ValueObject`, `IDomainEvent`, `Result`/`Error`, domain exceptions.
- Application building blocks: CQRS abstractions, repository/specification/UoW interfaces, `PagedQuery`/`PagedResult`/`ApiResponse`, validation/authorization exceptions, and MediatR pipeline behaviors (logging, validation, authorization, caching, transaction, performance).
- Infrastructure scaffolding: EF Core `AppDbContext`, generic repository, unit of work, domain event dispatcher, system clock/current user stubs, DI registration.
- API bootstrap: Serilog logging, correlation ID and global exception handling middleware (ProblemDetails), health checks (`/health/live`, `/health/ready`), Swagger (development).
- Docker Compose environment with API, PostgreSQL, Redis, Seq, and MailHog plus Dockerfiles and nginx config.
- Documentation: `AGENTS.md`, `README.md`, `SECURITY.md`, `CONTRIBUTING.md`, `.env.example`, and initial docs/spec placeholders.
- Phase 2 (Identity & security, in progress): ASP.NET Core Identity integration with cookie-based JWT access/refresh flow, refresh token rotation with family-based reuse detection, CSRF/origin protection, rate limiting policies, security headers, MFA (TOTP) endpoints/setup, and audit logging for auth actions.
- Auth API endpoints under `/api/v1/auth` (register, login, refresh, logout, verify/reset password, current user, MFA) with MediatR handlers/validators and initial EF Core identity migration.
- API integration tests for core auth flows (cookies, refresh rotation/reuse detection, CSRF enforcement, authz checks, and rate limiting) using an in-memory test host; auth API documentation updates.
- Phase 3 (Provider and scheduling management): domain entities/configurations for clinics, specialties, providers, provider specialties, services, working schedules, schedule breaks, time offs, and holidays with soft-delete/query filters, indexes, and concurrency tokens.
- Phase 3 application features: MediatR commands/queries/validators/handlers for clinic/specialty/provider/service/schedule/time-off/holiday management, including role and provider-ownership checks.
- Phase 3 API endpoints: `/api/v1/clinics`, `/api/v1/specialties`, `/api/v1/providers` (including schedule and time-off subroutes), and `/api/v1/services` with thin controllers and Result-to-ProblemDetails mapping.
- Phase 3 tests and docs: application unit tests for scheduling handlers/validators, API integration tests for provider/scheduling flows, EF Core migration `Phase3ProviderScheduling`, and updated API docs.
- Phase 4 (Slot engine): deterministic `SlotCalculator` with DST, midnight-crossing, overlapping-break, buffer, notice, and advance-window handling.
- Phase 4 availability API `GET /api/v1/providers/{id}/slots` with timezone display conversion, 30-second Redis caching, and invalidation on schedule/time-off/holiday/service changes.
- Phase 4 tests and configuration: exhaustive `SlotCalculator` unit tests, availability handler/validator/cache tests, API endpoint tests, and validated `Booking` options in `appsettings.json`/`.env.example`.
- Dependency merge compatibility: pinned `System.Text.Json`, suppressed .NET 8 TFM warnings from newer packages, and forwarded cancellation tokens through MediatR behaviors.
- Phase 5 (Booking): `Appointment`, `Patient`, and `SlotHold` aggregates with an enforced status machine, refund policy, resource-based access guard, and optimistic concurrency.
- Phase 5 booking flow: hold, confirm, cancel, reschedule, list/detail, and internal hold-expiry commands with validators, handlers, DTOs, and `/api/v1/appointments` endpoints.
- Phase 5 double-booking defense: `ISlotLock` (Redis or in-process), filtered unique database index on active appointments, tracked holds, and `409` mapping for concurrency conflicts.
- Phase 4/5 integration: availability queries now subtract active appointments and unexpired holds; availability cache invalidation runs after booking mutations.
- Phase 6 (Payments): `IPaymentGateway` abstraction, Stripe hosted checkout, signature-verified idempotent webhooks, refunds, and automatic refunds for late payments on expired/cancelled/no-show appointments.
- Phase 5/6 persistence: `Phase5BookingAndPayments` EF Core migration, entity configurations, indexes, and updated model snapshot.
- Phase 5/6 tests: domain state-machine/refund tests, booking policy and conflict tests, webhook idempotency/late-refund tests, refund authorization tests, and end-to-end booking API tests.
- API documentation entries for all appointment and payment endpoints, including idempotency, CSRF, and authorization requirements.
- Phase 7 (Jobs & notifications): Hangfire recurring jobs for hold expiry, outbox processing, 24h/2h reminders, no-show marking, and expired-data cleanup, with an admin-only dashboard.
- Phase 7: reliable outbox persistence of domain events in the same transaction as the originating change, plus an idempotent batch publisher.
- Phase 7: preference-aware email/SMS/in-app notification channels, persisted in-app notifications, notification REST endpoints, and an authenticated SignalR hub with Redis backplane support.
- Phase 8 (Medical records): encrypted medical notes with resource-based authorization, audit logging, and create/update/archive/read endpoints.
- Phase 8: encrypted attachment uploads with extension/MIME/magic-byte validation, a virus-scan hook, idempotency keys, random storage keys, and short-lived signed download URLs.
- API documentation entries for notification, SignalR, scheduled-job, medical note, and attachment features.
- Phase 7/8 persistence: `Phase7NotificationsAndMedicalRecords` EF Core migration covering the outbox, notifications, preferences, reminders, encrypted notes, and attachments.
- Phase 9 (Admin dashboard & reports): admin-only overview KPIs plus revenue, no-show, and utilization reports with UTC windows, clinic/provider scoping, currency-aware totals, and timezone-aware capacity calculations.
- Phase 9: searchable audit-log and user-directory endpoints with pagination, validation, and audit entries for sensitive reads.
- Phase 9: identity-backed user management for role replacement, clinic scope, and disabling accounts (including refresh-token revocation and self-modification protection).
- Phase 9: admin clinic update and soft-delete commands with validators, concurrency-safe persistence, and audit entries.
- Phase 9 tests and API docs: application handler/validator tests, API integration tests for admin authorization/CSRF/report/management flows, and complete `/api/v1/admin` documentation.
- Phase 10 (Frontend): Vite + React 18 + TypeScript SPA with typed API client, HttpOnly cookie sessions, CSRF double-submit handling, refresh-on-401, and auth state from `/auth/me`.
- Phase 10: auth screens (login/MFA challenge, registration, verification, forgot/reset password), route guards, and shared error boundary.
- Phase 10: provider search, provider profiles with schedules and live slots, booking wizard with hold/checkout handoff, and success/cancellation pages.
- Phase 10: patient dashboard, appointment list/detail with cancel/reschedule and encrypted notes/attachments, doctor schedule dashboard with time off, notification center with SignalR, and admin reports/audit/user panel.
- Phase 10: responsive WCAG-minded layout (skip links, focus states, semantic forms/tables, live regions, reduced motion), Vitest component/API tests, and a Playwright mocked booking-flow E2E test.
- Phase 10 tooling: Node CI job, JavaScript/TypeScript CodeQL matrix, real Vite builds in CD and GitHub Pages with SPA fallback, and a multi-stage non-root nginx web image.

### Fixed
- Cross-origin CSRF initialization no longer depends on JavaScript reading an API-domain cookie; the SPA caches the token returned by the API.
- GitHub Pages builds now derive the Content Security Policy `connect-src` allow-list from the configured API/SignalR URLs, so SPA API calls are no longer blocked.
- CORS origins now parse both indexed configuration keys and comma-separated values consistently for CORS middleware and CSRF origin checks.
- Guarded SMS log argument evaluation and suppressed the `LoggerMessage` analyzer warning so `CA1873` no longer fails the Release/CD build.
- Outbox event resolution is restricted to known domain event types in the Domain assembly, so a tampered outbox row cannot load arbitrary assemblies.
- Caching behavior no longer serializes failed `Result` responses (which previously caused 500s when a cacheable query returned 404/400).
- Integration tests now always use an in-process distributed memory cache instead of attempting to connect to local Redis.
- Integration tests now replace Redis slot locks with an in-process lock, so booking tests never depend on a local Redis server.
- `Result` and `Result<T>` are JSON-serializable so cached query results can be deserialized correctly.
- Staging/CD build failure caused by `CA1873` analyzer diagnostics in logging calls is suppressed in MediatR behaviors, `LoggingEmailSender`, `DomainEventDispatcher`, and `AuthService`.
- Cancelling a free appointment no longer instantiates Stripe or attempts a refund; the Stripe client is created lazily only when an API call is required.
- Direct refund endpoint now rejects non-staff users instead of allowing any authenticated caller to refund a known payment id.
- EF tooling is pinned to a .NET 8-compatible version and Npgsql is aligned with EF Core 9 to allow migration design-time generation.
