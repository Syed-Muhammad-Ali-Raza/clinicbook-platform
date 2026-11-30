# Free full-stack deployment

This deployment keeps the React SPA and ASP.NET Core API on the **same origin**, so the existing HttpOnly-cookie authentication, `SameSite=Strict`, CSRF double-submit token, and SignalR flow work without cross-site cookie workarounds.

Free-tier stack:

| Concern | Service | Free tier |
| --- | --- | --- |
| SPA + API + jobs | Render Web Service (Docker) | Free web service, sleeps after inactivity |
| PostgreSQL | Neon Lakebase Postgres | Free project |
| Redis | Upstash Redis | 250 MB / 500K commands per month |
| Payments | Stripe test mode | No cost in test mode |
| Email | Any SMTP provider with a free quota | Provider-dependent |

The Render service builds `docker/Dockerfile.api`, which compiles the API and the Vite SPA and serves both from one container.

## 1. Create the data services

### Neon Postgres

1. Sign in at <https://neon.com> and create a free project.
2. Create a database named `clinicbook`.
3. Copy the pooled connection string. It should look like:

   ```text
   postgresql://USER:PASSWORD@HOST-POOLER.neon.tech/clinicbook?sslmode=require
   ```

4. Use this value for Render's `ConnectionStrings__Default` secret.

EF Core migrations are applied automatically on startup because `render.yaml` sets `Database__ApplyMigrationsOnStartup=true`.

### Upstash Redis

1. Sign in at <https://upstash.com> and create a free Redis database.
2. Copy the .NET/StackExchange.Redis connection string, for example:

   ```text
   HOST:6379,password=PASSWORD,ssl=true,abortConnect=false
   ```

3. Use this value for Render's `Redis__Connection` secret.

## 2. Deploy to Render

1. Sign in at <https://render.com>.
2. Choose **New + → Blueprint** and connect this GitHub repository.
3. Render detects `render.yaml` at the repository root.
4. If the service name `clinicbook-platform` is already taken, change it in `render.yaml` and update `Jwt__Issuer`, `Cors__AllowedOrigins`, `Stripe__SuccessUrl`, and `Stripe__CancelUrl` to match the new URL.
5. Fill the prompted secret values:

   | Render variable | Value |
   | --- | --- |
   | `ConnectionStrings__Default` | Neon pooled connection string |
   | `Redis__Connection` | Upstash StackExchange.Redis connection string |
   | `Stripe__SecretKey` | Stripe test secret key |
   | `Stripe__WebhookSecret` | Stripe test webhook signing secret |

   Render generates `Jwt__SigningKey` and `Encryption__Key` automatically. Do not rotate them casually: doing so invalidates sessions and makes existing encrypted medical records unreadable.

6. Click **Apply**. Render builds the Docker image and exposes it at `https://clinicbook-platform.onrender.com`.
7. Confirm the deployment succeeds. Render uses `/health/live` as the health check.

Every push to `main` redeploys automatically (`autoDeploy: true`).

## 3. Configure Stripe webhooks

In Stripe test mode, add a webhook endpoint:

```text
https://clinicbook-platform.onrender.com/api/v1/payments/webhook
```

Subscribe to:

- `checkout.session.completed`
- `checkout.session.expired`
- `payment_intent.succeeded`
- `payment_intent.payment_failed`

Copy the webhook signing secret into Render's `Stripe__WebhookSecret`. The API verifies the signature and stores event IDs for idempotency.

## 4. Verify the deployment

```bash
curl https://clinicbook-platform.onrender.com/health/live
curl https://clinicbook-platform.onrender.com/health/ready
curl https://clinicbook-platform.onrender.com/
curl https://clinicbook-platform.onrender.com/api/v1/auth/csrf
curl https://clinicbook-platform.onrender.com/api/v1/providers
```

Then open the public URL in a browser and complete registration, login, provider search, slot selection, hold, and Stripe test checkout.

## 5. First admin user

Registration creates patient accounts. To create the first administrator, register normally and then run this SQL in Neon, replacing the email:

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

Sign out and sign back in so the new role claim is present in the access token. Use the admin panel to create clinic managers, doctors, clinics, specialties, and services.

The free deployment does not deliver verification email. For demo patient accounts, register normally and then confirm them in Neon:

```sql
UPDATE "AspNetUsers"
SET "EmailConfirmed" = true
WHERE "Email" = 'patient@example.com';
```

## Free-tier limitations

- Render free web services sleep after about 15 minutes of inactivity; the first request after sleep can take about a minute.
- Hangfire recurring jobs run inside the web service, so they pause while the service is asleep.
- `Storage__Provider=Local` stores attachment files on the container filesystem. Files can be lost on redeploy or restart. Move to object storage before real clinical use.
- Email and SMS delivery are not implemented in this build; `IEmailSender` only logs message metadata. Verification tokens are deliberately not logged, so confirm demo accounts with the SQL above until a real email provider is wired in.
- Stripe must remain in test mode unless production secrets and the live webhook are configured.

These limits are acceptable for a free demo, but not for handling real patient data.
