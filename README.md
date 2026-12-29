# ApexPost Logistics Counter Platform

ApexPost is a .NET 10 / C# 14 ASP.NET Core MVC counter platform for branch retail sales, shipping, money orders, identity checks, inventory, reporting, and audit. The solution uses a layered domain/application/infrastructure/web architecture. Data is stored in Microsoft SQL Server through EF Core 10, behind repository and query interfaces.

**Repository:** <https://github.com/vercellmotive/ApexPost-TusharSharma> (it was `vercellmotive/ApexPost`, and the old address redirects). A zip has no Git history, so [`docs/GIT-HISTORY.md`](docs/GIT-HISTORY.md) lists the commits and pull requests.

## Requirements and run

**Run order for the Week 4 API:** (1) create the Week 3 database with steps 1 to 3 below, then run `ApexPost.Web` once (step 5) so it seeds the branches, because creating a shipment checks its origin branch against them (the migrations alone add no branches), (2) set the API's secrets (the JWT signing key and a partner key, shown under Week 4 Part D), (3) start the API with `dotnet run --project ApexPost.Api --launch-profile https`, then open `https://localhost:7180/swagger`. The courier app comes after that (see Part D).

You need the .NET 10 SDK and a SQL Server you control. Free options include SQL Server Developer or Express, LocalDB on Windows, or the Developer image in Docker, plus SSMS. Docker Desktop itself needs a paid plan at larger companies. Never use a shared training database.

1. Restore the local `dotnet-ef` tool and the solution's packages. `dotnet ef` fails with `NETSDK1004` if the projects haven't been restored:

```bash
dotnet tool restore
```

```bash
dotnet restore ApexPost.Backend.slnf
```

2. Set the connection string for your server. It stays out of source control. On LocalDB, for example:

```bash
dotnet user-secrets set "ConnectionStrings:ApexPostDb" "Server=(localdb)\MSSQLLocalDB;Database=ApexPostDb;Trusted_Connection=True;TrustServerCertificate=True" --project ApexPost.Web
```

3. Create `ApexPostDb` and apply the migrations. Set `APEXPOST_DESIGN_CONNECTION` to the same connection string first, because design-time tools don't read user-secrets:

```bash
dotnet ef database update --project ApexPost.Infrastructure --startup-project ApexPost.Infrastructure
```

If you prefer SSMS, run `sql/schema/ApexPostDb-idempotent.sql` in an empty `ApexPostDb` instead.

4. Set a partner API key (needed only for `/integration/parcel-status`):

```bash
dotnet user-secrets set "Integration:ApiKey" "Choose-a-long-random-partner-key" --project ApexPost.Web
```

5. Run the app. In Development the first start seeds 5 branches, 20 staff, 30 products, 10 zones with 60 rates, and over 200 historical transactions. All of it is fictional.

```bash
dotnet run --project ApexPost.Web --launch-profile https
```

Open the HTTPS URL it prints and sign in with an account below. Warnings fail the build through `Directory.Build.props`.

If it stops with `Unable to configure HTTPS endpoint`, your machine has no development certificate. Create and trust one, which may ask for your password, then run the app again:

```bash
dotnet dev-certs https --trust
```

To regenerate the idempotent script after adding a migration:

```bash
dotnet ef migrations script --idempotent --project ApexPost.Infrastructure --startup-project ApexPost.Infrastructure -o sql/schema/ApexPostDb-idempotent.sql
```

### Tests

Every test runs from Visual Studio Test Explorer or from the command line, with nothing to install or configure beyond the .NET 10 SDK. SQLite runs in memory, Couchbase Lite in a temporary folder, and the API and web app in process:

```bash
dotnet test ApexPost.Backend.slnf
```

| Project | Level | What it holds |
|---|---|---|
| `ApexPost.UnitTests` | Unit | Domain rules, services with Moq, validation rules, the typed API client against fake HTTP handlers, the outbox with Moq, Week 3 domain and services |
| `ApexPost.IntegrationTests` | Integration | Repositories on SQLite and SQL Server, Couchbase Lite, API and MVC endpoints through `WebApplicationFactory`, the resilience pipeline |
| `ApexPost.Specs` | Acceptance (BDD) | Reqnroll feature files: shipment creation, scan sync, access control |
| `ApexPost.Testing` | (no tests) | Shared test doubles and factories |

One level at a time, or one area:

```bash
dotnet test ApexPost.UnitTests
```

```bash
dotnet test ApexPost.IntegrationTests
```

```bash
dotnet test ApexPost.Specs
```

```bash
dotnet test ApexPost.Backend.slnf --filter "FullyQualifiedName~ShipmentService"
```

To check that every test follows the naming and Arrange-Act-Assert rules in `TESTING-STRATEGY.md` section 7, run this. It needs only Python 3 and exits with 1 if any test breaks a rule:

```bash
python3 tools/check-test-conventions.py
```

The SQL Server tests are reported as skipped unless a server is configured. Point them at a server you control: each run creates and drops its own disposable database and never touches `ApexPostDb`:

```bash
APEXPOST_TEST_SQLSERVER="Server=localhost;User Id=<user>;Password=<password>;TrustServerCertificate=True" dotnet test ApexPost.Backend.slnf
```

Code coverage (coverlet, free) and its summary (ReportGenerator, a local tool in `dotnet-tools.json`):

```bash
dotnet test ApexPost.Backend.slnf --collect:"XPlat Code Coverage" --results-directory TestResults
```

```bash
dotnet tool restore
```

```bash
dotnet reportgenerator -reports:"TestResults/*/coverage.cobertura.xml" -targetdir:docs/week5/coverage -reporttypes:"TextSummary;MarkdownSummaryGithub" -assemblyfilters:"-ApexPost.Testing;-ApexPost.Client;-ApexPost.Client.Consumer;-ApexPost.Courier.Offline.Harness" -classfilters:"-*Migrations*"
```

#### Latest results

| Run | Unit | Acceptance (Specs) | Integration | Total |
|---|---|---|---|---|
| `dotnet test ApexPost.slnx` (no setup) | 316 passed | 24 passed | 315 passed, 36 skipped | **655 passed, 0 failed, 36 skipped** |
| With `APEXPOST_TEST_SQLSERVER` (SQL Server 2022 in Docker) | 316 passed | 24 passed | 351 passed | **691 passed, 0 failed, 0 skipped** |

The logs are [`docs/week5/test-run.txt`](docs/week5/test-run.txt) and [`docs/week5/test-run-with-sql-server.txt`](docs/week5/test-run-with-sql-server.txt). [`docs/week5/test-run.png`](docs/week5/test-run.png) is a Terminal screenshot of the first run. Line coverage is 78.1% and branch coverage 67.6%; [`docs/week5/coverage/Summary.txt`](docs/week5/coverage/Summary.txt) has it per class, and `TESTING-STRATEGY.md` section 9 comments on it.

### Web configuration reference

Most settings read by `ApexPost.Web` are declared in `ApexPost.Web/appsettings.json`. Secret-valued keys are present as empty strings only to show the configuration shape; they are intentionally unusable until supplied through user-secrets or deployment secrets. Do not replace these placeholders with real credentials in the checked-in file.

| Key | Checked-in default | Purpose |
|---|---|---|
| `ConnectionStrings:ApexPostDb` | Not in source | SQL Server connection, set with user-secrets. |
| `Database:SeedOnStartup` | `false` (`true` in Development) | Seeds an empty database on startup. It never creates or migrates the schema. |
| `Inventory:LowStockThreshold` | `5` | Quantity at or below which a product counts as low stock. |
| `Integration:ApiKey` | Empty | Single-partner API key, reported as partner `default`. |
| `Integration:Partners:<PartnerId>:ApiKey` | `CourierA` shown with empty key | Per-partner API key; add one entry per integration partner. |
| `Security:AllowedIps` | Loopback addresses | Client IP allowlist for integration and administrator routes. |
| `ForwardedHeaders:KnownProxies` | Empty | Explicit trusted reverse-proxy addresses; configure when deployed behind a proxy. |
| `MaintenanceMode:Enabled` | `false` | Enables the maintenance response while leaving `/health` available. |
| `MaintenanceMode:RetryAfterSeconds` | `120` | `Retry-After` value during maintenance. |
| `RateLimiting:Login` | 3 per 60 s | `PermitLimit` and `WindowSeconds` per client IP. |
| `RateLimiting:Partner` | 60 per 60 s | `PermitLimit` and `WindowSeconds` per partner. |
| `CourierRates:MaxConcurrentRequests` | `4` | Concurrent calls allowed to the simulated courier rate service. |
| `CourierRates:SimulatedDelayMs` | `20` | Simulated courier rate latency. |
| `Transactions:MoneyOrderFee` | `10` | Fee per money order in AUD. |
| `Cors:PartnerTrackingWidgetOrigin` | Example HTTPS origin | Browser origin permitted for the partner tracking widget. |
| `Transactions:HighValueMoneyOrderThreshold` | `1000` | Identity-verification threshold in AUD. |
| `Transactions:MaximumMoneyOrderAmount` | `20000` | Maximum money-order principal in AUD. |
| `ShippingPricing:ParcelWeightSurchargePerKilogram` | `1.5` | Default parcel weight surcharge in AUD/kg. |
| `CourierTracking:TimeoutMs` | `1500` | Simulated tracking lookup timeout. |
| `CourierTracking:SimulatedDelayMs` | `50` | Simulated tracking lookup delay. |
| `Performance:SlowActionThresholdMs` | `500` | Action filter warning threshold. |
| `Performance:SlowRequestThresholdMs` | `500` | Request timing warning threshold. |

Settings are validated at startup, so an invalid value stops the app with a clear error.

## Demo staff accounts

Every staff member has their own password, stored only as a salted PBKDF2-SHA256 hash in `staff.json`. These are fictional seed accounts for local demos and must not be used in production.

| Role | Email | Password | Staff ID | Branch |
|---|---|---|---|---|
| Branch Manager | `alice@apexpost.com` | `Apex-Alice-2026!` | STF001 | B001 |
| Counter Clerk | `ben@apexpost.com` | `Apex-Ben-2026!` | STF002 | B001 |
| Auditor | `frank@apexpost.com` | `Apex-Frank-2026!` | STF006 | B002 |
| Administrator | `olive@apexpost.com` | `Apex-Olive-2026!` | STF015 | B001 |

All 20 seeded accounts follow the same pattern, `Apex-<Name>-2026!`, using the capitalised name from the email address. Administrators can set a new password on the staff edit screen. Login allows 3 attempts per minute per IP address, so wait a minute after that.

Branches enforce their real opening hours in their own time zone, so a sale outside those hours is rejected. An administrator can change the hours on the Branches screen to demonstrate sales at any time.

## Features

- Administrator screens to add and edit branches (hours, time zone, terminals), close or reopen them, and add and edit products. Stock rows and the catalogue cache stay in step automatically.
- A transactions screen where Branch Managers void or refund a paid sale, with a required reason.
- Branch terminals, branch operating hours, staff roles, and administrator staff add/edit/deactivate with per-staff passwords. Staff uniqueness/branch rules and ID allocation live in an application service with process-local write serialization.
- A branch-scoped product catalogue and inventory view; `rowversion` and a check constraint stop stock going negative.
- A counter basket mixing retail lines, several shipments and several money orders with an identity check and payment, plus dedicated money order and identity verification screens. Parcel validation, shipping pricing and the identity threshold rule all apply. A sale commits its stock, transaction, lines and payment together. Sales that collide are retried on fresh data, and stock can never go negative; a conflict that outlasts the retries returns a 409.
- Identity verification uses a replaceable simulated format-check service; the clerk cannot mark a check successful. The interface retains only a masked document value and result, and the UI explains that no external identity provider is contacted.
- Branch-manager stock adjustments run through `usp_AdjustStock`, which writes `StockAdjustments` history. They require a quantity change and enumerated reason, enforce branch ownership and non-negative stock, and are included in the append-only audit log.
- Voids and refunds restock retail items in the same commit as the status change.
- Shipping label preview with the recipient address, ten data-backed destination zones and service levels. Parcels need dimensions and have service-level weight limits; letters are limited to 0.5 kg.
- Set-based price revision by category, using `ExecuteUpdateAsync`.
- Reports through query services and stored procedures, with a date picker for daily retail/services sales (opening on the latest day with sales), low stock, shipping volumes, and an auditor-only money-order/identity-verification summary.
- Domain events for low stock, completed transactions, money orders, and void/refund notifications, shown on that branch's dashboard.
- Audit storage in the `AuditEntries` table, committed separately from the sale, covering business actions only (sales, money orders, identity checks, voids, refunds, stock, and staff, branch and product changes), including denied attempts, and `AUDIT-SAMPLE.json`. A failed audit write never fails the business action. Full document numbers, passwords, API keys, and card data are not written to audit entries.
- Configurable shipping surcharge (`ShippingPricing:ParcelWeightSurchargePerKilogram`) and injectable shipping-pricing delegate; transaction status and payment state are mapped to their own columns and tables.
- Cookie authentication with staff, role, and branch claims; antiforgery on state-changing form posts.
- More than 13 active middleware stages for security, request handling, routing, compression, rate limiting, and observability. The exact order is documented in `DESIGN.md`.

## Screenshots and sample requests

Screens captured from the running app are in [`docs/screenshots`](docs/screenshots):

| Screen | File |
|---|---|
| Login | [01-login.png](docs/screenshots/01-login.png) |
| Branch dashboard | [02-branch-dashboard.png](docs/screenshots/02-branch-dashboard.png) |
| Catalogue and stock | [03-catalogue-and-stock.png](docs/screenshots/03-catalogue-and-stock.png) |
| Counter transaction | [04-counter-transaction.png](docs/screenshots/04-counter-transaction.png) |
| Money order | [05-money-order.png](docs/screenshots/05-money-order.png) |
| Identity verification | [06-identity-verification.png](docs/screenshots/06-identity-verification.png) |
| Shipping label | [07-shipping-label.png](docs/screenshots/07-shipping-label.png) |
| Transactions, void and refund | [08-transactions-void-refund.png](docs/screenshots/08-transactions-void-refund.png) |
| Reports | [09-reports.png](docs/screenshots/09-reports.png) |
| Auditor report | [10-auditor-report.png](docs/screenshots/10-auditor-report.png) |
| Staff, branch and product management | [11](docs/screenshots/11-staff-management.png), [12](docs/screenshots/12-branch-management.png), [13](docs/screenshots/13-product-management.png) |

Import [`docs/ApexPost.postman_collection.json`](docs/ApexPost.postman_collection.json) into Postman for sample requests.

## API key and network configuration

Partner API keys are read from user-secrets or deployment configuration. Configure a separate key per partner and do not place real keys in `appsettings*.json` or source control. `Integration:ApiKey` is the simplest option for a single partner:

```bash
dotnet user-secrets set "Integration:ApiKey" "Choose-a-long-random-partner-key" --project ApexPost.Web
```

For multiple partners, use a unique secret for each configured partner ID:

```bash
dotnet user-secrets set "Integration:Partners:CourierA:ApiKey" "Courier-A-long-random-key" --project ApexPost.Web
```

```bash
dotnet user-secrets set "Integration:Partners:CourierB:ApiKey" "Courier-B-long-random-key" --project ApexPost.Web
```

Example request:

```bash
curl -k -H "X-Api-Key: <configured-key>" https://localhost:7125/integration/parcel-status
```

```bash
curl -k https://localhost:7125/health
```

The integration endpoint and administrator staff routes also apply an IP allowlist; the integration endpoint applies a per-partner rate limit. For production behind a reverse proxy, configure `ForwardedHeaders:KnownProxies` with the proxy IP addresses, then configure `Security:AllowedIps` for the actual approved clients. Forwarded headers are accepted only from trusted proxies; trusting arbitrary `X-Forwarded-For` values lets a caller spoof its address. Set `Cors:PartnerTrackingWidgetOrigin` to the approved widget origin. CORS is a browser policy, not authentication or an API security boundary.

The simulated courier tracking lookup has a bounded timeout. Configure `CourierTracking:TimeoutMs` and `CourierTracking:SimulatedDelayMs` to exercise success and timeout behavior; a lookup timeout returns 504, while caller cancellation remains cancellation.

Shipping rates use configured zone multipliers and a tiered service-level base rate. The parcel weight surcharge defaults to AUD 1.50/kg and can be overridden with `ShippingPricing:ParcelWeightSurchargePerKilogram`; negative values fail startup validation.

## Audit sample provenance

`AUDIT-SAMPLE.json` holds real entries from `AuditEntries`, captured while the app ran on SQL Server. To refresh it from SQL Server:

```bash
sqlcmd -d ApexPostDb -Q "SELECT TOP (50) * FROM dbo.AuditEntries ORDER BY TimestampUtc DESC FOR JSON PATH"
```

## Git workflow

Use a short-lived feature branch for each coherent assignment change, push it, and open a pull request with a scope-specific title. Require a warning-free build and passing tests before merge, and never include user-secrets or runtime audit logs. [`docs/GIT-HISTORY.md`](docs/GIT-HISTORY.md) lists the pull requests and their status.

Example local sequence:

```powershell
git switch -c feature/audit-sample-provenance
git add README.md DESIGN.md
git commit -m "docs: make audit evidence reproducible"
git push -u origin feature/audit-sample-provenance
```

## Repeating the blocking demo in SSMS

The evidence in `PERFORMANCE.md` was captured with `sqlcmd`. To repeat it in SSMS on a demo database:

1. Open `sql/transactions/blocking_session_1_writer.sql` and run only its `BEGIN TRANSACTION` and `UPDATE` statements.
2. In a second window, run `sql/transactions/blocking_session_2_reader.sql`. The final query keeps waiting.
3. In a third window, run the `sys.dm_exec_requests` query from step 3 of the first script, and take a screenshot.
4. Run `ROLLBACK TRANSACTION` in the first window. The second window then finishes.

The `sqlcmd` output of the same demo is already in the blocking section of `PERFORMANCE.md`. In `sqlcmd`, these scripts need `-I`, because the filtered index on `BranchStock` requires `QUOTED_IDENTIFIER ON`. SSMS turns it on by default.

## Least-privilege login

Run the app under a restricted login rather than `sa`. Create the login and its password outside source control, apply migrations with a deployment login, run `sql/security/least_privilege_role.sql`, then add the user to the `apexpost_app` role. The app has been tested this way.

## Database artifacts

| Path | Contents |
|---|---|
| `ApexPost.Infrastructure/Persistence/Migrations` | `InitialCreate`, `AddWorkloadIndexes`, `AddStoredProcedures`, `AddRemainingAuditColumns`, `ReplaceLowStockIndexWithFiltered`, `AddShipmentDestinationAddress`, `StampCreatedByInAdjustStock`, `AddShipmentDimensionsCheck`, `ValidateChangedByInAdjustStock`, `TightenPaymentAndRoleColumns`, `DropRedundantShippingRateIndex` |
| `sql/schema` | Generated idempotent schema script, and `schema_fingerprint.sql` for comparing two databases |
| `sql/procedures` | Stored procedures, with `CREATE OR ALTER` |
| `sql/reports` | Reporting queries |
| `sql/transactions` | Atomic sale in T-SQL, and the two-session blocking demo |
| `sql/performance` | Volume generator and evidence scripts for `PERFORMANCE.md` |
| `sql/security` | Least-privilege application role, and a reporting role with no table access |

## Seed data

`DatabaseSeeder` adds the operational rows once, and migrations add reference data. Its source files in `ApexPost.Infrastructure/Data` hold five branches, twenty staff, thirty products and 150 stock rows, and it generates over 200 transactions deterministically, including voids and refunds.

## Week 4 Part A: the courier's offline store

Couriers lose network coverage but must still record pickups and deliveries, so `ApexPost.Courier.Offline` keeps shipment scans on the device in an embedded [Couchbase Lite](https://www.couchbase.com/products/lite/) database named `apexpost_courier`. It uses the free Community Edition NuGet package `Couchbase.Lite` 4.1.2. Couchbase Server and Sync Gateway are not needed, and the Week 3 SQL Server code is untouched. The design reasons are in [`OFFLINE-DESIGN.md`](OFFLINE-DESIGN.md).

| Part | Where |
|---|---|
| Scan model, `IScanRepository`, `IShipmentUploader` (no Couchbase types) | `ApexPost.Courier.Offline/Domain` |
| `CourierDatabase` (opens the database, creates the indexes, listens for changes), `CouchbaseScanRepository`, the SQL++ text | `ApexPost.Courier.Offline/Storage` |
| `OutboxService` and the fake uploader | `ApexPost.Courier.Offline/Sync` |

Run the harness. The database goes in your local application data folder (`~/Library/Application Support/ApexPost/courier` on macOS, `~/.local/share/ApexPost/courier` on Linux, `%LOCALAPPDATA%\ApexPost\courier` on Windows) unless you pass `--data <folder>`:

```bash
dotnet run --project ApexPost.Courier.Offline.Harness
dotnet run --project ApexPost.Courier.Offline.Harness -- --explain
```

The menu is Add Scan, Find by Tracking Number, List Pending, Simulate Sync, Delete Scan and Exit. A new scan is always saved on the device as Pending. Simulate Sync runs the outbox against a fake server, which rejects a scan whose notes contain `[fail]`, so you can see the Failed outcome. The change listener prints the ids of changed documents and a live pending count. Use one program at a time on a data folder (see the design note).

The tests need no network and no server. The integration tests open a real embedded database in a temporary folder:

```bash
dotnet test ApexPost.IntegrationTests --filter "FullyQualifiedName~IntegrationTests.Offline"
```

Screenshots of the query results and the listener log, and the query plans, are in [`docs/week4-partA`](docs/week4-partA).

## Week 4 Part B: the shipment API

`ApexPost.Api` is an ASP.NET Core Web API with controllers, minimal hosting in `Program.cs`, and no `Startup.cs`. It reuses the Week 3 EF Core registration, and keeps shipments and scans in a new `tracking` schema of the same `ApexPostDb` database. The endpoints, status codes, validation rules and design are in [`API-NOTES.md`](API-NOTES.md).

1. Set the connection string for the API. It reads the same `ApexPostDb` database as the Week 3 app, so use the same value:

```bash
dotnet user-secrets set "ConnectionStrings:ApexPostDb" "Server=(localdb)\MSSQLLocalDB;Database=ApexPostDb;Trusted_Connection=True;TrustServerCertificate=True" --project ApexPost.Api
```

2. Run it. In Development it applies the tracking migrations and adds twelve fictional shipments, `APX-10000001` to `APX-10000012`:

```bash
dotnet run --project ApexPost.Api --launch-profile https
```

To apply the tracking migrations yourself instead, set `APEXPOST_DESIGN_CONNECTION` as for Week 3 and run:

```bash
dotnet ef database update --project ApexPost.Tracking.Infrastructure --startup-project ApexPost.Tracking.Infrastructure --context TrackingDbContext
```

3. Send the requests in [`ApexPost.Api/ApexPost.Api.http`](ApexPost.Api/ApexPost.Api.http) from Visual Studio, Rider or the VS Code REST Client. Every endpoint has a success request and a failure request.

## Week 4 Part C: OpenAPI, Swagger UI, versioning and the client SDK

### OpenAPI, the built-in generator and Swagger UI

These are three different things:

- **The OpenAPI specification** is a standard, language-neutral JSON or YAML format that describes an HTTP API: its paths, operations, parameters, request and response schemas, status codes and security. It is a contract, not code. Our documents are `/openapi/v1.json` and `/openapi/v2.json`, and copies are committed in [`contracts/`](contracts).
- **The built-in .NET generator** (`Microsoft.AspNetCore.OpenApi`, `AddOpenApi()` and `MapOpenApi()`) writes those documents at run time. It reads the controllers, routes, DTOs, `[ProducesResponseType]`, `[Tags]`, `[EndpointSummary]`, route names (which become the operationIds) and the XML comments. The transformers in `ApexPost.Api/Hosting/OpenApiDocuments.cs` add the title, description, version, contact, deprecation flags and the tracking number pattern.
- **Swagger UI** (`Swashbuckle.AspNetCore.SwaggerUi`) is only a web page that displays an OpenAPI document and lets you call the API with "Try it out". It generates nothing. Here it reads the two built-in documents and offers them in a dropdown as "v2" and "v1 (deprecated)". Full Swashbuckle generation is not added, so there is one generator and one source of truth.

The documents and Swagger UI are mapped only in Development, at `https://localhost:7180/openapi/v2.json` and `https://localhost:7180/swagger`. Hiding them elsewhere is not a security measure: the endpoints are protected the same way whether or not they are documented.

### Versions

`/api/v1/...` is the Part B contract, unchanged and deprecated. `/api/v2/...` nests the recipient, adds `latestScan` and returns the status as a name. [`VERSIONING.md`](VERSIONING.md) lists every change, whether it is breaking, and the v1 sunset plan.

### The generated client

`ApexPost.Client` is generated by NSwag from `contracts/v2.json`, using the settings in [`ApexPost.Client/nswag.json`](ApexPost.Client/nswag.json). After a contract change, regenerate it from the repository root:

```bash
dotnet tool restore
```

```bash
dotnet nswag run ApexPost.Client/nswag.json
```

Never edit `ApexPost.Client/Generated/` by hand. The JSON settings are in the partial class `ApexPostClient.cs`, and `ApexPostClientExtensions.cs` adds `FindShipmentAsync` (null on 404) and `Describe` for error messages.

`ApexPost.Client.Consumer` registers the client with `AddHttpClient<IApexPostClient, ApexPostClient>`, creates a shipment, fetches it, uploads two scans and handles a 404 through `ApexPostApiException<ProblemDetails>`. Start the API, then:

```bash
dotnet run --project ApexPost.Client.Consumer
```

It calls `https://localhost:7180`, so the development certificate must be trusted (`dotnet dev-certs https --trust`). The client never turns certificate checks off.

Screenshots of Swagger UI for both versions, the Authorize dialog, and the 201, 400, 401 and 409 responses are in [`docs/week4-partC`](docs/week4-partC).

## Week 4 Part D: security and the courier app

### Securing the API

The API needs a JWT bearer token for every shipment and scan route, with roles for writes, and the read-only partner route takes an `X-Api-Key` header instead. The design, the OAuth 2.0 flows and the HTTPS/HSTS reasoning are in [`SECURITY.md`](SECURITY.md). Before you run the API, set the two secrets. Neither is in source control:

```bash
dotnet user-secrets set "Jwt:SigningKey" "$(openssl rand -base64 32)" --project ApexPost.Api
```

```bash
dotnet user-secrets set "PartnerApiKeys:Keys:DemoPartner" "$(openssl rand -hex 24)" --project ApexPost.Api
```

PowerShell versions of the two commands above (there is no `openssl` or `$(...)` on a plain Windows shell). They use the cryptographic random number generator and work in both Windows PowerShell 5.1 and PowerShell 7:

```powershell
$key = New-Object byte[] 32; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($key)
dotnet user-secrets set "Jwt:SigningKey" ([Convert]::ToBase64String($key)) --project ApexPost.Api
```

```powershell
$partner = New-Object byte[] 24; [Security.Cryptography.RandomNumberGenerator]::Create().GetBytes($partner)
dotnet user-secrets set "PartnerApiKeys:Keys:DemoPartner" (($partner | ForEach-Object { $_.ToString('x2') }) -join '') --project ApexPost.Api
```

In Development only, and only because `appsettings.Development.json` sets `Jwt:AllowDevelopmentTokens`, `POST /dev/token` issues a test token to a caller on the same machine, for example `{"roles":["Courier"],"courierId":"CR-1001"}`. In Swagger UI, paste it into **Authorize**. [`ApexPost.Api/ApexPost.Api.http`](ApexPost.Api/ApexPost.Api.http) starts by requesting tokens, and ends with the 401, 403, invalid API key and valid token cases.

### The courier app

A 4½-minute demo video of login, offline scans, automatic sync, 401/403 and the circuit breaker is in [`docs/week4-partD/demo.mp4`](docs/week4-partD/demo.mp4), with a description in [`docs/week4-partD/README.md`](docs/week4-partD/README.md).

`ApexPost.Courier` is a .NET MAUI app with four screens: Login, New Scan, Pending Scans and Sync Status. Its logic is in `ApexPost.Courier.Core`, which needs no MAUI workload and is tested by `ApexPost.UnitTests` and `ApexPost.IntegrationTests`:

| Part | Where |
|---|---|
| Typed client `ApexApiClient`, registered with `AddHttpClient<ApexApiClient>()` | `ApexPost.Courier.Core/Api`, `ApexPost.Courier/MauiProgram.cs` |
| `AuthHeaderHandler` (bearer token from SecureStorage, sign-out on 401) | `ApexPost.Courier.Core/Auth` |
| Retry, circuit breaker and timeouts with logging | `ApexPost.Courier.Core/Resilience`, explained in [`RESILIENCE.md`](RESILIENCE.md) |
| Source-generated `ApexJsonContext` and shared JSON options | `ApexPost.Courier.Core/Api/ApiDtos.cs` |
| Batch sync of Pending scans (20 at a time) on reconnect, and the real uploader that replaces the Part A fake | `ApexPost.Courier.Core/Sync` |
| SecureStorage, Connectivity, pages and the `#if DEBUG` development certificate handler | `ApexPost.Courier` |

The app needs the MAUI workload, so it is in its own solution, `ApexPost.Mobile.slnx`:

```bash
dotnet workload install maui-android
```

```bash
dotnet build ApexPost.Courier -f net10.0-android -p:CourierPlatforms=net10.0-android
```

The API base URLs are in `ApexPost.Courier/appsettings.json`: `https://10.0.2.2:7180` on the Android emulator and `https://localhost:7180` on Windows and elsewhere. Start the API with the `https` profile first.

**Run the app and sign in.** With the API running, start the app on an emulator (`dotnet build ApexPost.Courier -f net10.0-android -p:CourierPlatforms=net10.0-android -t:Run`, or press Run in Visual Studio with the Android emulator selected). On the Login screen in a Debug build, enter a courier id such as `CR-1001` and tap **Get development token (Debug build)**: the app asks the API's Development-only `/dev/token` for a Courier token and keeps it in SecureStorage. Or paste a token from `POST /dev/token` or `dotnet user-jwts`. A Release build has no development sign-in and needs a token from a real identity provider. Then add scans on New Scan, turn on airplane mode to see them stay Pending, and turn it off to watch Sync Status upload them.

`CourierAppEndToEndTests` in `ApexPost.IntegrationTests` runs the app's sync service, client, handlers, resilience pipeline and Couchbase Lite store against the real API pipeline. It covers login, 25 scans saved offline, the automatic upload on reconnect, a resent scan stored only once, a refused scan marked Failed, and another courier's token refused.

## Week 5: testing strategy

The engineering lead asked for evidence that ApexPost is reliable and safe to change, not for the largest number of tests.

- [`TESTING-STRATEGY.md`](TESTING-STRATEGY.md) was written first. It has the risk map, the test pyramid, the choice of xUnit, a review of every existing test class (kept, modified, removed or replaced, and why), the data access strategy, what is not tested, the results, a reflection and viva notes.
- [`TDD-LOG.md`](TDD-LOG.md) records a new rule built test-first, in `RED:`, `GREEN:` and `REFACTOR:` commits: a scan recorded after its shipment was closed is rejected. The output of the test run at each step is in [`docs/week5/tdd/`](docs/week5/tdd/).
- **Branch:** the work was done on `week5-testing`. It was merged into `master`, this repository's main branch, through [pull request #27](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/27). The merge used a merge commit, not a squash, so `git log master` still shows `RED:` `2d72146`, `GREEN:` `24cbdb7` and `REFACTOR:` `b9aa7ba`.
- **Test names and layout:** every one of the 464 tests is named `Method_Scenario_ExpectedResult`, with one Act and one Assert section. [`tools/check-test-conventions.py`](tools/check-test-conventions.py) checks both rules: it reports 0 tests breaking them, against 179 before the review after the merge. [`docs/week5/test-renames.md`](docs/week5/test-renames.md) lists the names that review changed.
- [`COPILOT-LOG.md`](COPILOT-LOG.md) records two GitHub Copilot drafts (outbox unit tests, the access-control feature), what was kept, changed or rejected, and three deliberate breaks of production code that the reviewed tests caught.
- **Presentation material:** a [summary of the strategy with questions and answers (PDF)](<ApexPost Test Strategy — Presentation Summary & Q&A.pdf>), a picture of the [test strategy workflow](ApexPost-Test-Strategy-Workflow.png) and one of the [application flow and its testing](ApexPost-Application-Flow-and-Testing.png). Their figures are those at the end of Week 5.
- The new boundary tests found a real defect: tracking and phone numbers ending in a line break passed validation, because `$` in .NET also matches before a final line break. It is fixed, and the failing output is in [`docs/week5/trailing-newline-before-fix.txt`](docs/week5/trailing-newline-before-fix.txt).

## Week 6: security, quality, observability and the admin panel

Branch `week6-security-admin`. Reports:

| Report | Part |
|---|---|
| [`QUALITY-REPORT.md`](QUALITY-REPORT.md) | A1: SonarQube, coverage, the quality gate, complexity and code smell fixes |
| [`SECURITY-FINDINGS.md`](SECURITY-FINDINGS.md) | A2 and A3: SAST tools, every finding and its fix, the vulnerable demo branch, the Burp tests |
| [`DEBUGGING-LOG.md`](DEBUGGING-LOG.md) | A4: conditional breakpoint and tracepoint, diagnostic tools, memory dump analysis |
| [`OBSERVABILITY.md`](OBSERVABILITY.md) | A5: Serilog, what is never logged, OpenTelemetry, one request traced across the panel, the API and SQL |
| [`MOBILE-SECURITY.md`](MOBILE-SECURITY.md) | The courier app: token storage, encrypted offline fields, backups, transport |
| [`ADMIN-PANEL.md`](ADMIN-PANEL.md) | Part B: the admin panel's decisions, sign-in and token expiry, CRUD, error handling, tests |

Screenshots and command output are in [`docs/week6/`](docs/week6/): `admin/` (the panel), `observability/` (traces,
logs, metrics), `evidence/` (tool output for every finding and investigation), `coverage/` and `sonar/`.

Other branches: `week6-vuln-demo` (deliberately vulnerable SQL injection and XSS, then fixed; **never merged**) and
`week6-debug-repro` (a deliberate memory leak for the dump investigation, then fixed; **never merged**).

### Run the admin panel

The panel needs the API (Week 4 Part D above: database, `Jwt:SigningKey` and the seeded branches and staff). It has no
secret or connection string of its own; its only setting is where the API is (`ApexPostApi:BaseUrl`, default
`https://localhost:7180/`).

```bash
dotnet run --project ApexPost.Api --launch-profile https
```

```bash
dotnet run --project ApexPost.Admin --launch-profile https
```

Open `https://localhost:7190` and sign in with a seeded account from "Demo staff accounts": an **Administrator**
(`olive@apexpost.com`) can create, edit and delete shipments; an **Auditor** (`frank@apexpost.com`) can only read;
counter staff are refused. The panel signs in through the API's new `POST /api/v2/auth/token`, and the session ends with
the API token (30 minutes, `Jwt:AccessTokenMinutes`).

### Logs, traces and metrics

Every app writes structured logs to the console and to `logs/apexpost-<app>-<date>.json` (not committed). To see traces
and metrics, run the .NET Aspire dashboard on this machine, then start the apps with their `https` profiles, which export
to it:

```bash
docker run -d --name apexpost-aspire -p 127.0.0.1:18888:18888 -p 127.0.0.1:4317:18889 -e DASHBOARD__FRONTEND__AUTHMODE=Unsecured -e DASHBOARD__OTLP__AUTHMODE=Unsecured mcr.microsoft.com/dotnet/aspire-dashboard:9.5
```

Then open `http://localhost:18888`.

### Week 6 tools

| Command | What it does |
|---|---|
| `bash tools/week6/burp-tests.sh` | The 35 dynamic security tests against the three running apps; `BURP=1` sends them through Burp's proxy. It signs in with three fictional seed accounts and reads their passwords from `APEXPOST_AUDITOR_PASSWORD`, `APEXPOST_MANAGER_PASSWORD` and `APEXPOST_ADMIN_PASSWORD` (the values are in "Demo staff accounts" above); `HSTS=0` skips H6 |
| `bash tools/week6/sonar-local.sh <commit> <name>` | SonarQube's C# rules (SonarAnalyzer) on any commit, in a temporary worktree, with the same scope every time; writes `docs/week6/sonar/sonaranalyzer-<name>.txt` |
| `bash tools/week6/sonar-docker.sh <commit> <project-key> <version>` | SonarQube server analysis with coverage of any commit: clones it into a .NET 10 SDK container and runs the scanner, build and tests there (the scanner's Java engine cannot open its loopback socket on this machine). Reads the token from `SONAR_TOKEN_FILE` and masks it in all output. See QUALITY-REPORT.md, section 1 |
| `bash tools/week6/sonar.sh gate` | Creates the "ApexPost Week 6" quality gate (new-code coverage at least 90%) and the new-code definition on the server |
| `bash tools/week6/semgrep.sh <commit>` | Semgrep in Docker with the project rule `tools/week6/semgrep/apexpost-rules.yml` (raw HTML in Razor, CWE-79); exit code 1 when it finds something |
| `python3 tools/check-test-conventions.py` | Checks every test's name (`Method_Scenario_ExpectedResult`) and Arrange/Act/Assert markers; 0 of 600 break the rules (master before this branch: 15) |
| `node tools/week6/load-get-shipment.mjs 3000` | Load for the dump investigation (localhost only) |
| `node tools/week6/screenshots.mjs <plan.json>` | Headless Edge screenshots, used for `docs/week6/admin` and `docs/week6/observability` |
| `dotnet dotnet-dump`, `dotnet dotnet-counters`, `dotnet dotnet-trace` | Diagnostics, in the local tool manifest (`dotnet tool restore`) |

Tests after Week 6: **880 passed, 0 failed, 36 skipped** (`dotnet test ApexPost.slnx` on 15 December 2026, log in
[`docs/week6/evidence/test-run-week6.txt`](docs/week6/evidence/test-run-week6.txt); the skipped tests need SQL Server
through `APEXPOST_TEST_SQLSERVER`). SonarQube measures the coverage of the code Week 6 added or changed at above 90%, and
passes the quality gate; see QUALITY-REPORT.md for every figure.

### SDK and runtime

`global.json` builds the repository with the newest installed **.NET 10 SDK** (any 10.0.x feature band), so a .NET 11 SDK
on the same machine is not picked up by accident. The machine's .NET runtime must be **10.0.16 or later**: 10.0.0 to
10.0.15 are affected by CVE-2026-128145 and CVE-2026-136568 (SECURITY-FINDINGS.md, SEC-11). The package pins in the
repository do not change the installed runtime. The Week 6 test suite was rerun on SDK 10.0.405 and runtime 10.0.16:
880 passed, 36 skipped.

### AI usage (Week 6)

Week 6 was done with **Claude Code**, Anthropic's coding agent (model Claude Opus 5.5), working in this repository at the
student's request. It wrote the Week 6 code, tests, scripts and reports, ran the tools (build, tests, coverage, NuGet
audit, SonarAnalyzer, `dotnet-dump`, `dotnet-counters`, the dynamic security tests, headless Edge for the panel and
dashboard screenshots) and recorded their output. Every Week 6 commit says so in a `Co-Authored-By` trailer.

On 15 December 2026, at the student's request and with their permission to control Burp Suite on this machine, Claude
Code also ran the dynamic tests through Burp's proxy and used Repeater and Decoder for the screenshots in
`docs/week6/burp/` (localhost only), and wrote the follow-up fixes from the Week 6 review.

Also on 15 December 2026, at the student's request, Claude Code started a new SonarQube Community Build server in a
local Docker container, created the quality gate, analysed the Week 5 baseline, the Week 6 code and the vulnerable demo
on it, added tests until new-code coverage passed 90%, reviewed the remaining issues on the server (each with a reason
in a comment), ran Semgrep and took the screenshots in `docs/week6/sonar/`. The server's admin password and the analysis
token were kept in files in the user profile, never in the repository or in any log. The Visual Studio debugger steps
in DEBUGGING-LOG.md (breakpoint conditions, tracepoints) need typing in Visual Studio, which Claude Code is not allowed to
do on this machine, so those screenshots are taken by the student.

## Weeks 7 and 8: the branch app (.NET MAUI)

`ApexPost.Branch` is the counter staff's app for **Android and Windows**: sign in, dashboard, shipments, details with scan
history, new, edit and delete, and settings. It is one MAUI project that references only `ApexPost.Client` and uses
ApexPost API v2 for everything. [`MAUI-DESIGN.md`](MAUI-DESIGN.md) explains the design, the layouts, MVVM, navigation, the
screen-to-endpoint table and what the API does not support. The screenshots are in [`docs/week7-8`](docs/week7-8/README.md).

### 1. Start the API

The database and secrets are the ones from "Requirements and run" above. Start the API for the platform you will run:

| App on | API address in the app | Start the API with |
|---|---|---|
| Windows | `https://localhost:7180` | `dotnet run --project ApexPost.Api --launch-profile https` |
| Android emulator | `http://10.0.2.2:5180` | the two commands below |

For the emulator, in PowerShell:

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"
```

```powershell
dotnet run --project ApexPost.Api --no-launch-profile --urls http://localhost:5180
```

`10.0.2.2` is how the emulator reaches the computer it runs on. The emulator does not trust the ASP.NET Core development
certificate, so it uses plain HTTP, **in Development only**. The `https` profile also listens on port 5180, but it answers
every HTTP request with a redirect to HTTPS, which the emulator cannot follow. That is why the API runs with HTTP alone
here.

**Both apps at the same time** need two instances of the API, in two terminals, on the same database. The `https` profile
takes both ports, so for this start the Windows one with its HTTPS port only (and the same environment variable):

```powershell
dotnet run --project ApexPost.Api --no-launch-profile --urls https://localhost:7180
```

Both addresses are in one place, [`ApexPost.Branch/Services/ApiEnvironment.cs`](ApexPost.Branch/Services/ApiEnvironment.cs).
Settings in the app shows the one in use. If Windows does not trust the development certificate yet, run
`dotnet dev-certs https --trust` once.

### 2. Run the app

It needs the .NET MAUI workload for the .NET 10 SDK, installed as an administrator:

```powershell
dotnet workload install maui-android maui-windows
```

If the computer also has MAUI projects for .NET 11, check them afterwards: on the author's machine the installation
removed the MAUI packs that Visual Studio had installed for SDK 11.

On Windows:

```powershell
dotnet run --project ApexPost.Branch -f net10.0-windows10.0.19041.0
```

On a running Android emulator:

```powershell
dotnet build ApexPost.Branch -f net10.0-android -t:Run
```

In Visual Studio, set `ApexPost.Branch` as the start-up project and choose **Windows Machine** or the emulator in the run
menu. If the build stops with `NETSDK1147` ("the following workloads must be installed"), the installed workload does not
match the SDK: run the install command above again, as an administrator.

Sign in with the **Administrator** account from "Demo staff accounts" to change shipments, or the **Auditor** account to
see the API refuse a change (403). The API gives no token to the clerk and manager accounts, and the app shows its reason.
The first sign-in after starting the API also wakes the database. If the app says it cannot reach the server, press
**Retry**.

**Without the API:** build with `-p:SampleData=true`. `MauiProgram.cs` then registers `InMemoryShipmentDataService` instead of the
live one; no page or ViewModel changes. See "On a phone that cannot reach the API" under Week 9.

### Building the solution with and without MAUI

`ApexPost.Branch` is in `ApexPost.slnx`, so building that solution now needs the MAUI workload. `ApexPost.Backend.slnf` is
the same solution without the app, for a computer or build server that has no workload. The test commands in this README
use it. `ApexPost.Mobile.slnx` holds the two MAUI apps alone.

### Tools used (Weeks 7 and 8)

The assignment names .NET MAUI, the Android emulator and Windows. Everything else that was used is listed here too.

| Tool | Used for | In the repository? |
|---|---|---|
| Claude Code (model Claude Opus 5.6) | See "AI usage" below | Commits carry a `Co-Authored-By` trailer |
| .NET SDK 11.0.101 | Building the app while it was written and for the screenshots, because Visual Studio 18.12 had installed the MAUI packs for this SDK only and SDK 10 stopped with `NETSDK1147`. The build was started from a folder outside the repository, so `global.json` did not apply. The app targets .NET 10 | No |
| .NET SDK 10.0.405, with the `maui-android` and `maui-windows` workloads installed after the review (with `--skip-manifest-update`, which keeps the workload versions already there) | The API, the test suite and, since that install, the app: both platforms were built from a fresh clone with the commands above | `global.json` |
| Android SDK: emulator 35.5.10 with a Pixel 7, Android 16 image; `adb`; `uiautomator` | Running the app, tapping through the flows and taking the Android screenshots | Screenshots only |
| Windows PowerShell 5.1 with UI Automation and `PrintWindow` | Clicking through the flows on Windows and taking the screenshots of the app's own window | Screenshots only |
| Node.js 24, Git Bash, curl | Small scripts: test data through the API, driving the emulator, reaching the sign-in limit | No |
| The API's own `POST /dev/token` (Development only) | A courier token to add scans to the sample shipments, because couriers cannot sign in with a staff account | Already there (Week 4) |
| SQL Server LocalDB | The API's database | Already there |
| `AutomationId` on the controls | A fixed name for a field or button, so the scripts above can find it to fill in forms, press buttons and take the screenshots. The person using the app never sees it | Yes, in the XAML |
| Mermaid | The diagrams in `MAUI-DESIGN.md`, drawn by GitHub | Yes |
| Open Sans | The app's font, from the .NET MAUI project template | Yes |

In Weeks 7 and 8 the app's only NuGet package was `Microsoft.Maui.Controls`: no MVVM toolkit, no DI container, no control library.

The existing test suite was rerun with the app in the solution (`dotnet test ApexPost.Backend.slnf`, 22 December 2026):
**880 passed, 0 failed, 36 skipped**, the same as after Week 6. The skipped tests need `APEXPOST_TEST_SQLSERVER`.

### AI usage (Weeks 7 and 8)

Weeks 7 and 8 were done with **Claude Code**, Anthropic's coding agent (model Claude Opus 5.6), working in this repository
at the student's request.

- **What for:** it wrote the app (XAML, ViewModels, services, handler customisations, the SVG icons), `MAUI-DESIGN.md`, this
  section and the screenshot index. It built the app, ran every flow on Windows and on the Android emulator against the
  live API, took the screenshots and ran the test suite.
- **What was changed after its first version:** running the app showed mistakes, which were then fixed. A Windows hover
  colour that crashed the app at start-up became a focus ring; the request timeout went from 15 to 30 seconds, because the
  first sign-in on a cold database took longer; a duplicate tracking number is now marked at its field; forms stay above
  the Android keyboard; the status bar icons and the Windows title are readable in both themes.
- **What was changed after a review:** the merged work was evaluated against the brief; that evaluation was also prepared with
  Claude. Claude Code then fixed its findings on the branch `week7-8-review-fixes`: a dashboard card no longer keeps an old
  search, paging keeps the submitted search, a branch code can be typed, an error in any command becomes a message, the
  Android status bar follows the theme, columns follow the window's width, and the documents say what was missing or wrong.
  With the student's approval it also installed the MAUI workload for the .NET 10 SDK and ran the commands above on a fresh
  clone. That showed two more mistakes, now corrected: the command for Windows did not build the app, and the project did not
  fix its MAUI version.
- **What was changed after a second review:** it was prepared with Claude too, and found two loading faults and a gap in
  `docs/GIT-HISTORY.md`. Claude Code fixed them on the branch `week7-8-loading-fixes`: a dashboard card tapped while the list
  still loads now gets its own list, and the branch codes are asked for again after a failed load, also when a typed code has
  been saved since. A small test program, not in the repository, ran the old and the new ViewModels against a simulated slow
  and failing service: the old ones showed both faults, the new ones neither.
- **What the student did:** gave the tool the brief, with the rule that every tool used must be declared; decided when the
  work was pushed; opened and merged pull requests #34 and #35; had the merged work evaluated twice, and decided that the
  findings were to be fixed.
- **What it did not do:** no back-end code was changed, and no real data, password or token is in the repository or the
  screenshots.

## Week 9: the Branch Operations Toolkit

The branch app gets the work at the counter: scan to find, counter intake with photo and location, a dispatch bag, labels, CSV
import, the nearest branch and an end-of-day report. [`WEEK9-DESIGN.md`](WEEK9-DESIGN.md) explains the routes, the use cases,
permissions, themes and what the API does not support. The screenshots are in [`docs/week9`](docs/week9/README.md).

Start the API and the app as in "Weeks 7 and 8" above. The features are on the dashboard under **Counter tools**, **Scan** is in the
bottom bar, and **Receive at counter** and **Label** are on a shipment's page.

### Camera and location on an Android device

1. On the phone, switch on *Developer options* and *USB debugging*, and connect it by USB to the computer that runs the API.
2. Start the API for Android (HTTP on port 5180, see above), and let the phone reach it through the cable:

```powershell
adb reverse tcp:5180 tcp:5180
```

3. Install and start the app:

```powershell
dotnet build ApexPost.Branch -f net10.0-android -t:Run
```

`adb` is in the `platform-tools` folder of the Android SDK. The app asks for the camera and the location when a feature first needs them.

### On a phone that cannot reach the API

The camera, the location and the bag can also be tried without a cable and without a server. This builds an app file (APK) with the
fictional shipments of Week 7, `APX-20000001` to `APX-20000024`, and any email and password sign in:

```powershell
dotnet build ApexPost.Branch -c Release -f net10.0-android -r android-arm64 -p:SampleData=true -p:AndroidPackageFormat=apk -p:AndroidEnableProfiledAot=false
```

The file is `ApexPost.Branch\bin\Release\net10.0-android\android-arm64\com.apexpost.example.branch-Signed.apk`. Copy it to the
phone and open it there. This build is called **ApexPost Sample**, and Settings says "Sample data (no API)". What is created in it is
gone when the app closes, but intake records and photos stay on the phone.

### Camera and location on the Android emulator

- **Camera:** in the virtual device's settings, set the back camera to *VirtualScene*. It shows a room with a picture on the wall.
  Start the emulator with a picture of a label, which the app itself makes with *Save as picture* on a Windows computer:

```powershell
emulator -avd <name of the device> -virtualscene-poster wall=C:\path\to\label.png
```

  Then hold Alt and use the mouse and W, A, S, D to walk to the wall.
- **Location:** the emulator has a made-up position. Set it under *Extended controls → Location*, or with longitude and latitude:

```powershell
adb emu geo fix 73.8567 18.5204
```

- **Memory:** the camera needs more than the usual 2 GB. `-memory 4096` made the emulator usable here.
- **The API address** is `http://10.0.2.2:5180` there, and `adb reverse` is not needed.

### What works on Windows

| Feature | On Windows |
|---|---|
| Scan | No live scanning. Type the number, or open a picture of a label |
| Intake photo | No camera. Choose a photo file |
| Location, nearest branch | Work through the location service of Windows, when it is on |
| Vibration, torch | Not there. The colour flash and the sign say the same |
| Dispatch bag, label, CSV import, report, themes | The same as on Android |

### A file to import

[`samples/shipments.csv`](samples/shipments.csv) has 14 rows. The app finds six invalid, each for another reason, and sends eight.
On a fresh database with the demo shipments the API creates six of them and refuses two: `APX-10000001` exists (409), and branch
`B999` does not (400). A second import finds all numbers taken.

With **Stop at the first error** switched on, the import ends at line 5, the existing number, with three shipments created. Press
*Import* again to go on after that line.

### Saving an intake photo

An intake photo stays in the app's own folder, which no other app can open. To get a copy, open the shipment, choose the **Intake**
tab and press **Save photo**. Save the intake first: a photo without a saved intake is deleted when the app starts again.

### Tests (Week 9)

The rules of the bag, the CSV file, the import, the photo's metadata, the permissions and the report are in `ApexPost.Branch.Core`, a
plain library. Its tests need neither the MAUI workload nor a device, and they run with the back end's tests:

```powershell
dotnet test ApexPost.UnitTests --filter "FullyQualifiedName~BranchApp"
```

### Packages (Week 9)

These are the only packages besides MAUI itself, and all three are allowed by the assignment:

| Package | Version | For |
|---|---|---|
| `CommunityToolkit.Mvvm` | 8.4.2 | Observable properties and commands |
| `CommunityToolkit.Maui` | 16.0.0 | `EventToCommandBehavior`, converters, `FileSaver` |
| `ZXing.Net.Maui.Controls` | 0.10.4 | Reading and encoding QR codes and Code 128 |

### Tools used (Week 9)

| Tool | Used for | In the repository? |
|---|---|---|
| Claude Code (model Claude Opus 5.6) | See "AI usage" below | Commits carry a `Co-Authored-By` trailer |
| .NET SDK 10.0.405 with the `maui-android` and `maui-windows` workloads | Building the app | `global.json` |
| Android SDK: emulator 35.5.10 with a Pixel 7, Android 16 image; `adb`; `uiautomator` | Running the app, tapping through the flows, a made-up position, and pictures of labels on the wall of the virtual camera's room | Screenshots only |
| The emulator's gRPC interface, on this computer only | Placing the virtual camera, and taking the Android screenshots and the pictures of the recording | Screenshots and recording only |
| `Windows.Media.Editing`, a part of Windows, from a small .NET program | Joining the pictures of the recording into one MP4 file | The recording only |
| Windows PowerShell 5.1 with UI Automation, `PrintWindow` and `System.Drawing` | Clicking through the flows on Windows, screenshots of the app's own window, and drawing the test labels | Screenshots only |
| Node.js 24, Git Bash, curl | Small scripts for the steps above | No |
| ZXing.Net 0.16, which comes with `ZXing.Net.Maui.Controls` | Encoding the test labels | No |
| SQL Server LocalDB | The API's database | Already there |

### AI usage (Week 9)

Week 9 was done with **Claude Code**, Anthropic's coding agent (model Claude Opus 5.6), working in this repository at the student's
request.

- **What for:** it wrote the code of the app (routes, ViewModels, converters, behaviors, themes, the seven use cases and their
  permissions) and its unit tests, `samples/shipments.csv`, the branch list, `WEEK9-DESIGN.md`, this section and the index of screenshots. It built the
  app, ran the use cases on Windows and on the Android emulator against the live API, took those screenshots, made
  `docs/week9/recording-emulator.mp4` and ran the test suite.
- **`DECISIONS.md`:** Claude Code wrote it too, made its choices and took its measurements, on Windows and on the emulator. The brief does
  not allow AI for this file; the student says that the trainer has since allowed it, and asked for this note to be here and not in
  the file itself. The values the app uses (photos of at most 1600
  pixels with JPEG quality 80, 20 seconds for the location, 20 parcels in a bag, 200 rows in a file, 30 days for intake records)
  are Claude Code's as well.
- **What it did not make:** the signed handwritten summary, and evidence from a real phone. Both are missing.
- **What was changed after its first version:** the tests showed mistakes, which were then fixed. The camera did not start after it
  was allowed in Android's settings. A message at the top of a scrolled form could not be seen. A refused label that stayed in view
  was counted again and again. After some minutes the app no longer followed the device's theme. The dark theme left dark circles on
  a light device. The QR code had fine white lines on Android, and a fourth item did not fit the bottom bar.
- **What was changed after the review of 28 December 2026:** the student gave the tool the review, and it fixed the points in the code:
  Cancel during a call, the start time and limit of the bag, the CSV checks that were less strict than the API's, the switch on the
  import page, a wrong label at intake, small photos that grew, a permission question that was closed, sizes typed in the pages, and
  the missing tests. [`docs/GIT-HISTORY.md`](docs/GIT-HISTORY.md) lists the commits.
- **What the student did:** gave the tool the brief, with its rules for AI. Claude Code pushes only after the student agrees, and the
  student opens and merges the pull requests.
- **What was not tested by it:** a real phone. The emulator has a camera picture, a made-up position and no vibration.

## Solution layout

- `ApexPost.Domain`: entities, rules, events, enums, value objects. It references nothing.
- `ApexPost.Application`: repository, unit-of-work and query contracts, DTOs, use cases, pricing.
- `ApexPost.Infrastructure`: EF Core DbContext, configurations, migrations, repositories, query services, simulated courier service, cache, notifications.
- `ApexPost.Web`: MVC controllers/views, authentication, middleware, filters, composition root.
- `ApexPost.Courier.Offline`: Week 4 Part A, the courier's offline store (see "Week 4 Part A" above). It does not reference any Week 3 project.
- `ApexPost.Courier.Offline.Harness`: the console test harness for it.
- `ApexPost.Tracking`: Week 4 Part B, the shipment and scan domain and `ShipmentService`. It references the Week 3 Application project for `IBranchRepository`.
- `ApexPost.Tracking.Infrastructure`: `TrackingDbContext`, its migrations and the EF store.
- `ApexPost.Api`: the Web API.
- `ApexPost.Client`: the NSwag-generated v2 client, with its hand-written partial class and extensions.
- `ApexPost.Client.Consumer`: the console program that uses it.
- `ApexPost.Admin`: Week 6 Part B, the Blazor admin panel. It references only `ApexPost.Client` and `ApexPost.Observability`.
- `ApexPost.Observability`: Week 6, the Serilog and OpenTelemetry set-up and the log masking shared by the API, the web app and the admin panel.
- `ApexPost.Courier.Core`: Week 4 Part D, the courier app's logic: typed API client, handlers, resilience, JSON, sync and view models.
- `ApexPost.Courier`: the .NET MAUI courier app (in `ApexPost.Mobile.slnx`, because it needs the MAUI workload).
- `ApexPost.Branch`: Weeks 7 to 9, the .NET MAUI branch app for Android and Windows. It references only `ApexPost.Branch.Core` and `ApexPost.Client`.
- `ApexPost.Branch.Core`: Week 9, what the branch app decides without a screen or a device: the bag, the CSV file and its import, tracking numbers and the report.
- `ApexPost.UnitTests`, `ApexPost.IntegrationTests`, `ApexPost.Specs`: the Week 5 test suites, by level (see "Tests" above and `TESTING-STRATEGY.md`).
- `ApexPost.Testing`: test doubles and factories shared by the three test projects. It holds no tests.

See `DESIGN.md` for the architecture and ER diagrams, middleware sequence, filters, ADRs and security decisions, and `PERFORMANCE.md` for index evidence.
