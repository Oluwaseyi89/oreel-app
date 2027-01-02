# Deploying oreel-api to Render with Supabase

oreel-api runs as two Render services built from one Docker image (`Dockerfile`):

| Service | Render type | What it does |
| --- | --- | --- |
| `oreel-api` | Web service (free plan works) | The HTTP API. Applies database migrations on startup. |
| `oreel-worker` | Background worker (Starter plan or above) | Expires unpaid orders and releases their stock, sends notifications, refreshes FX rates. |

Supabase provides the PostgreSQL database and the Storage bucket for product images. The blueprint
in the repository root, `render.yaml`, declares both services.

## 1. Set up Supabase

1. Create a project. Choose a region close to your Render region (`render.yaml` uses Frankfurt, so
   pick Central EU, Frankfurt).
2. **Database connection string.** Open **Connect** and copy the **Session pooler** string. Render
   has no IPv6 route to Supabase's direct connection, and the transaction pooler (port 6543) does not
   work with prepared statements. Convert it to this form:

   ```
   Host=aws-0-<region>.pooler.supabase.com;Port=5432;Database=postgres;Username=postgres.<project-ref>;Password=<database-password>;SSL Mode=Require;Maximum Pool Size=10
   ```

   Keep `Maximum Pool Size` small: the session pooler caps connections per project, and the API
   and the worker each keep their own pool.
3. **Storage bucket.** In the SQL editor, run:

   ```sql
   insert into storage.buckets (id, name, public, file_size_limit, allowed_mime_types)
   values ('oreel-bucket', 'oreel-bucket', true, 5242880, array['image/jpeg', 'image/png', 'image/webp'])
   on conflict (id) do nothing;
   ```

   The bucket is public so the storefront can show images straight from Supabase's CDN. Only the
   API can write to it, using the secret key.
4. **Secret key.** Under **Project Settings → API Keys**, create a secret key (`sb_secret_…`). A
   legacy `service_role` key also works. Never put it in the frontend.

The API creates its own schemas through EF migrations, all prefixed `oreel_` (`oreel_identity`,
`oreel_catalog`, `oreel_orders`, `oreel_payments`, `oreel_social`, `oreel_reviews`,
`oreel_notifications`) so they can share a database with other apps. Each keeps its own
`__ef_migrations_history` table. None of them are in `public`, so Supabase's Data API does not
expose them.

## 2. Create the Render services

1. In Render, choose **New → Blueprint** and select this repository. Render reads `render.yaml`.
2. Fill in the values Render asks for:

   | Variable | Value |
   | --- | --- |
   | `ConnectionStrings__Oreel` | The session pooler connection string from step 1 |
   | `Storage__Supabase__Url` | `https://<project-ref>.supabase.co` |
   | `Storage__Supabase__SecretKey` | The `sb_secret_…` key |
   | `Payments__Sandbox__CheckoutBaseUrl` | `https://<storefront>.vercel.app/checkout/sandbox` |
   | `Cors__Origins__0` | `https://<storefront>.vercel.app` |

   Render generates `Jwt__SigningKey` and `Payments__Sandbox__WebhookSecret` itself.
3. Apply the blueprint. The first deploy of `oreel-api` creates the schema and, with
   `Seed__DemoCatalog=true`, the demo catalog. Check `https://<api>.onrender.com/health`.
4. In Vercel, set `OREEL_API_URL` on the storefront to `https://<api>.onrender.com` and redeploy it.

## Good to know

- **Sandbox payments** are on, so checkout works without a payment provider. They also let anyone
  mark their own order as paid. Before taking real orders, configure Paystack
  (`Payments__Paystack__*`) and set `Payments__Sandbox__Enabled=false`.
- **Client addresses.** Browser traffic passes through two proxies (the storefront's server on
  Vercel, then Render's), so `ForwardedHeaders__ForwardLimit=2` makes rate limits apply to each
  visitor. Someone calling the Render URL directly can still pick the address that rate limiting
  sees.
- **Free web services sleep** after about 15 idle minutes, and the first request after that takes
  a while. The worker does not sleep.
- **Uploading product images.** An admin sends `POST /api/admin/catalog/media` as
  `multipart/form-data` with a `file` field. JPEG, PNG and WebP up to 5 MB are accepted, and the
  file's own bytes decide its type. The response holds the key and the public URL.
- **Running the image locally:**

  ```bash
  docker build -t oreel-api .
  docker run --rm -p 10000:10000 -e ConnectionStrings__Oreel="…" -e Jwt__SigningKey="…" oreel-api
  docker run --rm -e ConnectionStrings__Oreel="…" oreel-api dotnet /app/worker/Oreel.Worker.dll --contentRoot /app/worker
  ```
