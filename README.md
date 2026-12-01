# ClinicBook

ClinicBook is a production-grade, multi-clinic appointment booking platform. Patients can find providers, view real-time availability, book and pay for appointments, and receive reminders. Doctors manage schedules; clinic staff and admins manage operations.

> **Status:** Phases 1-10 are implemented: foundation, identity/security, provider and scheduling management, slot engine, booking flow, Stripe payments, jobs/notifications, encrypted medical records, admin reporting, and the React web client. The images below are product UI previews; runtime screenshots will be added after staging capture.

## Screenshots / UI previews

| Patient provider search | Booking and checkout |
| --- | --- |
| ![ClinicBook patient provider search and availability](docs/images/patient-find-provider.png) | ![ClinicBook appointment booking and checkout wizard](docs/images/booking-checkout.png) |

| Doctor schedule | Admin analytics |
| --- | --- |
| ![ClinicBook doctor weekly schedule dashboard](docs/images/doctor-schedule.png) | ![ClinicBook admin revenue and utilization dashboard](docs/images/admin-analytics.png) |

> These previews show the intended ClinicBook experience. The Phase 10 React client implements these flows; runtime captures will replace them after staging verification.

## Features

- Registration, login, email verification, password reset, optional MFA (TOTP)
- Provider profiles, specialties, services with duration and price
- Weekly schedules, breaks, time off, holidays
- Real-time slot generation and booking with hold/confirm flow
- Cancel/reschedule with policy rules and refunds
- Stripe payments with idempotent webhooks
- Email/SMS/in-app notifications and reminders (24h/2h)
- Admin dashboard, reports, and audit logging
- Medical notes and encrypted file attachments
- AI-ready extension points (future)

## Architecture

- **Style:** Clean Architecture + CQRS (MediatR), modular monolith
- **Layers:** Domain (core) → Application (use cases) → Infrastructure (EF Core, Redis, integrations) → API (HTTP)
- **Key patterns:** Result pattern, MediatR pipeline behaviors (logging, validation, authorization, caching, transaction, performance), transactional outbox, HttpOnly cookie auth, resource-based authorization

See [`docs/SPEC.md`](docs/SPEC.md) and [`docs/architecture.md`](docs/architecture.md).

## Tech Stack

| Layer | Choice |
| --- | --- |
| Backend | ASP.NET Core Web API (.NET 8), C# |
| Architecture | Clean Architecture + CQRS (MediatR) |
| Database | EF Core + PostgreSQL |
| Cache/locks | Redis |
| Validation | FluentValidation |
| Auth | ASP.NET Core Identity + JWT in HttpOnly cookies (Phase 2) |
| Background jobs | Hangfire (PostgreSQL storage) |
| Real-time | SignalR (Redis backplane when configured) |
| Payments | Stripe |
| Logging | Serilog + OpenTelemetry |
| API docs | Swagger / OpenAPI |
| Frontend | React 18 + TypeScript + Vite, TanStack Query, React Hook Form/Zod |
| DevOps | Docker, docker-compose, GitHub Actions |

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download) (or later)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for local infra)
- [Node.js 20+](https://nodejs.org/) (for the React frontend)

## Quick Start (Docker)

1. Copy environment template:
   ```bash
   cp .env.example .env
   ```
2. Start infrastructure and API:
   ```bash
   docker compose up --build
   ```
3. Endpoints (default local ports):
   - API: `http://localhost:8080`
   - Health (live): `http://localhost:8080/health/live`
   - Health (ready): `http://localhost:8080/health/ready`
   - Swagger (dev): `http://localhost:8080/swagger`
   - Seq: `http://localhost:5341`
   - MailHog: `http://localhost:8025`
   - PostgreSQL: `localhost:5432`
   - Redis: `localhost:6379`
   - Web: `http://localhost:5173` (Vite dev server with `/api` proxy to the API)

The production web image is built from `docker/Dockerfile.web`. For a single-container deployment, `docker/Dockerfile.api` builds both the API and the Vite SPA and serves them from the same origin.

## Free Full-Stack Deployment

Two free deployment modes are supported, documented in [`docs/deployment.md`](docs/deployment.md):

| Mode | Frontend | API |
| --- | --- | --- |
| GitHub Pages + API (default public setup) | `https://syed-muhammad-ali-raza.github.io/clinicbook-platform/` | `https://clinicbook-platform.onrender.com/api/v1` |
| Single-origin Render | `https://clinicbook-platform.onrender.com/` | `https://clinicbook-platform.onrender.com/api/v1` |

Both use Neon free PostgreSQL, Upstash free Redis, and Stripe test mode. The API blueprint is in [`render.yaml`](render.yaml); the GitHub Pages workflow is in [`.github/workflows/pages.yml`](.github/workflows/pages.yml). Enable **GitHub Pages → Source: GitHub Actions** in repository settings for the first mode. EF Core migrations run on Render startup.

## Local Development (without Docker for API)

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project src/ClinicBook.Api/ClinicBook.Api.csproj
```

Ensure PostgreSQL and Redis are running and `ConnectionStrings__Default` / `Redis__Connection` are configured (via environment variables or user-secrets).

To run the web client locally:

```bash
cd src/clinicbook-web
npm ci
npm run dev
```

The Vite dev server proxies `/api` to `http://localhost:8080`. Tokens stay in HttpOnly cookies; the client obtains CSRF protection from `GET /api/v1/auth/csrf` and sends `X-CSRF-TOKEN` on unsafe requests.

## Configuration

Key configuration values (see `.env.example` for full list):

| Variable | Description | Example |
| --- | --- | --- |
| `ConnectionStrings__Default` | PostgreSQL connection string | `Host=postgres;Port=5432;Database=clinicbook;...` |
| `Redis__Connection` | Redis connection string | `redis:6379` |
| `Jwt__Issuer` / `Jwt__Audience` | JWT token validation settings | `https://localhost:5001` / `clinicbook-api` |
| `Jwt__KeyPath` | Path to signing key (Key Vault/secret in prod) | `/run/secrets/jwt-signing-key.pem` |
| `Stripe__SecretKey` / `Stripe__WebhookSecret` | Stripe API credentials | `sk_test_...` / `whsec_...` |
| `Smtp__Host` / `Smtp__Port` | Email provider settings | `mailhog` / `1025` |
| `Cors__AllowedOrigins` | Allowed frontend origins (comma-separated) | `http://localhost:5173` |
| `Seq__ServerUrl` | Seq log sink URL | `http://seq:5341` |

**Never commit real secrets.** Use user-secrets locally and a secret manager/Key Vault in production.

## Running Tests

```bash
dotnet test
cd src/clinicbook-web
npm ci
npm test
npm run test:e2e
```

Test projects:
- `tests/ClinicBook.Domain.Tests` – domain rules and value objects
- `tests/ClinicBook.Application.Tests` – handlers, validators, behaviors
- `tests/ClinicBook.Infrastructure.Tests` – persistence/integration (Testcontainers)
- `tests/ClinicBook.Api.IntegrationTests` – API and security tests

## API Docs

- Swagger UI (development): `/swagger`
- OpenAPI spec: `/swagger/v1/swagger.json`
- Health: `/health/live`, `/health/ready`
- Web client source: [`src/clinicbook-web`](src/clinicbook-web/README.md)
- Public app (GitHub Pages): `https://syed-muhammad-ali-raza.github.io/clinicbook-platform/`
- Public app (same-origin Render): `https://clinicbook-platform.onrender.com/`
- Free deployment guide: [`docs/deployment.md`](docs/deployment.md)


## Security Summary

- HttpOnly, Secure, SameSite cookies for tokens (no localStorage; `None` required for the GitHub Pages split deployment) – implemented
- Deny-by-default authorization, RBAC/resource checks and IDOR protection – implemented
- Strict validation, parameterized queries, secure headers, rate limiting – implemented
- AES-GCM encrypted notes/attachments, signed download URLs, and audit logging
- Secret management via env/Key Vault; development placeholders are never production secrets
- See [`SECURITY.md`](SECURITY.md) and [`docs/security.md`](docs/security.md)

## Project Structure

```
clinicbook/
  .github/                  CI/CD, templates
  docs/                     Specs, architecture, ADRs
  docker/                   Dockerfiles, nginx config
  src/
    ClinicBook.Domain/      Entities, value objects, domain events, rules
    ClinicBook.Application/ Use cases (CQRS), behaviors, interfaces
    ClinicBook.Infrastructure/ EF Core, Redis, integrations
    ClinicBook.Api/         HTTP API, middleware, composition root
    clinicbook-web/         React + TypeScript SPA (auth, search, booking, dashboards, admin)
  tests/                    Unit, integration, API tests
  docker-compose.yml
  AGENTS.md                 Implementation spec for agents
```

## Roadmap

Implementation follows the phases in [`AGENTS.md`](AGENTS.md):
1. Foundation (done)
2. Identity & security (done)
3. Provider & scheduling management (done)
4. Slot engine (done)
5. Booking flow (done)
6. Payments (done)
7. Jobs & notifications (done)
8. Medical notes & files (done)
9. Admin dashboard & reports (done)
10. Frontend (done)
11. Hardening (planned)
12. Production (planned)
13. AI integration (future)

## Contributing

See [`CONTRIBUTING.md`](CONTRIBUTING.md). Use Conventional Commits and ensure build/tests/lint pass before opening a PR.

## License

See [`LICENSE`](LICENSE).

## Contact

- Security issues: see [`SECURITY.md`](SECURITY.md)
- Project issues: use the repository issue tracker
