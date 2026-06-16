# JobFinder.Api

A .NET 8 Web API for a job board platform, built with Clean Architecture (Domain / Application / Infrastructure / Api) and ASP.NET Core Identity for authentication and authorization.

## Architecture

```
JobFinder.Domain          # Entities, enums — no external dependencies
JobFinder.Application     # DTOs, service interfaces, common types (Result<T>)
JobFinder.Infrastructure  # EF Core, ASP.NET Identity, JWT token service, DbContext
JobFinder.Api             # Controllers, Program.cs / startup, Swagger
```

Dependency direction flows inward: `Api -> Infrastructure -> Application -> Domain`.

## Tech stack

- .NET 8 / ASP.NET Core Web API
- Entity Framework Core 8 (SQL Server)
- ASP.NET Core Identity (user store, password hashing, lockout)
- JWT Bearer authentication (`Microsoft.AspNetCore.Authentication.JwtBearer`)
- Swagger / Swashbuckle (with bearer-token auth support in the UI)

## Getting started

### Prerequisites

- .NET 8 SDK
- SQL Server / LocalDB (default connection string targets `(localdb)\mssqllocaldb`)

### Setup

1. Clone the repo:
   ```bash
   git clone https://github.com/Sonu8212/Job-Finder.git
   cd Job-Finder
   ```

2. Configure local secrets with the [.NET Secret Manager](https://learn.microsoft.com/aspnet/core/security/app-secrets) (these are stored outside the repo, never committed):
   ```bash
   cd JobFinder.Api
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=(localdb)\mssqllocaldb;Database=JobFinderDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
   dotnet user-secrets set "JwtSettings:Secret" "<a long random secret>"
   ```
   `appsettings.Development.json` intentionally has no secret values — don't put real credentials there, it's committed to source control.

3. Apply EF Core migrations:
   ```bash
   dotnet ef database update --project JobFinder.Infrastructure --startup-project JobFinder.Api
   ```

4. Run the API:
   ```bash
   dotnet run --project JobFinder.Api
   ```

5. Browse Swagger UI at `https://localhost:<port>/swagger` (port shown in console output). Roles (`Admin`, `Employer`, `JobSeeker`) are seeded automatically on startup.

## Authentication

The API issues short-lived JWT access tokens plus a long-lived refresh token. Tokens carry the user's id, email, and role claims.

| Endpoint | Method | Auth required | Description |
|---|---|---|---|
| `/api/auth/register` | POST | No | Create an account (defaults to `JobSeeker`; `Admin` cannot be self-assigned). Sends an email confirmation link; does **not** return tokens. |
| `/api/auth/confirm-email` | GET | No | Confirms the account via the link sent by `register` (`?userId=&token=`) |
| `/api/auth/login` | POST | No | Authenticate and receive an access + refresh token. Fails until the email is confirmed. |
| `/api/auth/refresh` | POST | No | Exchange an expired access token + valid refresh token for a new pair |
| `/api/auth/logout` | POST | Yes | Revoke the current user's stored refresh token |
| `/api/auth/me` | GET | Yes | Return the authenticated user's id, email, and roles |

To call a protected endpoint, send:
```
Authorization: Bearer <accessToken>
```

### Example: register

```bash
curl -X POST https://localhost:<port>/api/auth/register \
  -H "Content-Type: application/json" \
  -d '{
    "firstName": "Jane",
    "lastName": "Doe",
    "email": "jane@example.com",
    "password": "Passw0rd!",
    "confirmPassword": "Passw0rd!"
  }'
```

## Notifications (email)

Email is sent through a two-layer abstraction so the delivery mechanism can change without touching call sites:

```
AuthService ──▶ INotificationService ──▶ IEmailSender ──▶ SMTP
                (what to send)           (how to send)
```

- `INotificationService` ([JobFinder.Application/Interfaces/INotificationService.cs](JobFinder.Application/Interfaces/INotificationService.cs)) — domain-level intent, e.g. "send an email confirmation". Implemented by `EmailNotificationService`, which builds the email content.
- `IEmailSender` ([JobFinder.Application/Interfaces/IEmailSender.cs](JobFinder.Application/Interfaces/IEmailSender.cs)) — raw transport. Implemented today by `SmtpEmailSender`.

If `EmailSettings:SmtpHost` isn't configured, sending is skipped and the email body (including the confirmation link) is written to the application log instead — handy for local dev without real SMTP credentials.

### Planned: Azure Service Bus

The next step is to make `INotificationService` publish a message to an Azure Service Bus queue/topic instead of sending synchronously, with a separate consumer (a hosted service or Azure Function) that calls `IEmailSender`. Because controllers and `AuthService` only depend on `INotificationService`, that change is isolated to the Infrastructure layer — no call sites need to change.

### Email configuration

| Key | Description |
|---|---|
| `EmailSettings:SmtpHost` / `SmtpPort` | SMTP server (leave `SmtpHost` empty locally to log instead of send) |
| `EmailSettings:SmtpUsername` / `SmtpPassword` | SMTP credentials — set via user-secrets or Key Vault, never in `appsettings.json` |
| `EmailSettings:FromAddress` / `FromName` | Sender shown to recipients |
| `App:ApiBaseUrl` | Base URL used to build the confirmation link sent in emails |

## Job search & search credits

Every new account is granted a number of **search credits** (`SearchPoints` on the user) at registration: 10 for `JobSeeker`/`Employer`, 20 for `Admin`. Each call to `/api/jobs/search` costs 1 credit, deducted only if the search actually succeeds. Once a user's credits hit 0, further searches return `402 Payment Required` — there's no top-up mechanism yet (see Project status).

| Endpoint | Method | Auth required | Description |
|---|---|---|---|
| `/api/jobs/search` | GET | Yes | Search jobs by `keyword` (required), `location` (optional), `page` (default 1). Costs 1 search credit. |

```bash
curl -G "https://localhost:<port>/api/jobs/search" \
  --data-urlencode "keyword=software developer" \
  --data-urlencode "location=Chicago" \
  -H "Authorization: Bearer <accessToken>"
```

Response:
```json
{
  "results": [
    { "title": "...", "companyName": "...", "location": "...", "isRemote": false, "employmentType": "...", "applyUrl": "...", "postedAt": "...", "source": "..." }
  ],
  "remainingSearchPoints": 9
}
```

Possible responses: `200` with results, `402` once credits are exhausted, `400` for a missing/invalid `keyword`, `401` if unauthenticated (including an expired access token — refresh and retry; a failed/unauthenticated request never costs a credit).

Verified example — `keyword=data analyst`, `location=New York` returned real, current listings (truncated):

```json
{
  "results": [
    { "title": "Aladdin Integration Data Analyst", "companyName": "Capgemini", "location": "New York, New York, US" },
    { "title": "Senior Data Analyst (FGP) Manhattan, Analytics", "companyName": "NYU Langone" },
    { "title": "Data Analyst - US Banks Analytics, Assistant Vice President", "companyName": "Morgan Stanley" }
  ],
  "remainingSearchPoints": 8
}
```

### Architecture

Same two-layer pattern as notifications — accounting logic is separate from the third-party transport, and caching is a third layer wrapped around the transport:

```
JobsController ──▶ IJobSearchService ──▶ IJobSearchProvider ──▶ RapidAPI (JSearch)
                    (credit accounting)   (CachedJobSearchProvider)
                                                │
                                                ▼
                                          JSearchJobSearchProvider (real HTTP call)
```

- `IJobSearchService` (`JobSearchService`) checks remaining credits, calls the provider, and only decrements a credit on success. **A cache hit still costs the user a credit** — caching protects the third-party API's quota, not the user's own search allowance.
- `IJobSearchProvider` is resolved as `CachedJobSearchProvider`, which checks the cache (Redis, or an in-memory fallback — see below) keyed by normalized `keyword:location:page`, and only calls the real `JSearchJobSearchProvider` on a miss. Swapping the underlying provider (a different RapidAPI listing, or a different vendor) means implementing `IJobSearchProvider`/wrapping it in the cache decorator — `JobSearchService` and the controller don't change.

### RapidAPI configuration

| Key | Description |
|---|---|
| `RapidApi:ApiKey` | Your RapidAPI key — set via user-secrets locally or Key Vault in other environments (secret name `RapidApi--ApiKey`), never in `appsettings.json` |
| `RapidApi:Host` | RapidAPI `X-RapidAPI-Host` header value, e.g. `jsearch.p.rapidapi.com` |
| `RapidApi:BaseUrl` | Base URL for the provider, e.g. `https://jsearch.p.rapidapi.com` |

```bash
dotnet user-secrets set "RapidApi:ApiKey" "<your RapidAPI key>"
```

### Job search caching (Redis)

Search results are cached for `Redis:JobSearchCacheDurationMinutes` (default 20) to avoid burning RapidAPI's limited quota on repeat or popular queries. If `Redis:ConnectionString` isn't set, the app falls back to an in-process memory cache automatically — fine for local dev or a single instance, but it won't share the cache across multiple app instances, so set a real Redis connection string for any multi-instance deployment.

| Key | Description |
|---|---|
| `Redis:ConnectionString` | e.g. `localhost:6379` locally, or an Azure Cache for Redis connection string (includes an access key — set via user-secrets/Key Vault, never `appsettings.json`). Empty = in-memory fallback. |
| `Redis:InstanceName` | Key prefix used in Redis (default `JobFinder:`) |
| `Redis:JobSearchCacheDurationMinutes` | How long job search results stay cached |

Run Redis locally with Docker:
```bash
docker run -d --name jobfinder-redis -p 6379:6379 redis:7
dotnet user-secrets set "Redis:ConnectionString" "localhost:6379"
```

In Azure: provision an Azure Cache for Redis instance and put its connection string in Key Vault as `Redis--ConnectionString`.

Verified locally (in-memory fallback, no Redis running): identical search repeated twice — first call ~5.8s (cache miss, hit RapidAPI), second call ~0.08s (cache hit, no RapidAPI call), results byte-identical, search credit deducted both times.

## Configuration reference

| Section | Key | Description |
|---|---|---|
| `ConnectionStrings` | `DefaultConnection` | SQL Server connection string |
| `JwtSettings` | `Secret` | Symmetric signing key for access tokens (set per-environment, keep out of source control) |
| `JwtSettings` | `Issuer` / `Audience` | JWT `iss`/`aud` claims |
| `JwtSettings` | `AccessTokenExpiryInMinutes` | Access token lifetime |
| `JwtSettings` | `RefreshTokenExpiryInDays` | Refresh token lifetime |
| `KeyVault` | `Endpoint` | Azure Key Vault URI, e.g. `https://jobfinder-kv.vault.azure.net/` — see below |

### Secrets management

Locally, secrets live in the .NET Secret Manager (`dotnet user-secrets`), never in `appsettings.*.json`.

In Azure (staging/production), secrets are pulled from **Azure Key Vault** instead. Set `KeyVault:Endpoint` in that environment's configuration (e.g. an App Service application setting) and the app loads `ConnectionStrings:DefaultConnection` and `JwtSettings:Secret` from the vault at startup, overriding anything in `appsettings.json`. If `KeyVault:Endpoint` is not set, Key Vault is skipped entirely (this is what keeps local dev simple).

Setup:

1. Create the vault and secrets (colons in config keys become `--` in Key Vault secret names):
   ```bash
   az keyvault create --name jobfinder-kv --resource-group <rg> --location <region>

   az keyvault secret set --vault-name jobfinder-kv \
     --name "ConnectionStrings--DefaultConnection" \
     --value "<production connection string>"

   az keyvault secret set --vault-name jobfinder-kv \
     --name "JwtSettings--Secret" \
     --value "<a long random secret>"
   ```

2. Grant the app's managed identity (or your Azure AD principal, for local testing against the real vault) the **Key Vault Secrets User** role:
   ```bash
   az keyvault set-policy --name jobfinder-kv \
     --object-id <managed-identity-or-user-object-id> \
     --secret-permissions get list
   ```

3. Set `KeyVault:Endpoint` to `https://jobfinder-kv.vault.azure.net/` in that environment.

Authentication to Key Vault uses `DefaultAzureCredential`, which automatically picks up:
- A managed identity when running in Azure (App Service, Container Apps, etc.)
- Your `az login` session or Visual Studio/VS Code sign-in when running locally against a real vault

> **Note:** the JWT secret previously committed to this repo's history (`appsettings.Development.json`) has been rotated and removed. If you forked or cloned before this change, treat that old value as compromised.

## Project status

- [x] User registration, login, JWT issuance, refresh, logout
- [x] Role-based claims (`Admin`, `Employer`, `JobSeeker`)
- [x] Email confirmation on registration (SMTP-backed)
- [x] Job search via RapidAPI (JSearch) with per-user search credits
- [x] Redis-backed job search caching (in-memory fallback if unconfigured)
- [ ] Azure Service Bus–based notification delivery
- [ ] Search credit top-up / purchase flow
- [ ] Job postings / applications domain
- [ ] Admin provisioning workflow
