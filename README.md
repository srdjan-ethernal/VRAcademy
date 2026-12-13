---
title: VR Academy
colorFrom: green
colorTo: blue
sdk: docker
app_port: 7860
---

# VR Academy

Profesionalni visejezicni sajt za VR simulacije industrijske bezbednosti.

Trenutni scenariji:

- VR simulacija za protivpozarnu zastitu
- VR simulacija za upravljanje radioaktivnim materijalima
- VR simulacija za upravljanje hemijskim otpadom
- VR simulacija za upravljanje gradjevinskim otpadom
- VR simulacija za upravljanje elektronskim otpadom
- VR simulacija za upravljanje biomedicinskim otpadom

Sajt je staticki i moze se objaviti preko GitHub Pages, Netlify, Cloudflare Pages ili bilo kog statickog hostinga.

Stranice:

- Pocetna: `index.html`
- Cene: `pricing.html`
- Sertifikati: `certificates.html`
- System admin: `system-admin.html`
- Platforma za administratore kompanije: `platform.html`
- Portal zaposlenog: `worker.html`

## Backend

Backend je u folderu `src/VRAcademy.Api`.

Tehnologije:

- .NET 10
- ASP.NET Core Minimal API
- Entity Framework Core 10
- SQL Server provider
- PostgreSQL provider za opcionu Neon demo varijantu
- Microsoft runtime stack

Pokretanje:

```powershell
dotnet run --project src\VRAcademy.Api\VRAcademy.Api.csproj
```

Pocetne rute:

- `GET /api/health`
- `POST /api/auth/register`
- `POST /api/auth/login`
- `GET /api/auth/google/start`
- `GET /api/auth/google/callback`
- `GET /api/auth/me`
- `GET /api/system/companies`
- `POST /api/system/companies`
- `PATCH /api/system/companies/{companyId}/subscription`
- `GET /api/users`
- `POST /api/users`
- `POST /api/users/reset-password`
- `POST /api/invitations`
- `GET /api/companies`
- `GET /api/dashboard/summary`
- `GET /api/scenarios`
- `GET /api/courses`
- `GET /api/workers`
- `POST /api/workers`
- `POST /api/enrollments`
- `POST /api/enrollments/{enrollmentId}/complete`
- `POST /api/exams/{examId}/result`
- `GET /api/certificates`
- `GET /api/billing/summary`
- `POST /api/billing/checkout`
- `POST /api/billing/webhook`

Korisnik se registruje uz kompaniju. Radnici, upisi i sertifikati se citaju i menjaju samo u okviru kompanije ulogovanog korisnika preko Bearer tokena. Backend koristi Entity Framework Core i SQL Server na Hetzneru.

Uloge su `SystemAdministrator`, `CompanyAdministrator` i `User`. Nova registracija zahteva pozivnicu administratora kompanije. Radnik aktivira nalog jednokratnom privremenom lozinkom i novom lozinkom ili verifikovanim Google nalogom sa pozvane adrese. Pozivnica vazi sedam dana. Nepoznata kompanija vodi na zahtev za demo, bez kreiranja naloga. Neulogovani posetioci ne vide interne stranice `Admin`, `Platforma` i `Moj portal`; `SystemAdministrator` upravlja kompanijama i nivoima preplate, `CompanyAdministrator` upravlja zaposlenima i dodeljenim kursevima, a `User` vidi samo svoje zakazane i prethodne obuke kroz Moj portal. Kada administrator pozove zaposlenog, moze uneti privremenu lozinku i broj zaposlenog; sistem kreira korisnicki nalog i po potrebi worker zapis sa istom email adresom.

Pokretanje novog pokusaja vraca novi `ExamId`; nastavak zadrzava prethodni. Provera rezultata ne dodeljuje ocene. Za obuke bez integrisanog testa pouzdani serverski servis moze poslati rezultat na `POST /api/exams/{examId}/result` uz `X-Exam-Result-Key`. Vidi [API](src/VRAcademy.Api/README.md) za podesavanje. Istorija pokusaja je u Moj portal i Dodeljene obuke, a dnevnik administratora na stranama Nalozi i Admin.

Google login/registracija koristi OAuth 2.0 redirect tok. Na hostingu treba podesiti:

```text
Authentication__Google__ClientId=<google-client-id>
Authentication__Google__ClientSecret=<google-client-secret>
```

Google OAuth authorized redirect URI treba da bude:

```text
https://<vas-domen>/api/auth/google/callback
```

Za lokalnu bazu instalirati SQL Server Express LocalDB ili podesiti `ConnectionStrings:TrainingDatabase` na postojeci SQL Server. Migracije su u `src/VRAcademy.Api/Persistence/Migrations`.

## Recommended production deployment: one Hetzner server

The simplest production architecture now runs the complete VR Academy system on one Hetzner Cloud VPS:

- ASP.NET Core 10 API and frontend
- Microsoft SQL Server 2022 Express
- Caddy reverse proxy with automatic HTTPS
- persistent database storage and backup script

Deployment files are in `deploy/hetzner`. Start with:

```bash
cp deploy/hetzner/.env.example deploy/hetzner/.env
bash deploy/hetzner/deploy.sh
```

For server setup, DNS, backups and updates, see [the Hetzner deployment guide](deploy/hetzner/README.md).

### Stripe payments

Company administrators can review every assigned course, the number of paid and unpaid courses, and the current balance on `platform-finance.html`. Each assigned course is billed once at the configured price, currently EUR 29.99.

Configure Stripe in `deploy/hetzner/.env`:

```text
COURSE_PRICE_CENTS=2999
BILLING_CURRENCY=eur
STRIPE_ENABLED=true
STRIPE_SECRET_KEY=sk_test_...
STRIPE_WEBHOOK_SECRET=whsec_...
```

Create a Stripe webhook endpoint for `https://<your-domain>/api/billing/webhook` and subscribe it to `checkout.session.completed`, `checkout.session.async_payment_succeeded`, `checkout.session.async_payment_failed`, and `checkout.session.expired`. Use Stripe test keys first; the webhook is what marks billing items as paid after Checkout confirms the payment.

## Legacy demo deployment: Hugging Face + Neon

Repo sadrzi `Dockerfile` za Hugging Face Docker Space. Docker build objavljuje ASP.NET Core API i staticki frontend zajedno, na portu `7860`. Ovo je najjednostavniji demo deployment: Hugging Face hostuje aplikaciju, a Neon PostgreSQL cuva podatke.

Za Neon demo bazu podesiti Hugging Face Space secrets/variables:

```text
DATABASE_URL=postgresql://<user>:<password>@<host>/<database>?sslmode=require
Database__Provider=PostgreSql
Database__EnsureCreated=true
Database__FallbackToInMemory=false
Cors__AllowAnyOrigin=true
```

Backend podrzava i `NEON_DATABASE_URL` i `ConnectionStrings__TrainingDatabase`, ali `DATABASE_URL` je najjednostavniji jer ga Neon cesto prikazuje direktno. API pri startu kreira tabele za demo bazu kada je `Database__EnsureCreated=true`. `Database__FallbackToInMemory=false` je vazno za ovaj setup: ako baza nije dobro povezana, aplikacija treba jasno da prijavi gresku umesto da podatke cuva samo privremeno u memoriji.

Frontend automatski koristi isti domen kao API kada je otvoren preko javnog HTTPS domena, a lokalno ostaje na `http://localhost:5222`.

Deployment tok:

1. Napraviti Neon PostgreSQL projekat i bazu.
2. Kopirati Neon pooled connection string u Hugging Face secret `DATABASE_URL`.
3. Dodati Hugging Face variables `Database__Provider=PostgreSql`, `Database__EnsureCreated=true`, `Database__FallbackToInMemory=false`, `Cors__AllowAnyOrigin=true`.
4. Napraviti Hugging Face Space sa SDK tipom `Docker`.
5. Pushovati repo u Space.
6. Otvoriti Space URL i testirati registraciju kompanije, dodavanje radnika, dodelu obuke i izdavanje sertifikata.
