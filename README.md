# Product API

A RESTful backend API for managing **Products** and their associated **Items**, built with .NET 8, ASP.NET Core Web API, EF Core, and SQL Server, following a clean/layered architecture (Domain → Application → Infrastructure → API).

## Tech Stack

| Concern | Choice |
|---|---|
| Framework | .NET 8 / ASP.NET Core Web API |
| ORM | Entity Framework Core 8 (SQL Server) |
| Auth | JWT bearer tokens + refresh token rotation, ASP.NET Core Identity |
| Validation | FluentValidation |
| Mapping | AutoMapper |
| Docs | Swagger / OpenAPI (Swashbuckle) |
| Logging | Serilog (console + rolling file) |
| Testing | xUnit, Moq, `WebApplicationFactory` (EF Core InMemory provider) |
| Containerization | Docker, Docker Compose |

## Architecture

```
src/
├── API/              # Controllers, middleware, DI wiring, Program.cs (entry point)
├── Application/      # DTOs, service interfaces & implementations, validators, AutoMapper profile
├── Domain/            # Entities, domain exceptions, domain events — no external dependencies
└── Infrastructure/   # EF Core DbContext, repositories, Identity, Serilog config, Auth/Token services
tests/
├── API.Tests/             # Integration tests via WebApplicationFactory<Program>
├── Application.Tests/     # Unit tests for services & validators (Moq)
└── Infrastructure.Tests/  # Repository tests against EF Core InMemory
```

**Dependency direction:** `Domain ← Application ← Infrastructure ← API` (one-way, no cycles).

> **Note on a layering trade-off:** `AuthService` (which needs ASP.NET Core Identity's `UserManager<ApplicationUser>`) lives in `Infrastructure` rather than `Application`, even though `IAuthService` is defined in `Application`. This avoids a circular project reference (Application needing Infrastructure's `ApplicationUser`, while Infrastructure needs Application's repository interfaces) while keeping `Application` decoupled from the Identity framework. `Application` only ever depends on the `IAuthService`/`ITokenService` abstractions.

## Getting Started

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) (for SQL Server, or run the whole stack in containers)
- EF Core CLI tools: `dotnet tool install --global dotnet-ef`

### Option A — Run everything in Docker (fastest)

```bash
docker-compose up --build
```

This starts SQL Server and the API together. Once healthy, the API is available at:
- Swagger UI: **http://localhost:8080/swagger**
- Base URL: **http://localhost:8080/api/v1**

The container applies EF Core migrations automatically on startup (see `ApplyMigrationsAndSeedAsync` in `Program.cs`), so there's no separate migration step when using Compose — **as long as a migration exists** (see below).

### Option B — Run the API locally, SQL Server in Docker

1. Start just the database:
   ```bash
   docker run -e "ACCEPT_EULA=Y" -e "MSSQL_SA_PASSWORD=YourStrong@Passw0rd" -p 1433:1433 --name productapi-sqlserver -d mcr.microsoft.com/mssql/server:2022-latest
   ```
2. Restore & build:
   ```bash
   dotnet restore ProductApi.sln
   dotnet build ProductApi.sln
   ```
3. **Generate the initial migration** (this repo ships without one committed, since it must be generated against your local SQL Server/EF Core tooling):
   ```bash
   dotnet ef migrations add InitialCreate \
     --project src/Infrastructure/Infrastructure.csproj \
     --startup-project src/API/API.csproj
   ```
4. Apply it (or just run the API — migrations apply automatically on startup):
   ```bash
   dotnet ef database update \
     --project src/Infrastructure/Infrastructure.csproj \
     --startup-project src/API/API.csproj
   ```
5. Run the API:
   ```bash
   dotnet run --project src/API/API.csproj
   ```
6. Open **http://localhost:5080/swagger**.

### Running Tests

```bash
dotnet test ProductApi.sln
```

Unit tests (`Application.Tests`, `Infrastructure.Tests`) need no external dependencies — they use Moq and EF Core's InMemory provider. Integration tests (`API.Tests`) spin up the full ASP.NET Core pipeline via `WebApplicationFactory<Program>`, with the SQL Server `DbContext` registration swapped for InMemory (see `ProductApiWebApplicationFactory`), so `dotnet test` works without a running database.

## Authentication Flow

1. `POST /api/v1/auth/register` — create a user, returns an access token + refresh token.
2. `POST /api/v1/auth/login` — authenticate, returns a fresh token pair.
3. Send the access token as `Authorization: Bearer {token}` on write endpoints (`POST`/`PUT`/`DELETE`).
4. When the access token expires, `POST /api/v1/auth/refresh` with the (expired) access token + refresh token to get a new pair. Refresh tokens rotate on every use — once used, the old one is revoked.
5. `POST /api/v1/auth/revoke` to log out (revokes a refresh token immediately).

All `GET` endpoints are anonymous (read access is public); all mutating endpoints require a valid bearer token.

## API Reference

Base path: `/api/v1`

| Method | Route | Auth | Description |
|---|---|---|---|
| GET | `/products` | Anonymous | Paginated list, optional `?search=`, `?pageNumber=`, `?pageSize=` |
| GET | `/products/{id}` | Anonymous | Get one product (with items) |
| GET | `/products/{id}/items` | Anonymous | Get items for a product |
| POST | `/products` | Bearer | Create a product |
| PUT | `/products/{id}` | Bearer | Update a product |
| DELETE | `/products/{id}` | Bearer | Soft-delete a product |
| GET | `/items/{id}` | Anonymous | Get one item |
| POST | `/items` | Bearer | Create an item under a product |
| PUT | `/items/{id}` | Bearer | Update an item's quantity |
| DELETE | `/items/{id}` | Bearer | Delete an item |
| POST | `/auth/register` \| `/login` \| `/refresh` \| `/revoke` | Anonymous | Auth flows |

Full request/response schemas are in Swagger UI (`/swagger`).

## Design Notes

- **Soft delete**: `Product.IsDeleted` is set rather than removing the row, preserving audit history (`CreatedBy`/`CreatedOn`/`ModifiedBy`/`ModifiedOn`).
- **Pagination**: all list endpoints return a `PagedResult<T>` envelope (`items`, `pageNumber`, `pageSize`, `totalCount`, `totalPages`).
- **Validation**: FluentValidation rules run via a global `ValidationFilter` action filter — controllers don't need repetitive `ModelState.IsValid` checks.
- **Error shape**: all errors (validation, not-found, business-rule, unhandled) are normalized into one JSON shape by `ExceptionHandlingMiddleware`.
- **Read performance**: list/detail queries use `AsNoTracking()` (via `repository.GetQueryable(trackChanges: false)`).
- **Correlation IDs**: every response carries an `X-Correlation-Id` header, also pushed into Serilog's log context for traceability.
- **API versioning**: routes are versioned via URL segment (`/api/v1/...`), via `Asp.Versioning.Mvc`.

## Known Trade-offs / What I'd Add With More Time

- No EF Core migration is committed (see step 3 above) — generating one requires the .NET SDK + EF tools, which weren't available in the environment this was authored in. Running `dotnet ef migrations add InitialCreate` locally is a one-time step.
- `AutoMapper` 13.0.1 has a known DoS advisory ([GHSA-rvv3-g6hj-g44x](https://github.com/advisories/GHSA-rvv3-g6hj-g44x)) about uncontrolled recursion on deeply-nested/circular object graphs. The fix only shipped in AutoMapper 15.x/16.x, which now require a commercial license — there's no free patched 13.x release. This project's mappings (`Product`/`Item` DTOs) are flat and non-circular, so the practical exposure is minimal; the audit warning is suppressed in `Application.csproj` with a comment explaining why, rather than silently ignored.
- No global EF Core query filter for `IsDeleted`; it's applied explicitly per-query instead. A global filter would reduce the chance of a future query accidentally including soft-deleted rows.
- No rate limiting / API throttling middleware.
- No CI pipeline (GitHub Actions) wired up yet — would add `dotnet test` + `dotnet build` on PR as a next step.
