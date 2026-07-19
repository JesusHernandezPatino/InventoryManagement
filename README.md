# Inventory Management API

A RESTful inventory management API built for the RedArbor Senior Developer technical test: Products, Categories and Inventory Movements, with CQRS, EF Core for reads, Dapper for writes, OAuth2 Client Credentials authentication, and full Docker Compose deployment.

## Tech stack

- .NET 8 / ASP.NET Core Web API
- CQRS via MediatR, validation via FluentValidation
- EF Core (SQL Server provider) for all reads, migrations
- Dapper for all writes, including a transactional inventory-movement write path
- JWT-based OAuth2 Client Credentials Grant (self-issued, see `docs/specs/auth-endpoint.md`)
- Swagger / Swashbuckle with an OAuth2 "Authorize" button
- xUnit, FluentAssertions, NSubstitute, coverlet
- Docker + Docker Compose (API + SQL Server 2022)

## Architecture

```
src/
  Inventory.Domain/          Entities, enums, domain exceptions. No external dependencies.
  Inventory.Application/     CQRS commands/queries/handlers, validators, DTOs, repository interfaces.
  Inventory.Infrastructure/  EF Core (reads), Dapper (writes), JWT issuance, DI wiring.
  Inventory.Api/             Controllers, Program.cs, Swagger, JWT bearer validation, exception middleware.
tests/
  Inventory.Domain.Tests/       Unit tests for domain invariants (stock rules, validation).
  Inventory.Application.Tests/  Unit tests for command/query handlers (mocked repositories) and validators.
docs/
  specs/                    Endpoint contracts, written before their implementation.
  architecture-decisions.md ADR-style log of the key design decisions and trade-offs.
  ai-usage.md                AI collaboration report: prompts, spec-driven approach, accepted/changed proposals, real bugs found through live verification, and a security incident found and fixed before publishing.
  decision-making.md         Answers to the test's generic decision-making questions.
```

Dependency direction: `Api → Infrastructure → Application → Domain`. `Application` only depends on `Domain` and defines repository interfaces; `Infrastructure` implements them. A command handler never knows whether its repository is EF Core or Dapper underneath.

**Clean Code rule interpretation:** the test's rule 2 ("no blank lines between lines of code, except one before each `return`") is applied literally inside every method, constructor and property body across the codebase — no blank line ever appears there unless the very next line is a `return`. The one exception, applied consistently, is the single blank line between the `using` block and the `namespace` declaration, and between the `namespace` declaration and the type it contains — standard C# file layout, not "code" in the sense the rule targets.

See `docs/architecture-decisions.md` for the reasoning behind the EF/Dapper split, the transactional stock-update guard, and why this API issues its own JWTs instead of running a separate identity server.

## Prerequisites

- Docker Desktop (or Docker Engine + Compose plugin) — the only requirement to run the full stack.
- .NET 8 SDK — only needed for local (non-Docker) development or running tests outside a container.

## Running everything with Docker Compose (recommended)

```bash
cp .env.example .env   # optional: override the default dev secrets
docker compose up --build
```

This builds the API image, starts SQL Server 2022 in a container, waits for its health check, then starts the API — which applies all pending EF Core migrations automatically on startup (`DatabaseMigrationExtensions.ApplyPendingMigrationsAsync`, called before `app.Run()`). No manual migration step is required.

- API: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- SQL Server: `localhost:1433` (for inspecting the database with any SQL client, `sa` / value of `DB_SA_PASSWORD`)

To stop and remove everything, including the database volume:

```bash
docker compose down -v
```

## Getting an access token and calling the API

All endpoints under `/api/**` require a Bearer token obtained from the token endpoint (OAuth2 Client Credentials Grant — see `docs/specs/auth-endpoint.md` for the full contract):

```bash
curl -X POST http://localhost:8080/connect/token \
  -H "Content-Type: application/x-www-form-urlencoded" \
  -d "grant_type=client_credentials&client_id=inventory-client&client_secret=change-me-in-production"
```

Response:

```json
{ "access_token": "eyJ...", "token_type": "Bearer", "expires_in": 3600 }
```

Use the token on any subsequent call:

```bash
TOKEN="paste-the-access_token-value-here"

curl http://localhost:8080/api/categories \
  -H "Authorization: Bearer $TOKEN"

curl -X POST http://localhost:8080/api/categories \
  -H "Authorization: Bearer $TOKEN" -H "Content-Type: application/json" \
  -d '{"name":"Electronics","description":"Devices and gadgets"}'
```

In Swagger UI, click **Authorize**, enter `client_id` / `client_secret` (matching `OAuth__ClientId` / `OAuth__ClientSecret`), and it will call `/connect/token` for you. Note: the browser flow sends those credentials via the `Authorization: Basic` header rather than the form body (that's how Swagger UI's OAuth2 Client Credentials flow works per RFC 6749 §2.3.1) — `/connect/token` accepts both that and body-form credentials, see `docs/specs/auth-endpoint.md`.

## Running and debugging locally, without Docker

Two options for the database:

- **SQL Server LocalDB** (no Docker needed, what this solution was actually verified against — see below): the connection string already checked into `src/Inventory.Api/appsettings.Development.json` uses `Trusted_Connection=True` against `(localdb)\MSSQLLocalDB` — it authenticates as your own Windows user, no password needed, and works out of the box if LocalDB is installed.
- **SQL Server via Docker** (closest to the container deployment): `docker compose up sqlserver`, then override the connection string to point at `localhost,1433` with SQL authentication (see below).

**No real credential is ever checked into this repo.** If you need SQL authentication instead of Windows auth (e.g. targeting the Dockerized SQL Server, or a LocalDB instance with mixed-mode auth), set it via [.NET User Secrets](https://learn.microsoft.com/aspnet/core/security/app-secrets) instead of editing `appsettings.Development.json`:

```bash
dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Server=localhost,1433;Database=InventoryDb;User Id=sa;Password=<your-local-password>;TrustServerCertificate=True;" --project src/Inventory.Api
```

User Secrets are stored outside the repo (`%APPDATA%\Microsoft\UserSecrets\<id>` on Windows) and are loaded automatically in the `Development` environment — they override `appsettings.Development.json` and never touch git. The `dotnet ef` design-time factory (`AppDbContextFactory`) follows the same rule: it reads `DESIGN_TIME_CONNECTION_STRING` from the environment if set, falling back to the same safe Trusted-Connection default otherwise, so generating a new migration never requires hardcoding a real credential either.

Then:

1. Run the API:
   ```bash
   dotnet run --project src/Inventory.Api
   ```
   or launch the `http` profile from your IDE (Visual Studio / Rider / VS Code) — it opens Swagger automatically at `http://localhost:5220/swagger`.
2. To debug: set breakpoints in the relevant handler under `src/Inventory.Application` and run the `http` launch profile in your IDE's debugger — migrations apply automatically on startup the same way they do in the container, so no separate `dotnet ef database update` step is needed before debugging.

## End-to-end verification performed

This solution was not shipped on build-and-test-alone confidence. It was run twice against a real database and exercised end-to-end with `curl`/Swagger — first against SQL Server LocalDB directly, then a second full pass against the actual `docker compose up --build` deployment (API container + SQL Server 2022 container, both healthy, migrations applied automatically on startup). Both passes covered: token issuance → create category → create product → register an `Out` movement → confirm `Stock` decreased → list products/categories/movements → confirm insufficient-stock, not-found, unauthenticated, and category-with-products-cannot-be-deleted all return the right HTTP status and message → Swagger UI's **Authorize** button end-to-end.

This caught three real bugs that the mocked-repository unit tests could not, all now fixed and covered by ADR-7/ADR-8 in `docs/architecture-decisions.md`:
1. `GetProductById`/`GetProducts`/`GetCategoryById`/`GetCategories`/movement listing all threw `InvalidOperationException` at request time — EF Core cannot translate a `Where`/`OrderBy` applied *after* a constructor-based DTO projection (`new ProductDto(...)`). Fixed by always filtering/ordering the raw entities first and making the DTO `Select` the terminal query operator.
2. The global exception middleware was swallowing the real exception instead of logging it, which is what made bug #1 show up as an opaque `500` with nothing in the server log to diagnose it from. Fixed by logging unhandled exceptions via `ILogger` before returning the generic problem response.
3. Swagger UI's **Authorize** dialog for the Client Credentials flow sends `client_id`/`client_secret` via the `Authorization: Basic` header, not the form body, so clicking Authorize always failed with `invalid_client` even though a raw body-form `curl` call to `/connect/token` worked. `/connect/token` now accepts both.

Both docker-compose passes finished with an empty `docker logs inventory-api | grep -i error`.

## Running the tests

```bash
dotnet test
```

With coverage:

```bash
dotnet test --collect:"XPlat Code Coverage"
```

This produces a `coverage.cobertura.xml` per test project under `tests/*/TestResults/<guid>/`. To turn it into an HTML report:

```bash
dotnet tool install -g dotnet-reportgenerator-globaltool   # once
reportgenerator -reports:"tests/**/TestResults/**/coverage.cobertura.xml" -targetdir:coveragereport -reporttypes:Html
```

Current suite: 26 unit tests covering domain invariants (`Product.ApplyMovement` stock rules, `Category`/`InventoryMovement` validation) and application handlers (`CreateProductCommandHandler`, `RegisterInventoryMovementCommandHandler` — including the insufficient-stock and not-found paths — `DeleteCategoryCommandHandler`, and FluentValidation validators), all run without a real database via mocked repositories.

Measured coverage: **`Inventory.Domain` 66% lines / 85% branches**, **`Inventory.Application` 43% lines / 40% branches**. The gap in Application is deliberate, not an oversight: coverage was prioritized on handlers with actual business logic or failure modes worth locking down (`CreateProductCommandHandler`, `RegisterInventoryMovementCommandHandler`, `DeleteCategoryCommandHandler`) over the remaining CRUD handlers (`UpdateProduct`, `DeleteProduct`, the `Get*` query handlers), which are thin pass-throughs to a repository call with no branching logic of their own to break — a test for those would mostly be re-asserting that MediatR calls the method it was told to call. Given more time, the next tests added would be the two OAuth2/token-issuance paths in `TokenController` and the remaining CRUD handlers, in that order.

## Environment variables

Every configuration value is read from environment variables in the containerized deployment (Clean Code rule 5); `appsettings.Development.json` only provides non-secret local defaults for running outside Docker.

| Variable | Purpose |
|---|---|
| `ConnectionStrings__DefaultConnection` | SQL Server connection string. |
| `OAuth__ClientId` / `OAuth__ClientSecret` | Credentials accepted by `/connect/token`. |
| `OAuth__SigningKey` | HMAC-SHA256 key used to sign and validate issued JWTs. |
| `OAuth__Issuer` / `OAuth__Audience` | JWT `iss`/`aud` claims, validated on every protected request. |
| `OAuth__AccessTokenLifetimeMinutes` | Token lifetime. |
| `DB_SA_PASSWORD` (compose only) | SQL Server `sa` password, also interpolated into the API's connection string. |

`.env.example` lists the compose-level variables with their defaults — copy it to `.env` to override them locally.

## API surface

| Method | Route | Description |
|---|---|---|
| `POST` | `/connect/token` | OAuth2 Client Credentials token issuance. |
| `GET/POST` | `/api/products`, `GET/PUT/DELETE /api/products/{id}` | Product CRUD. |
| `GET/POST` | `/api/categories`, `GET/PUT/DELETE /api/categories/{id}` | Category CRUD. |
| `GET/POST` | `/api/products/{productId}/movements` | List / register inventory movements (the only way `Stock` changes). |

Full request/response contracts, validation rules and error codes: `docs/specs/`.

## Database schema

`Products`, `Categories`, `InventoryMovements`, with `Products.Stock` and `Products.Price` guarded by database-level `CHECK` constraints and `InventoryMovements.Quantity > 0`, in addition to the domain-level validation in `Product`/`InventoryMovement`. Schema is owned by EF Core Migrations (`src/Inventory.Infrastructure/Persistence/Migrations`) even though write *operations* go through Dapper — see ADR-2 in `docs/architecture-decisions.md` for why.

## Notes on AI-assisted development

This project was built with Claude Code. `docs/ai-usage.md` documents the prompts used, the spec-driven workflow (`PLAN.md` and `docs/specs/*.md` written ahead of the code they describe), which of the AI's architectural proposals were accepted, modified, or reversed during implementation (most notably the OAuth2 approach — see ADR-5), the three real bugs caught only by live verification against a real database and container (not by the mocked unit test suite), and a credential-handling incident found and remediated before this repository was ever made public.

## Decision-making

`docs/decision-making.md` answers the test's three generic judgment questions (a decision made with incomplete information, choosing between two valid approaches, and reverting a decision), independent of this specific technical solution, as requested.

## Known limitations

- The end-to-end verification above was manual (`curl`/Swagger against running instances), not an automated integration test. There is no automated test suite yet that runs against a real SQL Server instance (e.g. via Testcontainers) — the Dapper transactional path is covered by handler-level unit tests with mocked repositories, not an automated end-to-end DB test. Given that manual verification just caught three real bugs mocked tests could not, an automated Testcontainers-based suite covering the EF Core read repositories directly is the highest-value next addition, ahead of anything else on this list.
- The self-issued token endpoint supports a single configured client; a real multi-client deployment would need a client store, which was intentionally out of scope (see ADR-5).
