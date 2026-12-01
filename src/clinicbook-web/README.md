# ClinicBook Web

React 18 + TypeScript + Vite single-page application for ClinicBook (Phase 10).

## Features

- Auth screens: login with MFA challenge, registration, email verification, forgot/reset password
- Provider search with filters and pagination, provider profiles, weekly schedule, and live slot selection
- Booking wizard: slot hold + Stripe checkout handoff plus success/cancellation pages
- Patient dashboard, appointment list/detail, cancel/reschedule, medical notes, and attachments
- Doctor dashboard: working hours, availability preview, and time-off management
- Admin panel: KPI overview, revenue/no-show/utilization reports, audit trail, and user management
- Notification center with preferences and authenticated SignalR updates
- Responsive WCAG-minded layout: skip links, visible focus, semantic tables/forms, status roles, reduced motion

## Security model

No token is written to JavaScript storage. The API sets `cb_access` and `cb_refresh` as HttpOnly cookies, and the client uses `credentials: 'include'` (via axios `withCredentials`). Before every state-changing request the client calls `GET /api/v1/auth/csrf`, reads `csrfToken` from the JSON response (so cross-origin GitHub Pages deployments work), and echoes it in `X-CSRF-TOKEN`. Rotated tokens from login/refresh responses replace the cached value. Auth state is learned only from `GET /api/v1/auth/me`.

## Local development

```bash
npm ci
npm run dev
```

The dev server runs on `http://localhost:5173` and proxies `/api` to `http://localhost:8080`.

Environment variables (all optional locally):

| Variable               | Default                                   | Purpose                                                      |
| ---------------------- | ----------------------------------------- | ------------------------------------------------------------ |
| `VITE_API_BASE_URL`    | `/api/v1`                                 | API base path                                                |
| `VITE_SIGNALR_HUB_URL` | `${VITE_API_BASE_URL}/hubs/notifications` | Notification hub                                             |
| `VITE_BASE_PATH`       | `/`                                       | Vite deploy base (GitHub Pages uses `/clinicbook-platform/`) |

## Scripts

| Command                | Description                                            |
| ---------------------- | ------------------------------------------------------ |
| `npm run dev`          | Start Vite with API proxy                              |
| `npm run build`        | Typecheck and build to `dist/`                         |
| `npm run typecheck`    | TypeScript project references check                    |
| `npm run lint`         | ESLint with accessibility rules and `--max-warnings 0` |
| `npm run format:check` | Prettier check                                         |
| `npm test`             | Vitest + Testing Library with coverage                 |
| `npm run test:e2e`     | Playwright booking-flow test                           |

The Playwright test mocks the API, so it does not require a running backend. It starts an isolated Vite server on `http://localhost:5199`; set `E2E_BASE_URL` to target an already-running server instead.

## Deployment

- Same-origin full stack (recommended): `docker/Dockerfile.api` builds the SPA and API into one image; the API serves `/assets`, SPA deep links, `/api/v1`, and SignalR from one origin. This preserves HttpOnly cookies and the `cb_csrf` double-submit flow.
- Standalone SPA: `docker/Dockerfile.web` builds the SPA and serves it from nginx with SPA fallback and security headers. Point `VITE_API_BASE_URL` at an API that supports cross-origin cookies and CSRF.
- GitHub Pages: `.github/workflows/pages.yml` builds with `VITE_BASE_PATH=/clinicbook-platform/`, copies `index.html` to `404.html`, and writes `.nojekyll` to preserve deep links. Pages uses the Render API URL built into the workflow; third-party cookie blocking can affect cross-origin sessions.

See the root [README.md](../../README.md), [free deployment guide](../../docs/deployment.md), and [API docs](../../docs/api.md).
