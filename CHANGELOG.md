# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

### Added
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

### Fixed
- Caching behavior no longer serializes failed `Result` responses (which previously caused 500s when a cacheable query returned 404/400).
- Integration tests now always use an in-process distributed memory cache instead of attempting to connect to local Redis.
