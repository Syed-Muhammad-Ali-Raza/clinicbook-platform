# Free deployment: GitHub Pages frontend + Render API

This deployment hosts the React SPA on **GitHub Pages** and the ASP.NET Core API on **Render**. The API uses Neon PostgreSQL and Upstash Redis.

| Concern | Service | Public URL / free tier |
| --- | --- | --- |
| React SPA | GitHub Pages | `https://syed-muhammad-ali-raza.github.io/clinicbook-platform/` |
| API + Hangfire | Render Docker Web Service | `https://clinicbook-platform.onrender.com/api/v1` |
| PostgreSQL | Neon Lakebase Postgres | Free project |
| Redis | Upstash Redis | 250 MB / 500K commands per month |
| Payments | Stripe test mode | No cost in test mode |

The frontend and API are on different sites, so the API is configured with:

- `AuthCookies__SameSite=None` plus `Secure=true` so cookies can be sent cross-site.
- `Cors__AllowedOrigins` containing both the GitHub Pages origin and the Render origin.
- CSRF origin validation that accepts the GitHub Pages origin.
- `GET /api/v1/auth/csrf` returns the CSRF token in JSON because JavaScript cannot read an API-domain cookie from `github.io`. The SPA keeps that token in memory only.

> **Browser note:** modern browsers may block third-party cookies. If login does not persist on GitHub Pages, use the same-origin Render URL `https://clinicbook-platform.onrender.com` or configure a custom domain so the SPA and API share a registrable domain.

## 1. Create the data services

### Neon Postgres

1. Sign in at <https://neon.com> and create a free project.
2. Create a database named `clinicbook`.
3. Copy the pooled connection string, for example:

   ```text
   postgresql://USER:PASSWORD@HOST-POOLER.neon.tech/clinicbook?sslmode=require
   ```

4. Use it for Render's `ConnectionStrings__Default` secret.

EF Core migrations run on startup because `render.yaml` sets `Database__ApplyMigrationsOnStartup=true`.

### Upstash Redis

1. Sign in at <https://upstash.com> and create a free Redis database.
2. Copy the StackExchange.Redis connection string, for example:

   ```text
   HOST:6379,password=PASSWORD,ssl=true,abortConnect=false
   ```

3. Use it for Render's `Redis__Connection` secret.

## 2. Deploy the API to Render

1. Sign in at <https://render.com>.
2. Choose **New + → Blueprint** and connect this GitHub repository.
3. Render detects `render.yaml` at the repository root.
4. If the Render service name `clinicbook-platform` is taken, change it in `render.yaml` and update:
   - `Jwt__Issuer`
   - `Cors__AllowedOrigins__0`
   - `Stripe__SuccessUrl`
   - `Stripe__CancelUrl`
   - the workflow defaults in `.github/workflows/pages.yml`
5. Fill the prompted secret values:

   | Render variable | Value |
   | --- | --- |
   | `ConnectionStrings__Default` | Neon pooled connection string |
   | `Redis__Connection` | Upstash Redis connection string |
   | `Stripe__SecretKey` | Stripe test secret key |
   | `Stripe__WebhookSecret` | Stripe test webhook signing secret |

   Render generates `Jwt__SigningKey` and `Encryption__Key`. Do not rotate them casually: sessions are invalidated and encrypted medical records become unreadable.

6. Click **Apply**. Confirm `https://clinicbook-platform.onrender.com/health/live` responds.

## 3. Enable and deploy GitHub Pages

1. Push to `main` or run the **Deploy Pages** workflow manually. The workflow calls `actions/configure-pages` with `enablement: true` and attempts to enable Pages itself.
2. If the workflow reports that Pages is disabled and the token cannot enable it, open **Settings → Pages** and set **Build and deployment → Source** to **GitHub Actions**, then rerun the workflow.
3. The workflow builds the SPA with:

   ```text
   VITE_BASE_PATH=/clinicbook-platform/
   VITE_API_BASE_URL=https://clinicbook-platform.onrender.com/api/v1
   VITE_SIGNALR_HUB_URL=https://clinicbook-platform.onrender.com/api/v1/hubs/notifications
   ```

   Repository variables with the same names override these defaults if you use a different API URL.

4. The published frontend URL is:

   ```text
   https://syed-muhammad-ali-raza.github.io/clinicbook-platform/
   ```

The workflow also writes `404.html` and `.nojekyll` so React Router deep links such as `/clinicbook-platform/providers` work on GitHub Pages.

## 4. Configure Stripe webhooks

In Stripe test mode, add a webhook endpoint:

```text
https://clinicbook-platform.onrender.com/api/v1/payments/webhook
```

Subscribe to:

- `checkout.session.completed`
- `checkout.session.expired`
- `payment_intent.succeeded`
- `payment_intent.payment_failed`

Copy the signing secret into Render's `Stripe__WebhookSecret`. Successful and cancelled checkout redirects go back to the GitHub Pages URLs configured in `render.yaml`.

## 5. Verify the deployment

```bash
curl https://clinicbook-platform.onrender.com/health/live
curl https://clinicbook-platform.onrender.com/health/ready
curl https://clinicbook-platform.onrender.com/api/v1/auth/csrf
curl https://clinicbook-platform.onrender.com/api/v1/providers
```

Then open the GitHub Pages URL, register, log in, search providers, select a slot, hold it, and complete a Stripe test checkout.

## 6. Demo accounts

Registration creates patient accounts. To create the first administrator, register normally and then run this SQL in Neon:

```sql
INSERT INTO "AspNetRoles" ("Id", "Name", "NormalizedName", "ConcurrencyStamp")
VALUES (gen_random_uuid(), 'Admin', 'ADMIN', gen_random_uuid())
ON CONFLICT ("NormalizedName") DO NOTHING;

INSERT INTO "AspNetUserRoles" ("UserId", "RoleId")
SELECT u."Id", r."Id"
FROM "AspNetUsers" u
CROSS JOIN "AspNetRoles" r
WHERE u."Email" = 'admin@example.com'
  AND r."Name" = 'Admin'
ON CONFLICT DO NOTHING;

UPDATE "AspNetUsers"
SET "EmailConfirmed" = true
WHERE "Email" = 'admin@example.com';
```

Sign out and sign back in so the role claim is present in the new access token.

Email/SMS delivery is not implemented in this build. Confirm demo patient accounts with:

```sql
UPDATE "AspNetUsers"
SET "EmailConfirmed" = true
WHERE "Email" = 'patient@example.com';
```

## Free-tier limitations

- GitHub Pages is static only; all API calls go to Render.
- Render free web services sleep after inactivity; the first API call can take about a minute.
- Hangfire jobs pause while the Render service is asleep.
- Third-party cookie blocking can prevent cross-site sessions; use the same-origin Render deployment or a custom domain for production.
- `Storage__Provider=Local` stores files on the container filesystem and is not durable across redeploys.
- Email/SMS are not implemented. Use the SQL above for demo verification.
- Use Stripe test mode only with these free-tier settings.

These limits are acceptable for a free demo, not for real patient data.
