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

2. Configure secrets in `JobFinder.Api/appsettings.Development.json`:
   ```json
   {
     "ConnectionStrings": {
       "DefaultConnection": "Server=(localdb)\\mssqllocaldb;Database=JobFinderDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True"
     },
     "JwtSettings": {
       "Secret": "<a long random secret>"
     }
   }
   ```
   Never commit a real `Secret` value for non-local environments — use environment variables or a secrets manager instead.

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
| `/api/auth/register` | POST | No | Create an account (defaults to `JobSeeker`; `Admin` cannot be self-assigned) |
| `/api/auth/login` | POST | No | Authenticate and receive an access + refresh token |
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

## Configuration reference

| Section | Key | Description |
|---|---|---|
| `ConnectionStrings` | `DefaultConnection` | SQL Server connection string |
| `JwtSettings` | `Secret` | Symmetric signing key for access tokens (set per-environment, keep out of source control) |
| `JwtSettings` | `Issuer` / `Audience` | JWT `iss`/`aud` claims |
| `JwtSettings` | `AccessTokenExpiryInMinutes` | Access token lifetime |
| `JwtSettings` | `RefreshTokenExpiryInDays` | Refresh token lifetime |

## Project status

- [x] User registration, login, JWT issuance, refresh, logout
- [x] Role-based claims (`Admin`, `Employer`, `JobSeeker`)
- [ ] Job postings / applications domain
- [ ] Admin provisioning workflow
- [ ] Email confirmation
