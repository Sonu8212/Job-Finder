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
- [ ] Azure Service Bus–based notification delivery
- [ ] Job postings / applications domain
- [ ] Admin provisioning workflow
