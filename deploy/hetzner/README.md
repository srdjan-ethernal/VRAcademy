# VR Academy on one Hetzner server

This deployment runs the complete system on one Hetzner Cloud VPS:

- ASP.NET Core 10 API and static frontend in one application container
- ASP.NET Core 10 Simulations API for Unity reports
- Microsoft SQL Server 2022 Express in a private container network
- Redis with a persistent volume for simulation reports
- Caddy as the public reverse proxy with automatic HTTPS
- persistent Docker volumes for the database and TLS certificates

Only ports `22`, `80`, and `443` are public. SQL Server is never exposed to the internet.

## 1. Create the server

Create an **x86_64** Hetzner Cloud server with Ubuntu 24.04 and an SSH key. Use at least 4 GB RAM; 8 GB is recommended because SQL Server and the application share the same machine. Do not choose an ARM server because the Microsoft SQL Server container requires x86_64.

Connect to the server and clone the repository:

```bash
ssh root@SERVER_IP
apt-get update && apt-get install -y git
git clone https://github.com/srdjan-ethernal/VRAcademy.git /opt/vracademy
cd /opt/vracademy
sudo bash deploy/hetzner/setup-server.sh
```

Log out and back in after the setup script completes.

## 2. Configure DNS

At the DNS provider, set these records to the Hetzner server IP:

```text
A      @      SERVER_IP
A      www    SERVER_IP
```

Remove the old GitHub Pages records only when the Hetzner application is ready for the final switch. DNS changes may take time to propagate.

For the existing `vracademy.io` deployment, `www` is already a CNAME to the
apex. Leave that CNAME, the nameservers and mail records in place. Back up the
current DNS values and the database, set the final hostnames in the existing
`.env` (do not replace it), then redeploy. Change only the apex A record to
`2.31.31.39`. Do not leave old hosting IPs or a conflicting AAAA record.
Keep the old host available during propagation. Once DNS resolves, verify
`https://vracademy.io/api/health`, `https://vracademy.io/api/v1/health`, the
www-to-apex redirect and a sign-in. Caddy obtains certificates automatically.

### Marketing analytics

The public Google Analytics web stream is `G-H0FD4MKEYC`. No server secret or
Analytics environment variable is needed. Only the home, pricing and sample
certificate pages on the final HTTPS domain load the tag, and only after
opt-in by a signed-out visitor. The footer cookie control can change that
choice. The temporary hostname, IP, login, verification and training portal
do not load it.

For a production smoke test, open `https://vracademy.io/?utm_source=linkedin&utm_medium=social&utm_campaign=launch`
in a fresh browser session, allow analytics and check **Google Analytics >
Reports > Realtime**. A demo link emits `demo_click`; clicking an email link
emits `contact_click` (interest, not a confirmed lead). Do not put personal
information in campaign tags. Disable automatic enhanced measurement in the
stream if only the configured page views and clicks are desired.

## 3. Configure secrets

```bash
cd /opt/vracademy
cp deploy/hetzner/.env.example deploy/hetzner/.env
nano deploy/hetzner/.env
```

At minimum, set:

```text
APP_DOMAIN=vracademy.io
WWW_DOMAIN=www.vracademy.io
SERVER_IP=your-public-Hetzner-IPv4-address
MSSQL_SA_PASSWORD=a-strong-unique-password
SIMULATIONS_API_KEY=a-random-secret-with-at-least-32-characters
```

The `.env` file is ignored by Git. Do not commit it.

Before DNS is moved, the application is also available at `http://SERVER_IP`. This temporary IP endpoint uses plain HTTP, so use it only for visual checks. Do not enter production passwords or sensitive data until the domain is using HTTPS.

### Private testing and demo requests

The sign-in panel opens directly by default. Existing accounts keep working.
For a new worker, use **Platform > Workers > Invite employee**. Share the link
and temporary code securely. The worker enters their company, invited email,
the code and a different new password within seven days. Verified Google sign-in
can activate a valid invitation for the same email. An unknown company opens Request Demo instead of
creating an account or tenant. The intake API stays available in both modes;
requests are saved only on submission. To make the demo form the default entry,
set `REQUEST_DEMO_ENABLED=true` in the server's existing .env and run the deploy
script again. With the feature enabled the public navigation opens Request Demo. A normal submission creates a row in
`dbo.DemoRequests`, not a user. No email notification is sent. Sign in as a
System Administrator and open **Admin > Demo requests** to see the latest
submissions first. Refresh returns to the first page. Company administrators
and workers cannot access these contacts. Authorized database operators can also query:

```sql
SELECT TOP (50) CreatedAtUtc, FirstName, LastName, Email, Industry, Company
FROM dbo.DemoRequests ORDER BY CreatedAtUtc DESC;
```

Only in demo mode, submitting `tester@test.com` on Request Demo opens the login/register panel for
30 minutes without storing a demo request. This is a shared entry step, not
employee verification: activation still requires an invitation. Existing accounts
use their own credentials and keep their roles.

For testing before moving DNS, configure a temporary HTTPS hostname that
resolves to `2.31.31.39` (for example `2-31-31-39.sslip.io`) as `APP_DOMAIN`,
with a distinct `WWW_DOMAIN` pointing to the same IP. Port 443 must be reachable.
The HTTP IP entry redirects the form to that HTTPS host; HTTP authentication
and lead submissions are rejected. Before changing DNS, verify sign-in and
registration. If demo mode is enabled, also verify that a normal demo request
appears in SQL and that sign-in requires the entry step.
At cutover use `APP_DOMAIN=vracademy.io` and `WWW_DOMAIN=www.vracademy.io`.
Never commit the server's .env file.

For an existing database, leave `BOOTSTRAP_ADMIN_ENABLED=false` to preserve the administrator account. For a completely fresh database, set the bootstrap values and enable them only for the first deployment:

```text
BOOTSTRAP_ADMIN_ENABLED=true
BOOTSTRAP_ADMIN_COMPANY=Ethernal
BOOTSTRAP_ADMIN_EMAIL=your-admin@example.com
BOOTSTRAP_ADMIN_PASSWORD=a-different-strong-password
```

After the first successful administrator login, set `BOOTSTRAP_ADMIN_ENABLED=false` and run `deploy.sh` again. Leaving it enabled would reset that administrator password whenever the application starts.

If Google login is used, update the Google OAuth application with this redirect URI:

```text
https://vracademy.io/api/auth/google/callback
```

Then set `GOOGLE_CLIENT_ID` and `GOOGLE_CLIENT_SECRET` in `.env`.

## 4. First deployment

```bash
cd /opt/vracademy
bash deploy/hetzner/deploy.sh
```

The script pulls the Microsoft SQL Server, Redis, and Caddy images, builds both .NET 10 APIs, starts all services, applies EF Core migrations, and checks both health endpoints.

Check status and logs:

```bash
docker compose --env-file deploy/hetzner/.env -f deploy/hetzner/docker-compose.yml ps
docker compose --env-file deploy/hetzner/.env -f deploy/hetzner/docker-compose.yml logs -f app simulations-api
```

## Stripe payments

Create or open a Stripe account and start with test mode. In Stripe Developers, create a webhook endpoint:

```text
https://vracademy.io/api/billing/webhook
```

Subscribe it to these events:

```text
checkout.session.completed
checkout.session.async_payment_succeeded
checkout.session.async_payment_failed
checkout.session.expired
```

Add the test secret key and webhook signing secret to `deploy/hetzner/.env`:

```text
COURSE_PRICE_CENTS=2999
BILLING_CURRENCY=eur
STRIPE_ENABLED=true
STRIPE_SECRET_KEY=sk_test_...
STRIPE_WEBHOOK_SECRET=whsec_...
```

Run `bash deploy/hetzner/deploy.sh` again. A company administrator can then open `platform-finance.html`, review every assigned course and the outstanding balance, and continue to Stripe Checkout. Switch to live Stripe keys only after a complete test payment has been confirmed as paid in the portal.

## Simulations API

The Simulations API is available through the same public HTTPS address as the portal:

```text
GET   /api/v1/health
POST  /api/v1/simulations/{simulationId}/report
GET   /api/v1/simulations/{simulationId}/report
POST  /api/v1/simulations/{simulationId}/report/steps/{stepId}
PATCH /api/v1/simulations/{simulationId}/report/completion
```

Creating and reading a report requires this HTTP header:

```text
X-Api-Key: value-from-SIMULATIONS_API_KEY
```

The health endpoint is public. The step and completion endpoints are currently anonymous so Unity can submit progress directly; creating and reading reports remain protected by the API key.

## 5. Updates

```bash
cd /opt/vracademy
git pull --ff-only
bash deploy/hetzner/deploy.sh
```

The database volume is preserved while the application container is rebuilt.

## Automatic email reminders

Back up SQL Server before deploying. The app applies the AutomaticReminders
migration on startup. Both reminder categories default to off for every company.

1. Configure the existing SMTP settings in the server's private `deploy/hetzner/.env`:
   `EMAIL_ENABLED=true`, `EMAIL_HOST`, `EMAIL_PORT`, `EMAIL_ENABLE_SSL`,
   `EMAIL_FROM_ADDRESS` and, for authenticated SMTP, `EMAIL_USERNAME` and
   `EMAIL_PASSWORD`. Do not commit the file. `APP_DOMAIN` sets the HTTPS portal link.
2. Redeploy using `bash deploy/hetzner/deploy.sh`. First verify the SMTP account
   with a manual reminder to an authorized test mailbox. Enabling SMTP alone
   does not opt any company into automated mail.
3. In **Platform > Accounts**, select training and/or certificate reminders,
   choose the company's email language and save. Today's counts use UTC.
   Sent means the SMTP server accepted the message, not inbox delivery.

The API runs the job at 08:00 UTC (a restart during that hour checks again).
There is no separate cron job. Open assignments, including failed ones, trigger
7 and 1 day before their due date and on that date. Assignments without a due
date trigger once 7 days after assignment. Active certificates trigger 30, 7
and 1 day before expiry. Dates are UTC; a newer assignment or renewal supersedes
the old one. Only activated worker accounts with a unique matching company
email are eligible.

The job combines items into one email per worker per UTC day. It reserves the
worker/day before SMTP and does not retry uncertain or failed deliveries on the
same day. Check the counters and SMTP logs before sending a manual follow-up.
Delivery records contain no message text and are removed after 90 days.

## Training results

Before deploying the first release with attempt history, take a database backup.
The app applies the TrainingReliability migration at startup. Only the latest
known state per existing assignment is available for migration.

The four graded Unity simulations submit assessments. Fire protection, First Aid
and Radioactive material handling do not report a trusted grade from the current
browser builds; checking an assignment does not create a grade. PPE is practice.
To integrate an external grading server, set `EXAM_RESULT_KEY` to a random
secret (generate with `openssl rand -hex 32`), redeploy and configure the same
secret on the grading server only. See [API](../../src/VRAcademy.Api/README.md).

## Database backup

Create a verified SQL Server backup and copy it to `deploy/hetzner/backups`:

```bash
cd /opt/vracademy
bash deploy/hetzner/backup.sh
```

The script keeps local backups for 14 days. Copy these files to another machine or an external storage service because a backup stored only on the same VPS does not protect against total server loss.

The script checks SQL Server backup checksums with RESTORE VERIFYONLY and
compares the host and container file hashes. To run once and then daily at
02:30 UTC, install the timer (for /opt/vracademy only). Remove any old cron
entry for this script first to avoid duplicate schedules.

```bash
cd /opt/vracademy
sudo bash deploy/hetzner/install-backup-timer.sh
sudo journalctl -u vracademy-backup.service -n 25
```

For a full restore drill use a **separate Linux Docker host** with enough RAM
and disk for SQL Server and the restored database. Transfer a trusted backup
securely. The script starts a disposable SQL Server Express container with no
network, shared volumes or exposed ports, runs RESTORE and DBCC CHECKDB, and
removes the container. It does not replace or modify the live database.

```bash
bash deploy/hetzner/restore-check.sh /path/to/vracademy-YYYYMMDD-HHMMSS.bak
```

## Security notes

- SQL Server is isolated on the internal Docker network and has no host port.
- Redis is isolated on the internal Docker network and has no host port.
- The application port is bound only to `127.0.0.1`; public traffic goes through Caddy.
- The Simulations API port is also bound only to `127.0.0.1`; public traffic goes through Caddy.
- The default demo administrator is disabled in this deployment.
- Caddy automatically renews HTTPS certificates.
- Keep Ubuntu and Docker updated and store database backups outside the VPS.
