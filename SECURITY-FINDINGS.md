# Security findings (Week 6, A2 and A3)

This file records the static and dynamic security review of ApexPost for Week 6: what was scanned, with which tool,
what was found, and what happened to each finding. The scope is the API, the counter web app, the Application, Domain
and Infrastructure layers, the courier client code (`Courier.Core`, `Courier.Offline` and the MAUI app) and the new admin
panel. Every test ran on this machine against `localhost` only, with fictional data.

Branch: `week6-security-admin`. The deliberately vulnerable demo is on `week6-vuln-demo` and is never merged.

## 1. Tools

| Tool | What it checked | How it ran |
|---|---|---|
| NuGet audit and `dotnet list package --vulnerable --include-transitive` | Known advisories in direct and transitive packages | Every restore (warnings are errors, so a vulnerable package fails the build), plus the command for the report. Output: `docs/week6/evidence/sast-*.txt` |
| .NET analyzers: the compiler, the .NET SDK analyzers and the EF Core analyzer (EF1002, SQL injection in raw SQL) | Code patterns, on every build | `dotnet build`, warnings as errors (`Directory.Build.props`) |
| SonarAnalyzer.CSharp 10.38 (the rules SonarQube runs for C#, including its security hotspot rules) | Security hotspots, bugs and code smells | Run locally with `-p:SonarLocal=true`; findings in `docs/week6/sonar/sonaranalyzer-*.txt` |
| SonarQube Community Build 26.12 (server, local Docker container `apexpost-sonar-w6`) | The same rules with coverage, issue and hotspot review and the quality gate | `tools/week6/sonar-docker.sh` (scanner in a .NET SDK container) and `tools/week6/sonar.sh gate`. Results and screenshots: QUALITY-REPORT.md, `docs/week6/sonar/` |
| Semgrep 1.188 (Docker image `semgrep/semgrep`), with the project rule `tools/week6/semgrep/apexpost-rules.yml` | Raw HTML output in Razor: `(MarkupString)`, `new MarkupString(...)`, `Html.Raw(...)` (CWE-79), which neither the .NET analyzers nor SonarQube's C# rules check | `tools/week6/semgrep.sh <commit>`. Output: `docs/week6/evidence/semgrep-*.txt` |
| Git history search | Secrets ever committed, in all 134 commits | `git log --all -p -G '<pattern>'` for JWTs, keys, passwords and connection strings |
| `tools/week6/burp-tests.sh`, through Burp Suite Community or direct | Authentication, authorization, injection, headers and cookies of the running apps | Section 5 |

## 2. Findings

Severity is the rating I gave it for this system, not a tool's default.

| ID | Tool | Category | File and line | Severity | Status | Fix commit | Reasoning |
|---|---|---|---|---|---|---|---|
| SEC-01 | NuGet audit, `dotnet list package --vulnerable` | Vulnerable dependency | `ApexPost.Api/ApexPost.Api.csproj` (transitive, from `Microsoft.IdentityModel.Tokens` 8.19.2) | High | Fixed | `955f423` | `Microsoft.Bcl.Cryptography` 10.0.2 is affected by CVE-2026-128145 (GHSA-jhxf-6qff-p2jg, .NET denial of service, published 10 Dec 2026). `master` no longer restored because warnings are errors. A direct reference pins 10.0.16 for every project that references the API. `DependencySecurityTests` fails if any resolved version is below 10.0.16. |
| SEC-07 | NuGet audit | Vulnerable dependency (test only) | `ApexPost.UnitTests/ApexPost.UnitTests.csproj` (transitive, from bUnit) | High in a test host | Fixed | `36aa5a1` | bUnit pulls `Microsoft.Extensions.Validation` 10.0.13, affected by CVE-2026-136568 (GHSA-rqwp-67g9-2w53). Pinned to 10.0.16 and added to `DependencySecurityTests`. |
| SEC-11 | Runtime check (`dotnet --list-runtimes`) | Vulnerable runtime | This machine: Microsoft.NETCore.App and Microsoft.AspNetCore.App 10.0.13 | High | Fixed on this machine (14 Dec) | `global.json` | Both advisories above are fixed in the .NET runtime too, from 10.0.16. A package pin fixes what the app ships; a framework-dependent app still runs on the installed runtime. Runtime 10.0.16 arrived with a Visual Studio update on 14 Dec, and SDK 10.0.405 (which carries it) was installed with winget at the owner's request; 10.0.13 is gone. A .NET 10 app runs on the highest installed 10.0 patch, so the apps and tests now run on 10.0.16 (two full runs, 803 passed). The October 10.0.12 runtime is still installed but no longer used; uninstalling it is the owner's choice. `global.json` keeps the repository on a .NET 10 SDK (10.0.405 here) now that a .NET 11 SDK is installed too. Evidence: `docs/week6/evidence/sec11-runtime-update.txt`. Production hosts must run 10.0.16 or later. |
| SEC-02 | Code review of `Program.cs` | Insecure storage (token in browser storage) | `ApexPost.Api/Program.cs` (Swagger UI, Development only) | Low | Fixed | `a26c001` | `EnablePersistAuthorization()` kept the bearer token in `localStorage`, where any script on the origin can read it and it survives the browser session. Removed; `Week6SecurityTests.SwaggerUi_Development_DoesNotPersistTheTokenInBrowserStorage`. |
| SEC-03 | Code review, confirmed by reading the database file | Insecure storage (personal data in plain text) | `ApexPost.Courier.Offline/Storage/ScanDocumentMapper.cs` | Medium | Fixed | `4335e8e` | Couchbase Lite Community Edition cannot encrypt the file, so signature names and courier notes were stored in plain text on the device (`docs/week6/evidence/sec03-baseline-plaintext-on-disk.txt`). Now AES-256-GCM per value, bound to the document id and field, with the key in MAUI SecureStorage. `FieldEncryptionTests` reads the closed database files byte by byte. Details in MOBILE-SECURITY.md. |
| SEC-04 | Dynamic test Z1 (section 5) | Broken access control (IDOR) | `ApexPost.Api/Controllers/ShipmentScansController.cs`, `List` | Medium | Fixed | `a26c001` | Any courier could read the signature name and notes of every other courier's scans by changing the tracking number. They are now `null` unless the caller is Admin or recorded the scan (`Security/ScanPrivacy.cs`). The rest of the history stays visible, because couriers hand parcels over to each other. `Week6SecurityTests` (four tests fail on Week 5 code). |
| SEC-05 | Dynamic tests H1 to H3 and I3 | Security misconfiguration (headers) | `ApexPost.Api/Program.cs` | Low | Fixed | `a26c001` | The API sent no `X-Content-Type-Options`, `X-Frame-Options`, `Referrer-Policy` or `Content-Security-Policy`, and shipment responses with personal data had no `Cache-Control`. `Security/SecurityHeaders.cs` adds them to every response, error responses included. |
| SEC-06 | Git history and README review | Hardcoded credentials (well-known seed passwords) | `ApexPost.Web/Configuration/DatabaseSeedingHostedService.cs` | Medium | Fixed | `b68ea56` | The seed creates 20 fictional staff accounts, Administrators included, whose password pattern is published in README.md and the Postman collection. The only guard was `Database:SeedOnStartup`, so one wrong setting would have put well-known credentials into a real database. Seeding now also requires the Development environment. `DatabaseSeedingTests`. |
| SEC-08 | Git history search | Hardcoded secret in history | `ApexPost.Web/appsettings.json` in `3065b8e` (25 Oct 2026) | Low | Fixed before Week 6; no rotation needed (tested) | `3d55179` (Week 2) | `"DemoPassword": "Password123!"` was committed once as a shared demo login and removed four commits later, when per-staff PBKDF2 hashes replaced it. Nothing reads that setting any more, so there is nothing left to rotate: the value is not a password of any account, which `WebWorkflowIntegrationTests.SeedStaff_ValueLeakedInHistory_OpensNoAccount` checks against all 20 seeded staff hashes with the real PBKDF2 hasher. It stays in history, which is acceptable for a removed demo value that opens nothing. |
| SEC-09 | Git history search | Hardcoded key in history (test only) | `ApexPost.Testing/Api/ApiFactory.cs` in `c548a98` | Informational | Fixed before Week 6 | `2c363a6` (Week 5) | The API tests once derived their signing key from a constant string. Week 5 replaced it with random bytes per run. The key only ever signed tokens inside the in-memory test host, and no real API used it. |
| SEC-10 | SonarAnalyzer S6444 (security hotspot) | Denial of service (regex) | `ApexPost.Courier.Offline.Harness/HarnessApp.cs:141` | Low | Fixed | `946b8d8` | The harness matched typed input with a regular expression without a timeout. Now 100 ms. |
| SEC-12 | SonarAnalyzer S2245 (security hotspot) | Weak randomness | `ApexPost.Infrastructure/Persistence/DatabaseSeeder.cs:55`, `ApexPostApplicationServices.cs` (retry jitter) | — | Reviewed: safe | — | `Random` builds fictional seed data (seeded on purpose, so every install gets the same report totals) and spreads checkout retries by a few milliseconds. Neither is a secret, a token or an id an attacker could guess to gain anything. Tokens use the JWT library, and keys use `RandomNumberGenerator`. |
| SEC-13 | SonarAnalyzer S2068 (on the SonarQube server: a Vulnerability, security rating C on new code) | Hardcoded credential | `ApexPost.Testing/Api/FakeStaff.cs` | Low | Fixed | `f80ef4d` | A made-up password for in-memory test accounts, never a real or seed password. It was first recorded as a false positive, but the server counted it against the gate, and a fixed password string in the repository is a habit to avoid, so the fake password is now generated for each test run (`Test-<guid>-Aa1!`). The sign-in tests read it from `FakeStaff.Password`. |
| SEC-14 | Design review | Session (token revocation) | API and admin panel | Low | Accepted risk | — | A JWT cannot be revoked. Signing out of the admin panel deletes its cookie, but a copied token would work until it expires, so staff tokens last 30 minutes (`Jwt:AccessTokenMinutes`) and admin panel cookies end with the token. A real identity provider with refresh tokens would replace this. |
| SEC-15 | Design review | Brute force | `POST /api/v2/auth/token` | Low | Accepted risk | — | Sign-in is limited to 10 attempts a minute per caller address. Every admin panel user reaches the API from the panel's server, so the limit is shared by all of them. That is acceptable for a small back office and is the safer side to err on. |
| DEMO-01 | EF Core analyzer EF1002; SonarQube S2077 | SQL injection (deliberate demo) | `EfShipmentStore.cs` on `week6-vuln-demo` | High | Fixed on the demo branch, never merged | `ad11fb4` then `f789ed5` | Section 4. |
| DEMO-02 | Semgrep rule `apexpost-razor-raw-html`; bUnit test | Stored XSS (deliberate demo) | `ShipmentDetails.razor` on `week6-vuln-demo` | High | Fixed on the demo branch, never merged | `ad11fb4` then `f789ed5` | Section 4. |

## 3. The four categories

### SQL injection: no real instance

- All API, web app and repository queries are LINQ, which EF Core sends with parameters. The only free-text filter
  that reaches SQL is the shipment list's `city`. `InjectionTests` sends `x' OR '1'='1`, `x' OR 1=1 --` and a `UNION`
  payload through the real EF Core store on SQLite: they match nothing, and an ordinary city still filters.
- The three stored procedures are called with `Database.SqlQuery<T>($"EXEC dbo.usp_AdjustStock @BranchCode = {branch}, ...")`
  (`Repositories.cs:168`, `QueryServices.cs:177` and `:192`). An interpolated string passed to `SqlQuery` is a
  `FormattableString`, and EF Core turns every hole into a `DbParameter`. The procedures use only their parameters.
- `SqlScripts.cs` runs SQL text embedded in the assembly at build time, never text from a request.
- The one dynamic SQL statement in the repository is `sql/performance/05_w2_estimate_investigation.sql`, a Week 3 DBA
  investigation script, not application code. It builds `UPDATE STATISTICS` with `QUOTENAME` around a statistic name
  taken from a fixed list.
- Tracking numbers in routes must match `^APX-\d{8}$` (dynamic test I2 gets 404 for `APX-60000001' OR 1=1--`).
- The courier app's SQL++ queries (Couchbase Lite) use `$parameters` (`ScanQueries.cs`).

Because there was no real instance, DEMO-01 shows one on the demo branch.

### XSS: no real instance

- Razor (web app) and Blazor (admin panel) HTML-encode everything written with `@`. A search for `Html.Raw`,
  `MarkupString` and `HtmlString` in `.cs`, `.cshtml` and `.razor` files finds only two comments: the one in
  `ProblemAlert.razor` that says never to use it, and the XSS test's description.
- The web app reflects `returnUrl` into its login form; dynamic test W1 sends `"><script>alert(1)</script>` and the
  page holds it only encoded.
- The API returns JSON or `application/problem+json`, now with `X-Content-Type-Options: nosniff` (SEC-05), so a browser
  never sniffs a body as HTML.
- The admin panel shows recipient names and courier notes, which are untrusted. `AdminComponentTests` puts `<script>`
  in a name and `<img src=x onerror=...>` in notes: both render as text. `ProblemAlert`, which shows API error text,
  has its own test. As a second line, the panel's CSP allows scripts and styles only from itself, with no
  `'unsafe-inline'`, so even an injected inline handler would not run.

Because there was no real instance, DEMO-02 shows one on the demo branch.

### Insecure storage: real instances SEC-02 and SEC-03, fixed

- Tokens: the courier app keeps its token in MAUI SecureStorage (Week 4). The admin panel keeps the API token only
  inside its encrypted, HttpOnly, Secure, SameSite=Strict `__Host-` cookie, never in browser storage or script.
  Swagger UI no longer persists the token (SEC-02).
- Personal data on the device: signature names and notes are now encrypted (SEC-03). Android backup is off (Week 4).
- Logs: nothing secret or personal is written; OBSERVABILITY.md shows the masking and the tests that prove it.
- Local databases on servers: SQL Server holds personal data by design. It is protected by the least-privilege login
  (Week 3), not by this review.

### Hardcoded secrets: history checked, SEC-06, SEC-08 and SEC-09

- `appsettings*.json` hold no secret: `Jwt:SigningKey`, `PartnerApiKeys:Keys` and `Integration:ApiKey` are empty, and
  the real values live in user secrets. The admin panel has no secret at all: it signs in with the user's own
  password and keeps only the token it gets back.
- The Git history search covered all 134 commits for JWTs (`eyJ...`), keys, passwords, connection strings and
  `X-Api-Key` values. It found SEC-08 and SEC-09, both removed before Week 6 and neither a live secret, and no JWT.
- Real secrets are generated per machine: `tools/week6/burp-tests.sh` and the README read them from user secrets and
  never print them. The script's sign-in passwords come from environment variables, not from the script.

## 4. Vulnerability demo branch (`week6-vuln-demo`)

The brief asks for a labelled demo for any category without a real instance. `week6-vuln-demo` branches from
`826dfe9` and has two commits. `VULN-DEMO.md` at its root says what is wrong and not to merge it.

| | DEMO-01: SQL injection | DEMO-02: stored XSS |
|---|---|---|
| Vulnerable code (`ad11fb4`) | `db.Shipments.FromSqlRaw($"SELECT * FROM {table} WHERE City = '{city}'")` in `EfShipmentStore.ListAsync` | `@((MarkupString)(scan.Notes?.Replace("\n", "<br>")))` in `ShipmentDetails.razor`, "to keep line breaks" |
| Caught by (static) | The EF Core analyzer: `error EF1002: Method 'FromSqlRaw' inserts interpolated strings directly into the SQL...`. The build fails, because warnings are errors (`demo-01-build-ef1002.txt`). The SonarQube server, analysing `ad11fb4` as project `apexpost-vuln-demo`, reports it twice on `EfShipmentStore.cs:29`: its own rule **S2077** "Use a parameterized query instead of string formatting" (Security) and the imported EF1002 (`docs/week6/sonar/07-vuln-demo-sql-injection-caught.png`) | **Semgrep**, with the project rule `apexpost-razor-raw-html`: 1 finding, `ShipmentDetails.razor:116`, exit code 1 on `ad11fb4` (`semgrep-demo-vulnerable.txt`); 0 findings, exit code 0, on the fix `f789ed5` and on `master` (`semgrep-demo-fixed.txt`, `semgrep-master.txt`). Neither the .NET analyzers nor SonarQube's C# rules flag `MarkupString`, which is why the Semgrep rule was written |
| Caught by (tests) | All three `InjectionTests` payloads fail on `ad11fb4`: they return every shipment (`demo-tests-vulnerable.txt`; the SonarQube container's run of the same commit shows the same 3 failures) | The bUnit test `ShipmentDetails_ScriptInRecipientNameAndScanNotes_IsShownAsText` fails on `ad11fb4`: the `img` element is in the page |
| Shown to be exploitable | Built with warnings allowed: all three `InjectionTests` payloads returned every shipment (`demo-tests-vulnerable.txt`) | The test renders a courier note `Left at door<img src=x onerror=alert(document.domain)>` and finds the `img` element |
| Fix (`f789ed5`) | Back to the LINQ `Where`, which EF Core sends as a parameter | Back to `@(scan.Notes ?? "—")`, which Blazor encodes |
| Retest | Build passes with warnings as errors; 4 of 4 `InjectionTests` pass (`demo-tests-fixed.txt`) | The bUnit test passes |

The demo was analysed on the SonarQube server as a separate project, so the vulnerable code never enters the main
project's history:

```bash
SONAR_TOKEN_FILE="$USERPROFILE/.apexpost-sonar-w6/user-token" bash tools/week6/sonar-docker.sh ad11fb4 apexpost-vuln-demo demo
```

The Semgrep check runs on any commit in a container (no install):

```bash
bash tools/week6/semgrep.sh ad11fb4
```

## 5. Burp testing (A3)

**Status:** run through Burp Suite Community 2026.12.2 on 15 December 2026, 35 of 35 passed
(`docs/week6/evidence/security-tests-burp.md`), with the screenshots below. On 14 December the same requests had only
been sent directly (`security-tests-direct.md`), and against the Week 5 API to find the problems
(`security-tests-week5-api.md`).

### Method

All three apps ran on this machine (API `https://localhost:7180`, web app `https://localhost:7125`, admin panel
`https://localhost:7190`, LocalDB, fictional seed data). Every test request is in `tools/week6/burp-tests.sh`, so the
whole set can be repeated exactly:

```bash
BURP=1 bash tools/week6/burp-tests.sh
```

With `BURP=1` every request goes through Burp Suite Community's proxy (`127.0.0.1:8080`, Burp's CA trusted), so they
appear in **Proxy > HTTP history**. Without it they go direct. The script records request, expected result and actual
result in `docs/week6/evidence/security-tests-*.md`. It contains no password: the three fictional staff accounts it
signs in with are read from `APEXPOST_AUDITOR_PASSWORD`, `APEXPOST_MANAGER_PASSWORD` and `APEXPOST_ADMIN_PASSWORD`
(README.md, Week 6), and the JWT signing key, the partner key and the connection string from user secrets. Nothing secret
is printed. The script builds the tampered and unsigned tokens itself, the way Decoder does by hand.

H6 checks HSTS where it is switched on. HSTS is off in Development, and ASP.NET Core never sends it to `localhost`, so H4
can only show it absent. The script starts the same API build in Production on `https://localhost:7181` and requests it
as `api.apexpost.example`, which curl's `--resolve` maps to 127.0.0.1, then stops it. Nothing leaves the machine. Burp
would resolve that name itself, so H6 goes direct; the other 34 requests went through Burp.

How each Burp tool was used on 15 December (screenshots below):

- **Proxy > HTTP history**: all 34 proxied requests, with the response headers for H1 to H5, W2 and P1, and the
  `Set-Cookie` flags for W3 and P2.
- **Repeater**: Z1 (the scan history read with courier CR-2002's token, sent again), A3 (the `DELETE` with the tampered
  token, sent again) and I1 (the SQL injection payload in the `city` filter, sent again).
- **Decoder**: a courier token's payload decoded from Base64 (`"role":"Courier"`), and the same claims with
  `"role":"Admin"` encoded again. That is the A3 tampering; the old signature no longer matches, so the API answers 401.

The expired token in A2 is correctly signed with the local development key (read from user secrets) and has an `exp`
one hour in the past, so it tests expiry, not the signature.

### Results

The requests ran against the untouched Week 5 API (the `apx-baseline` worktree of `master`) to find the problems, and
against this branch to retest the fixes: direct on 14 December, through Burp on 15 December, with the same results.

| ID | Category | Request | Expected | Week 5 API | Week 6 (retest) |
|---|---|---|---|---|---|
| A1 | Authentication | `GET /api/v2/shipments` without a token | 401, `WWW-Authenticate: Bearer` | 401 | 401 |
| A2 | Authentication | Correctly signed token that expired an hour ago | 401, detail says expired | 401 | 401 |
| A3 | Authentication | Courier token edited to `"role":"Admin"`, signature kept, `DELETE` | 401 | 401 | 401 |
| A4 | Authentication | Unsigned token (`alg: none`) claiming Admin | 401 | 401 | 401 |
| A5 | Authentication | Partner route without `X-Api-Key` | 401 | 401 | 401 |
| A6 | Authentication | Partner route with a wrong key | 401 | 401 | 401 |
| A7 | Authentication | Partner route with the right key | 200, no recipient name | 200, none | 200, none |
| A8 | Authentication | Partner route with a bearer token instead of the key | 401 | 401 | 401 |
| Z1 | IDOR | Courier CR-2002 reads the scan history of a shipment CR-1001 scanned | Other courier's notes hidden | **Notes visible (SEC-04)** | Hidden |
| Z2 | IDOR | Courier CR-1001 reads the same history | Own notes visible | Visible | Visible |
| Z3 | IDOR | CR-2002 uploads a scan under `courierId` CR-1001 | 403 | 403 | 403 |
| Z4 | Role escalation | Courier token `DELETE /api/v2/shipments/{id}` | 403 | 403 | 403 |
| Z5 | Role escalation | Auditor token (staff sign-in) `PUT` shipment | 403 | n/a (no sign-in in Week 5) | 403 |
| Z6 | Role escalation | `/dev/token` with a spoofed `X-Forwarded-For` | Still only for the developer's own machine | 200 (loopback) | 200 (loopback) |
| I1 | SQL injection | `?city=x' OR '1'='1` | 200, `totalCount` 0 | 0 | 0 |
| I2 | SQL injection | `APX-60000001' OR 1=1--` in the route | 404 | 404 | 404 |
| I3 | XSS | Shipment with recipient name `<script>alert(1)</script>` | Stored as data, JSON with `nosniff` | **No `nosniff` (SEC-05)** | `nosniff` |
| I4 | XSS | 404 error content type | `application/problem+json` | Yes | Yes |
| H1 | Headers | API `X-Content-Type-Options` | `nosniff` | **Missing (SEC-05)** | `nosniff` |
| H2 | Headers | API `Content-Security-Policy` | `default-src 'none'; frame-ancestors 'none'...` | **Missing (SEC-05)** | Present |
| H3 | Headers | API `Cache-Control` on personal data | `no-store` | **Missing (SEC-05)** | `no-store` |
| H4 | Headers | API `Strict-Transport-Security` in Development | Absent by design (HSTS outside Development; `SecurityTests`) | Absent | Absent |
| H5 | Headers | API over plain HTTP | 307 to HTTPS | 307 | 307 |
| H6 | Headers | API in Production, requested as `api.apexpost.example` | `Strict-Transport-Security` with `max-age` | not run (added on 15 Dec) | `max-age=2592000` |
| W1 | XSS | Web `/Account/Login?returnUrl="><script>alert(1)</script>` | Encoded | Encoded | Encoded |
| W2 | Headers | Web CSP | `script-src 'self'` | Present | Present |
| W3 | Cookies | Web sign-in cookie | HttpOnly, Secure, SameSite=Strict | All three | All three |
| W4 | IDOR | Branch B001 manager opens `/Reports?branchCode=B002` | 403 | 403 | 403 |
| W5 | IDOR | Same manager, own branch | 200 | 200 | 200 |
| W6 | Role escalation | Branch manager opens `/Products` (Administrator only) | 403 | 403 | 403 |
| W7 | CSRF | Web `POST /Account/Logout` without an antiforgery token | 400 | 400 | 400 |
| P1 | Headers | Admin panel CSP without `'unsafe-inline'` | `script-src 'self'` | Present | Present |
| P2 | Cookies | Admin panel sign-in cookie | `__Host-`, HttpOnly, Secure, SameSite=Strict | n/a (no sign-in in Week 5) | All |
| P3 | Open redirect | Admin sign-in with `ReturnUrl=https://evil.example` | Home, not evil.example | Home | Home |
| P4 | CSRF | Admin `POST /logout` without an antiforgery token | 400 | 400 | 400 |

Week 5 API: 27 passed and 7 failed, of which 5 were real findings (SEC-04, SEC-05) and 2 were features the Week 5 API
did not have (`security-tests-week5-api.md`). Week 6: 34 of 34 passed direct (`security-tests-direct.md`, 14 Dec), and
35 of 35 through Burp with H6 (`security-tests-burp.md`, 15 Dec). A dynamic test
for the admin panel also found a bug: a refused `POST /logout` without a token threw instead of answering 400, because
the status page re-executed the request (DEBUGGING-LOG.md, investigation 4). P4 is that retest.

### Screenshots

Taken in Burp on 15 December 2026, after `BURP=1 bash tools/week6/burp-tests.sh`, in `docs/week6/burp/`:

| File | What it shows |
|---|---|
| [`01-proxy-history.png`](docs/week6/burp/01-proxy-history.png) | Proxy > HTTP history: the requests to the API (7180), the web app (7125) and the admin panel (7190) |
| [`02-repeater-idor-z1.png`](docs/week6/burp/02-repeater-idor-z1.png) | Repeater, Z1: courier CR-2002 reads a CR-1001 scan; `notes` and `recipientSignatureName` are `null`. The response also shows H1 to H3 (`nosniff`, the API's CSP, `Cache-Control: no-store`) |
| [`03-decoder-jwt-payload-decoded.png`](docs/week6/burp/03-decoder-jwt-payload-decoded.png) | Decoder: a courier token's payload decoded, `"role":"Courier"` |
| [`04-decoder-role-admin-encoded.png`](docs/week6/burp/04-decoder-role-admin-encoded.png) | Decoder: the same claims with `"role":"Admin"`, encoded again (A3) |
| [`05-repeater-tampered-jwt-401.png`](docs/week6/burp/05-repeater-tampered-jwt-401.png) | Repeater, A3: the `DELETE` with the tampered token refused, 401 with `error="invalid_token"` |
| [`06-repeater-sqli-city.png`](docs/week6/burp/06-repeater-sqli-city.png) | Repeater, I1: `city=x' OR '1'='1` returns `totalCount` 0 |
| [`07-admin-signin-cookie-and-redirect.png`](docs/week6/burp/07-admin-signin-cookie-and-redirect.png) | The admin sign-in response: `__Host-ApexPostAdmin` with `secure; samesite=strict; httponly` (P2), `Location: https://localhost:7190/` instead of evil.example (P3), the CSP without `unsafe-inline` (P1) |

The tokens and the cookie in these screenshots belong to this machine's development key and data protection keys,
were issued for fictional accounts, and expired 30 minutes after the run.

Rule followed: every test request went to `localhost`, and the script has no other target. No external or third-party
site was tested.
