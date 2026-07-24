# Inventory Management API

A RESTful inventory management API built for the RedArbor Senior Developer technical test: Products, Categories and Inventory Movements, with CQRS, EF Core for reads, Dapper for writes, OAuth2 Client Credentials authentication, and full Docker Compose deployment. Includes a companion ASP.NET Core MVC web UI (`Inventory.Web`) that consumes this API exclusively over HTTP — added in response to the Phase 3 feedback round, see `docs/architecture-decisions.md` ADR-9/ADR-10.

## Tech stack

- .NET 8 / ASP.NET Core Web API + ASP.NET Core MVC (`Inventory.Web`)
- CQRS via MediatR, validation via FluentValidation
- EF Core (SQL Server provider) for all reads, migrations
- Dapper for all writes, including a transactional inventory-movement write path
- JWT-based OAuth2 Client Credentials Grant (self-issued, see `docs/specs/auth-endpoint.md`)
- Swagger / Swashbuckle with an OAuth2 "Authorize" button
- Docker secrets as the baseline for all sensitive configuration, with an optional real Azure Key Vault integration layered on top (see [Secrets](#secrets-docker-secrets--optional-azure-key-vault) below)
- `Inventory.Web`: typed `HttpClient` + `IHttpClientFactory`, a `DelegatingHandler` that attaches a cached OAuth2 bearer token to every outgoing call, Data Annotations for client-side validation
- xUnit, FluentAssertions, NSubstitute, coverlet
- Docker + Docker Compose (API + web UI + SQL Server 2022)

## Architecture

```
src/
  Inventory.Domain/          Entities, enums, domain exceptions. No external dependencies.
  Inventory.Application/     CQRS commands/queries/handlers, validators, DTOs, repository interfaces.
  Inventory.Infrastructure/  EF Core (reads), Dapper (writes), JWT issuance, DI wiring.
  Inventory.Api/             Controllers, Program.cs, Swagger, JWT bearer validation, exception middleware.
  Inventory.Web/             ASP.NET Core MVC UI. Talks to Inventory.Api only over HTTP — no reference to
                              Domain/Application/Infrastructure (see ADR-10). Own DTOs, own View Models.
tests/
  Inventory.Domain.Tests/          Unit tests for domain invariants (stock rules, validation).
  Inventory.Application.Tests/     Unit tests for command/query handlers (mocked repositories) and validators.
  Inventory.Api.Tests/             Unit tests for all 4 API controllers (mocked IMediator / auth services).
  Inventory.Api.FunctionalTests/   WebApplicationFactory + Testcontainers SQL Server — real HTTP pipeline, real DB.
  Inventory.Web.Tests/             Unit tests for ApiTokenProvider's token caching and ApiErrorTranslator.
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
cp .env.example .env                                          # DB_SA_PASSWORD, OAUTH_CLIENT_ID (not secret)
cp secrets/oauth_client_secret.txt.example secrets/oauth_client_secret.txt
cp secrets/oauth_signing_key.txt.example secrets/oauth_signing_key.txt
cp secrets/keyvault_client_secret.txt.example secrets/keyvault_client_secret.txt
docker compose up --build
```

This builds the API and web UI images, starts SQL Server 2022 in a container, waits for its health check, then starts the API — which applies all pending EF Core migrations automatically on startup (`DatabaseMigrationExtensions.ApplyPendingMigrationsAsync`, called before `app.Run()`) — followed by the web UI. No manual migration step is required, and no cloud account is required either: see [Secrets](#secrets-docker-secrets--optional-azure-key-vault) for why.

- API: `http://localhost:8080`
- Swagger UI: `http://localhost:8080/swagger`
- Web UI: `http://localhost:8081`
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

## Web UI (`Inventory.Web`)

An ASP.NET Core MVC application that consumes the API above — nothing more. It has no project reference to `Inventory.Domain`/`Application`/`Infrastructure`; every read and write goes through `InventoryApiClient`, a typed `HttpClient` that calls the same `/api/**` endpoints documented below, with a `DelegatingHandler` (`BearerTokenHandler`) attaching a cached OAuth2 access token (`ApiTokenProvider`, obtained the same way any external API consumer would — via `/connect/token`) to every request. See ADR-10 in `docs/architecture-decisions.md` for why this boundary is deliberate.

With `docker compose up --build`, it's already running at `http://localhost:8081`. It's built as a small admin dashboard (Bootstrap-based, no Tailwind/CDN dependency — everything ships vendored, consistent with the rest of the app), with a reusable `<icon>` Tag Helper (`IconTagHelper`) rendering inline SVGs instead of pulling in an icon font library. Covers:

- **Home** — a dashboard with 4 KPI cards computed from real API data only: total products/categories (`TotalCount` from each endpoint), a "low stock" count (a fixed UI-side threshold, `< 10` units — the domain has no per-product reorder-point field, so this is explicitly a dashboard heuristic, not an API concept), and total inventory value (`Price × Stock`, summed). There's deliberately no "recent movements across all products" widget: the API only exposes movements scoped to a single product (`GET /api/products/{id}/movements`), not a global feed, and building one would mean one API call per product just to populate a homepage widget.
- **Products** — list (with a category filter, low-stock badges), create, edit, delete.
- **Categories** — list, create, edit, delete (the UI surfaces the API's 400 if a category still has products, rather than hiding it).
- **Inventory movements** — per-product history (with product/category shown per row) and two dedicated screens, "Entrada" and "Salida" (`/Products/{id}/Movements/Entrada` and `.../Salida`), each registering a fixed movement type with no type selector — clearer than one shared form with an In/Out dropdown. Insufficient-stock and concurrency-conflict errors from the API are shown as a plain validation message instead of a raw exception.

Server-side validation errors from the API (`ProblemDetails`, RFC 7807) are caught by `ApiException`, translated to Spanish by `ApiErrorTranslator` (a presentation-only mapping of the API's own English messages — the API's code and messages stay in English per Clean Code rule 1, which explicitly exempts user-facing response text), and surfaced either as `ModelState` errors on the form or a dismissible banner (`TempData["ErrorMessage"]`), never as an unhandled-exception page. Forms also validate client-side via Data Annotations + the vendored jQuery Validation Unobtrusive scripts (no CDN dependency); the app's culture is fixed to `es-MX` so currency and validation messages format correctly regardless of the container's OS locale. A small site-wide script (`wwwroot/js/site.js`) shows a loading state (disabled button + spinner) on any form that actually submits — skipped automatically when client-side validation blocks the submission — covering the "loading states" the Phase 3 UI evaluation criteria call out explicitly.

To run it outside Docker: `dotnet run --project src/Inventory.Web` (defaults to `http://localhost:5210`, see `Properties/launchSettings.json`), with `Api__BaseUrl` in `appsettings.Development.json` already pointing at `http://localhost:8080` — run the API locally first (see below).

## Secrets: Docker secrets + optional Azure Key Vault

Responding to the Phase 3 feedback, `docker-compose.yml` no longer has any insecure default value — `DB_SA_PASSWORD` is a required environment variable (compose refuses to start without it), and every other secret (`OAuth__ClientSecret`, `OAuth__SigningKey`) is delivered as a **Docker secret**: a local file under `secrets/*.txt` (gitignored; `secrets/*.txt.example` is the versioned template), mounted at `/run/secrets/<name>` and picked up automatically by `builder.Configuration.AddKeyPerFile("/run/secrets", optional: true)` in both `Inventory.Api` and `Inventory.Web`'s `Program.cs`. This is the baseline — it works for anyone, with no cloud account, which is why the Getting Started steps above just `cp` the `.example` files.

On top of that baseline, `Inventory.Api` supports a real, optional **Azure Key Vault** integration: if `KeyVault__Uri` is set, `Program.cs` adds `AddAzureKeyVault(...)` with a `ClientSecretCredential`, and the same configuration keys (`OAuth:ClientSecret`, `OAuth:SigningKey`, `ConnectionStrings:DefaultConnection`) are resolved from Key Vault instead of the local files — no other code changes. See ADR-9 in `docs/architecture-decisions.md` for the full reasoning, including the honest caveat that reaching Key Vault itself still requires a bootstrap credential (a narrowly-scoped, revocable Service Principal), which is not the same thing as "the secrets problem goes away."

To create your own free Key Vault and try this layer (none of this is required to run the project):

```bash
az group create --name inventory-rg --location eastus
az keyvault create --name <globally-unique-name> --resource-group inventory-rg

az keyvault secret set --vault-name <globally-unique-name> --name "OAuth--ClientSecret" --value "<your-secret>"
az keyvault secret set --vault-name <globally-unique-name> --name "OAuth--SigningKey" --value "<your-signing-key>"
az keyvault secret set --vault-name <globally-unique-name> --name "ConnectionStrings--DefaultConnection" --value "<your-connection-string>"

az ad sp create-for-rbac --name inventory-api-sp   # note the appId, password and tenant it prints

az keyvault role assignment create \
  --role "Key Vault Secrets User" \
  --assignee <appId-from-previous-command> \
  --scope $(az keyvault show --name <globally-unique-name> --query id -o tsv)
```

Then set, in your local `.env` (never in the repo):

```
KEYVAULT_URI=https://<globally-unique-name>.vault.azure.net/
KEYVAULT_TENANT_ID=<tenant-from-az-ad-sp-create-for-rbac>
KEYVAULT_CLIENT_ID=<appId-from-az-ad-sp-create-for-rbac>
```

and put the `password` value from `az ad sp create-for-rbac` into `secrets/keyvault_client_secret.txt`. Restart with `docker compose up --build` — the API now reads its secrets from Key Vault instead of the local files, with zero code changes.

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

A third pass, once `Inventory.Web` and the Docker-secrets scheme were built for Phase 3, exercised the full stack again (`docker compose up --build` with `api` + `web` + `sqlserver`) end-to-end through the web UI itself: create category → create product → edit product → register `In`/`Out` movements → attempt an over-large `Out` movement and confirm the insufficient-stock error renders as a plain form message, not a raw exception → attempt to delete a category still referenced by a product and confirm the same → delete a product. That pass caught two more real bugs, neither visible from the API's own test suite or from Phase 1/2 manual verification, because both only surface when a second consumer with its own data flow exercises the same API:
4. The Docker secrets for `OAuth__SigningKey`/`OAuth__ClientSecret` were named with `--` in `docker-compose.yml`'s `target:` field — that's the Azure Key Vault naming convention, not the `AddKeyPerFile` one (which uses `__`, like environment variables). Token issuance failed with a `500` (empty signing key) until the target names were corrected.
5. Deleting a product that still had inventory movements threw a raw SQL foreign-key violation (`500`) instead of a clean business error — `DeleteProductCommandHandler` never got the same associated-records guard that `DeleteCategoryCommandHandler` already had (ADR-6). Fixed the same way, now covered by ADR-11.

A fourth pass, after `Inventory.Api.FunctionalTests` and the loading-state UX were added to close the two gaps found on a literal re-read of the Phase 3 feedback, caught two more real bugs — one while building the functional test suite itself, one during a live manual walkthrough of the running stack:
6. Every functional test hitting a protected endpoint failed with `401`, even though the token endpoint issued a valid JWT — `AddJwtAuthentication` read `OAuth:SigningKey`/`Issuer`/`Audience` eagerly (at service-registration time), and under `WebApplicationFactory` the test configuration hadn't been applied yet at that point, so the key used to *validate* tokens didn't match the one used to *sign* them. Fixed by making the read lazy via `AddOptions<JwtBearerOptions>().Configure<IConfiguration>(...)`, now covered by ADR-12.
7. The inventory movement history table showed timestamps in the Docker container's OS timezone (UTC by default) instead of the user's actual local time, because `.ToLocalTime()` converts based on the *server's* timezone, not the viewer's — a no-op inside a UTC container. Fixed with an explicit `DateTimeExtensions.ToMexicoCityTime()` conversion, consistent with the `es-MX` culture already fixed for currency formatting.

## Running the tests

Unit tests only (fast, no Docker required):

```bash
dotnet test --filter "FullyQualifiedName!~FunctionalTests"
```

Everything, including the functional test suite (requires Docker running — it spins up a real, disposable SQL Server container via Testcontainers):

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

Current suite: **53 unit tests** (mocked, no real database or running process) across 4 projects, plus **12 functional tests** against a real API + real SQL Server:
- `Inventory.Domain.Tests` (13) — domain invariants: `Product.ApplyMovement` stock rules, `Category`/`InventoryMovement` validation.
- `Inventory.Application.Tests` (13) — command/query handlers (mocked repositories) and FluentValidation validators.
- `Inventory.Api.Tests` (17) — all 4 controllers (`Products`, `Categories`, `InventoryMovements`, `Token`) with a mocked `IMediator`/auth services, added in response to the Phase 3 feedback that the API had no controller-level tests. `TokenController` in particular covers unsupported grant types, invalid credentials, body-form credentials, and the `Authorization: Basic` header path (ADR-8).
- `Inventory.Web.Tests` (10) — `ApiTokenProvider`'s token caching, first-call request shape, and cache-hit behavior against a stubbed `HttpMessageHandler` (no real HTTP call), plus `ApiErrorTranslator`'s pattern-matching for every API error message it currently recognizes and its unrecognized-message fallback.
- `Inventory.Api.FunctionalTests` (12) — the Phase 3 feedback asked for *"unit and functional tests"*; this closes the "functional" half. `WebApplicationFactory<Program>` drives the real ASP.NET Core pipeline (routing, JWT auth, MediatR, EF Core/Dapper) against a real, disposable SQL Server container (Testcontainers, ADR-12) — not an in-memory provider, deliberately: ADR-7's bug is specifically the kind of thing EF Core's InMemory provider would not reproduce. Covers the token endpoint (issue/reject/unauthenticated, 3 tests), a full product lifecycle across 5 focused tests (create + get by id, filter by category, update, delete, 404 for a non-existent id), inventory movements (register in/out and verify stock on the real row, insufficient-stock rejection without a partial write, 2 tests), and category deletion blocked by associated products (ADR-6, 2 tests). Building this suite caught one more real bug — see ADR-12.

Measured coverage (`dotnet test --collect:"XPlat Code Coverage"` + `reportgenerator`, unit tests only): **`Inventory.Domain` 83% lines / 85% branches**, **`Inventory.Application` 33% lines / 28% branches**, **`Inventory.Api` 44% lines / 37% branches** (all 4 controllers are 96–100%; the uncovered 0% classes are `Program`, Swagger/auth/migration startup extensions, and the exception middleware — startup wiring and cross-cutting middleware, not business logic), **`Inventory.Web` 9% lines / 6% branches** (only `ApiTokenProvider` and `ApiErrorTranslator` have real branching logic worth a unit test; controllers/views are thin HTTP-to-view glue verified manually, see the walkthrough below — see Known limitations).

The gap in `Application` is deliberate, not an oversight: coverage was prioritized on handlers with actual business logic or failure modes worth locking down (`CreateProductCommandHandler`, `RegisterInventoryMovementCommandHandler`, `DeleteCategoryCommandHandler`) over the remaining CRUD handlers (`UpdateProduct`, `DeleteProduct`, the `Get*` query handlers), which are thin pass-throughs to a repository call with no branching logic of their own to break.

## Environment variables

Every configuration value is read from environment variables or Docker secrets in the containerized deployment (Clean Code rule 5); `appsettings.Development.json` only provides non-secret local defaults for running outside Docker. See [Secrets](#secrets-docker-secrets--optional-azure-key-vault) above for the full reasoning behind the split.

| Variable | Delivered via | Purpose |
|---|---|---|
| `ConnectionStrings__DefaultConnection` | env var (local) / Key Vault (optional) | SQL Server connection string. |
| `DB_SA_PASSWORD` | `.env`, required (no default) | SQL Server `sa` password, interpolated into the API's connection string. |
| `OAuth__ClientId` | env var, not sensitive | Client id accepted by `/connect/token`. |
| `OAuth__ClientSecret` | Docker secret (`secrets/oauth_client_secret.txt`) / Key Vault | Client secret accepted by `/connect/token`. |
| `OAuth__SigningKey` | Docker secret (`secrets/oauth_signing_key.txt`) / Key Vault | HMAC-SHA256 key used to sign and validate issued JWTs. |
| `OAuth__Issuer` / `OAuth__Audience` | env var, not sensitive | JWT `iss`/`aud` claims, validated on every protected request. |
| `OAuth__AccessTokenLifetimeMinutes` | env var, not sensitive | Token lifetime. |
| `KeyVault__Uri` / `KeyVault__TenantId` / `KeyVault__ClientId` | `.env`, optional | Enables the Azure Key Vault layer when set; ignored otherwise. |
| `KeyVault__ClientSecret` | Docker secret (`secrets/keyvault_client_secret.txt`), optional | Service Principal secret used only to authenticate *to* Key Vault. |
| `Api__BaseUrl` (`Inventory.Web` only) | env var, not sensitive | Base URL of the API the web UI talks to. |

`.env.example` lists the compose-level, non-secret variables — copy it to `.env` to override them locally. `secrets/*.txt.example` lists the Docker-secret files — copy each to the same name without `.example` to override them locally.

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

This project was built with Claude Code. `docs/ai-usage.md` documents the prompts used, the spec-driven workflow (`PLAN.md` and `docs/specs/*.md` written ahead of the code they describe), which of the AI's architectural proposals were accepted, modified, or reversed during implementation (most notably the OAuth2 approach — see ADR-5), the five real bugs caught only by live verification against a real database and container (not by the mocked unit test suite) — three from the original build, two more surfaced while building and manually walking through `Inventory.Web` in Phase 3 — a credential-handling incident found and remediated before this repository was ever made public, and the Phase 3 feedback round that led to the Docker-secrets/Key-Vault hardening (ADR-9), the controller test suite, and the `Inventory.Web` project documented above.

## Decision-making

`docs/decision-making.md` answers the test's three generic judgment questions (a decision made with incomplete information, choosing between two valid approaches, and reverting a decision), independent of this specific technical solution, as requested.

## Known limitations

- The self-issued token endpoint supports a single configured client; a real multi-client deployment would need a client store, which was intentionally out of scope (see ADR-5).
- `Inventory.Web` has unit coverage only for `ApiTokenProvider` and `ApiErrorTranslator` (its two pieces of non-trivial logic); its controllers and views were verified manually (see the walkthrough above), and indirectly by `Inventory.Api.FunctionalTests` (which exercises the same API endpoints the Web UI calls), rather than with their own `WebApplicationFactory`-style integration tests. Given more time, that would be the next addition on the web-UI side.
- `Inventory.Api.FunctionalTests` covers the golden path and one representative failure case per resource (insufficient stock, category-with-products, invalid credentials) — it does not re-test every validation rule already covered by the unit test suite, and it does not attempt to reproduce the optimistic-concurrency race condition from ADR-4 (two genuinely simultaneous requests), which is hard to assert deterministically in a test.
