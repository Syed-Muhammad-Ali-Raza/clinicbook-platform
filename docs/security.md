# ClinicBook Security Notes

This document summarizes security design and operational practices for ClinicBook. It complements [`SECURITY.md`](../SECURITY.md) and the security requirements in [`SPEC.md`](SPEC.md) / [`AGENTS.md`](../AGENTS.md).

## Threat Model (STRIDE - initial)

| Threat | Examples | Mitigations |
| --- | --- | --- |
| Spoofing | Credential theft, token replay | HttpOnly/Secure cookies, refresh rotation + reuse detection, MFA, strong password policy, lockout |
| Tampering | Request/body tampering, CSRF, DB tampering | HTTPS, CSRF protections, input validation, parameterized queries, integrity constraints, auditing |
| Repudiation | User denies actions | Structured audit logs (who/what/when/where), immutable event records where appropriate |
| Information disclosure | PII/PHI leakage, token/log leakage | Encryption in transit/at rest, least privilege, data minimization, no secrets/PHI in logs, scoped queries (IDOR prevention) |
| Denial of service | Brute force, resource exhaustion | Rate limiting, request size/time limits, caching, resilient job processing |
| Elevation of privilege | IDOR, broken access control | Deny-by-default authZ, RBAC + policy/resource checks, scope filters on every query |

## Authentication & Session (Phase 2)

- Access and refresh tokens stored only in HttpOnly, Secure, SameSite cookies (never in JS storage). The GitHub Pages split deployment uses `SameSite=None` so the browser sends cookies to the Render API; a same-origin deployment may use `Strict`.
- Short-lived access tokens; rotating opaque refresh tokens with reuse detection and revocation.
- Minimal JWT claims; no PII/medical data in tokens.
- CSRF defenses for state-changing requests and origin checks. Cross-origin clients read the CSRF token from the JSON response of `GET /api/v1/auth/csrf` and cache it only in memory.
- The GitHub Pages origin is explicitly allow-listed in CORS and CSRF origin validation; credentials are never combined with a wildcard origin.

## Authorization

- Global `[Authorize]` by default with explicit anonymous exceptions.
- Role-based, policy-based, and resource-based checks.
- Every data access path enforces caller scope to prevent IDOR.

## Data Protection

- TLS everywhere; HSTS and strict security headers.
- AES-GCM encryption for medical note content, attachment bytes, and file names; the 32-byte master key comes from `Encryption__Key` (environment/Key Vault in production). Development placeholders in `appsettings.json` and `.env.example` are not production secrets.
- Attachments are stored under random GUID keys outside the web root and are only served through an authorized endpoint with an HMAC-signed, short-lived URL. Tampered or expired URLs are rejected.
- Domain events are persisted in an outbox in the same transaction as the data change, then published by an idempotent Hangfire job, so notifications survive crashes without duplicate delivery at the transport boundary.
- Stripe handles card data (SAQ-A scope); never store card numbers.

## Input/Output & Abuse Protection

- FluentValidation for all inputs; EF Core parameterized queries only.
- Uploads are limited to 10 MB and checked against extension, MIME, and magic-byte allow-lists before being passed to the `IVirusScanner` hook. The default scanner is a no-op and must be replaced with a real scanner before production.
- Rate limits cover auth, booking, notifications, and medical-record endpoints. CAPTCHA on register/forgot-password remains a hardening requirement.
- Medical record handlers enforce patient/doctor/clinic scope in addition to controller-level authentication; sensitive medical actions are audited.

## Logging, Monitoring, and Auditing

- Serilog structured logs with correlation/trace IDs; no secrets or sensitive data in logs.
- Audit log for sensitive actions (auth events, access, changes, exports).
- Alerts for repeated failures, token reuse, and anomalous access patterns.

## Supply Chain & Deployment

- Dependency/vulnerability scanning (Dependabot, `dotnet list package --vulnerable`, Trivy), secret scanning (gitleaks), CodeQL.
- Minimal, non-root containers; environment-specific secrets and configuration.
- Follow OWASP ASVS and OWASP Top 10 guidance.

This document will be expanded as features and controls are implemented.
