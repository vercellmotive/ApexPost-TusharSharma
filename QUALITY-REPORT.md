# Quality report (Week 6, A1)

## Status

| Part | State |
|---|---|
| SonarQube Community 26.11 in Docker (`week6-sonarqube`, `http://localhost:9000`) | Running |
| Analysis scripts (`tools/week6/sonar.sh`: quality gate, Week 5 baseline, Week 6 after, vulnerable demo, report) | Written |
| Coverage from the Week 5 suite in OpenCover format | Done: section 4 |
| SonarQube's C# rules run on the code (SonarAnalyzer.CSharp 10.38, the analyzer SonarQube uses), on the Week 5 baseline, before the fixes and after, with the same scope each time | Done: `tools/week6/sonar-local.sh`, sections 2, 5 and 7 |
| Fixes: three cognitive complexity refactors, code smells, hotspots | Done: section 6 |
| **Server analysis: dashboards, gate result, duplications, debt ratio, screenshots** | **Not run for this submission.** The owner decided on 15 Dec 2026 not to create a SonarQube user token, which the server needs for an analysis. The server and the scripts are ready (section 7); the numbers below come from the same C# rules run locally |

Nothing in this report is estimated: every number comes from a tool's output committed under `docs/week6/`. Measures that
only the SonarQube server computes (quality gate status, duplications, technical debt and debt ratio) are marked "not
measured" instead of being guessed.

## 1. Set-up

- **Server:** SonarQube Community Build 26.11, Docker image `sonarqube:community`, volumes for data and extensions, port
  9000 on this machine.
- **Scanner:** `dotnet-sonarscanner` 12.1 (begin, build, test, end). It downloads its own Java runtime from the server.
- **Scope:** `ApexPost.slnx`: the API, the counter web app, the admin panel, Application, Domain, Infrastructure,
  Tracking, the courier Core and Offline libraries, the observability library and the tests. The MAUI app is in
  `ApexPost.Mobile.slnx` and needs mobile workloads, so it is not part of the analysis.
- **Exclusions**, and why: EF Core `Migrations` and the NSwag client in `Generated/` are generated code; `wwwroot/lib`
  is Bootstrap; `docs`, `contracts` and `sql` are not C#. Test projects and the demo console apps are excluded from
  coverage (they are the tests, not the code under test) but still analysed with Sonar's test rules.
- **Coverage:** coverlet's collector in OpenCover format, `--collect:"XPlat Code Coverage;Format=opencover"`, imported
  with `sonar.cs.opencover.reportsPaths=TestResults/**/coverage.opencover.xml`.
- **New code:** "previous version". The baseline is analysed as version `week5-baseline` and the Week 6 code as `week6`,
  so new code is everything Week 6 changed.

## 2. Baseline (before any fix)

The baseline is the Week 5 code exactly as submitted: `master` at `0e8ef31`, checked out as a worktree in
`../apx-baseline`. Its restore fails NuGet audit (SEC-01, a December 2026 advisory), so that one build treats NU1903
as a warning.

| Measure | Week 5 baseline |
|---|---|
| Issues found by SonarQube's C# rules (`sonar-local.sh`, `docs/week6/sonar/sonaranalyzer-week5-baseline.txt`) | **100 in application code, 27 in test code** |
| Of which: cognitive complexity above 15 (S3776, Critical in "Sonar way") | **3** in application code (`DatabaseSeeder.BuildHistory` 30, `ScanSyncService.RunAsync` 24, `TransactionService.CheckoutAsync` 19) |
| Of which: security hotspot rules | S2245 (pseudo-random numbers) 1, S6444 (regular expression without a timeout) 1 |
| Line coverage | **78.1%** (`docs/week5/coverage/Summary.txt`, the same coverlet collector) |
| Branch coverage | **67.6%** |
| Quality gate status, duplications, technical debt and debt ratio | not measured: these come only from the SonarQube server (Status) |
| Tests | 655 passed, 36 skipped (SQL Server tests need `APEXPOST_TEST_SQLSERVER`); but see SEC-01: `master` no longer restores |

## 3. Quality gate: "ApexPost Week 6"

`bash tools/week6/sonar.sh gate` creates it, selects it for the project and sets the new-code definition. Every
condition is on **new code**, so the gate judges what Week 6 changed and does not fail for weeks 1 to 5:

| Condition | Threshold | Why this one |
|---|---|---|
| Coverage on new code | at least 70% | The brief's example, and achievable: the existing suite is at 78%. Lower would let untested code in; 100% would push tests that assert nothing |
| New Blocker and High (Critical) issues | 0 | The brief's rule. These are the issues most likely to be real defects |
| Security hotspots reviewed on new code | 100% | A hotspot is code a human must look at. Reviewing it, safe or not, is the minimum |
| Duplicated lines on new code | at most 3% | Copy-paste spreads bugs; 3% is Sonar's default |
| Reliability, security and maintainability rating on new code | A | No new bug, vulnerability or debt above Sonar's A threshold |

The script creates both the Multi-Quality-Rule metrics (`new_software_quality_blocker_issues`,
`new_software_quality_high_issues`) and the Standard Experience ones (`new_blocker_violations`, `new_critical_violations`);
SonarQube accepts the ones its mode uses and the script reports any it skips.

## 4. Coverage after Week 6

From `docs/week6/coverage/Summary.txt` (coverlet OpenCover, ReportGenerator, the same filters as Week 5):

| Measure | Week 5 | Week 6 |
|---|---|---|
| Line coverage | 78.1% | **80.0%** (8 505 of 10 623 lines) |
| Branch coverage | 67.6% | **69.8%** (2 532 of 3 625) |
| Tests | 655 passed, 36 skipped | **820 passed, 36 skipped** on 15 Dec 2026 (`docs/week6/evidence/test-run-week6.txt`); 803 passed in three full runs in a row on 14 Dec, before the B3 follow-up tests |

New code, which the gate's 70% condition applies to:

| Assembly or class (new in Week 6) | Line coverage |
|---|---|
| `ApexPost.Admin` (the admin panel) | 88.2% |
| `ApexPost.Observability` | 82.6% |
| `AuthController`, `AccessTokenIssuer`, `ScanPrivacy`, `SecurityHeaders` (API) | 100% each |
| `AesGcmFieldProtector` (courier offline store) | 89.7% |

## 5. What SonarQube's rules found

SonarAnalyzer.CSharp is the package of rules SonarQube runs for C#. `tools/week6/sonar-local.sh <commit> <name>` checks a
commit out in a temporary worktree, adds the analyzer there only, and builds every project in `ApexPost.slnx` with S3776
(cognitive complexity) and S1541 (cyclomatic complexity) switched on, because the package leaves them off by default while
SonarQube's "Sonar way" profile has S3776 on. The scope, rules, SDK and analyzer version are the same for every commit, and
application code and test code (`ApexPost.*Tests`, `ApexPost.Testing`, `ApexPost.Specs`) are counted separately, so the
numbers can be compared. An earlier version of this report compared a run without test code to a run with it; those two
files were replaced by these runs:

```bash
bash tools/week6/sonar-local.sh master week5-baseline
bash tools/week6/sonar-local.sh 946b8d8~1 before-a1-fixes
bash tools/week6/sonar-local.sh HEAD after-a1-fixes
```

Results: `docs/week6/sonar/sonaranalyzer-{week5-baseline,before-a1-fixes,after-a1-fixes}.txt`.

Most frequent rules in application code: S6966 (await the async version; mostly `Console.WriteLine` in the demo console
apps), S6967 (ModelState.IsValid in MVC actions), S6964 (value-type properties in posted models), S3928 (parameter name
in an argument exception), S3358 (nested ternary), S6667 (log the exception in a catch). Security hotspots: S2245
(pseudo-random numbers) and S6444 (regular expression without a timeout).

## 6. Fixes

### Cognitive complexity (S3776, Critical in Sonar way): three methods, all below 15 now

| Method | Before | After | What changed | How behaviour was kept |
|---|---|---|---|---|
| `ScanSyncService.RunAsync` (`ApexPost.Courier.Core/Sync`) | 24 | below 15 | The outcome of each scan moved to `ApplyAccepted`; the counts into a `RunTally`; the two nested loops became one over `Chunk(...).SelectMany(GroupBy(...))` | The Week 4 and 5 sync tests (unit, integration and end-to-end) pass unchanged |
| `TransactionService.CheckoutAsync` (`ApexPost.Application/Services`) | 19 | below 15 | The basket rules moved to `ValidateBasket` and `ValidateMoneyOrder`; the retry loop gained a stop condition (S1994) | The checkout, money order and concurrency tests pass unchanged |
| `DatabaseSeeder.BuildHistory` (`ApexPost.Infrastructure/Persistence`) | 30 | below 15 | One method per kind of line (`RetailLines`, `ShippingLine`, `MoneyOrderLines`), `ReversalStatus` (was a nested ternary, S3358) and `HistoricalSale` | The history comes from a fixed random seed, so the order of random calls matters. `BuildHistory_FixedInputs_GivesTheSameHistoryAsBeforeTheRefactor` was written **first** and pins a SHA-256 of the generated history; it passes before and after |

The rerun (`docs/week6/sonar/sonaranalyzer-after-a1-fixes.txt`) reports no S3776 in application code. The one left is in a
test (`DocumentModelTests`), which SonarQube's test rules do not include. It was there in the Week 5 baseline too.

### Code smells

| Rule | Where | Fix |
|---|---|---|
| S3358 nested ternary | `ObservabilityRegistration` (request log level), `ReportsController.Index`, `DatabaseSeeder` | Small methods with early returns: `RequestLevel`, `ReportBranch`, `ReversalStatus` |
| S1994 loop condition never tested | `TransactionService.CheckoutAsync` | `for (attempt = 1; attempt <= MaximumSaleAttempts; ...)` with an explicit unreachable throw |
| S9422 use `System.Threading.Lock` | `CourierDatabase._gate` | `Lock` instead of `object` |
| S1118 class with only static members needs a non-public constructor | `Program` in the API, web app and admin panel | `protected Program()`; it stays non-static for `WebApplicationFactory<Program>` |
| S6966 await the async version | `app.Run()` in the three apps | `await app.RunAsync()` |

### Security hotspots

| Rule | Where | Review |
|---|---|---|
| S6444 regex without a timeout | `HarnessApp.cs:141` | Fixed: 100 ms timeout (SEC-10) |
| S2245 pseudo-random generator | `DatabaseSeeder` and the checkout retry jitter | Safe: fictional seed data that must be reproducible, and a few milliseconds of retry spread. No secret or token comes from `Random` (SEC-12) |

### Critical and Blocker issues

S3776 is the only Critical rule the analyzer reported in application code, and all three are fixed. The server was not run
(Status), so this rests on the analyzer's rules, which are the rules the server applies to C#.

### Rules not fixed, and why

No rule was switched off and no suppression attribute or `NOSONAR` comment was added. If the server analysis is run later,
the false positives below should be marked "False positive" or "Accepted" in SonarQube with the same reasons.

| Rule | Where | Reason |
|---|---|---|
| S6967 `ModelState.IsValid` not checked | Web MVC actions | False positive: the web app validates every action globally (`ValidationActionFilter`, `[RedisplayOnInvalid]`), so an invalid model never reaches the action |
| S6964 under-posting of value types | Web view models (11 properties) | Not changed this week, and not yet reviewed one by one. An omitted non-nullable value posts as its default (0, false) instead of failing validation; each of the 11 needs a check that its default is safe or that it is `[Required]` on a nullable type. Listed for a later week |
| S6667 exception not logged in a catch | `AdminApi`, `AdminSignIn` | Deliberate: these catches handle expected API answers (400, 401, 409...). Logging the exception would write the API's response body into the log; the kind, status and title are logged instead |
| S1144 unused private setter | `Shipment.Id` | False positive: EF Core sets the key through it |
| S2068 hard-coded password | `ApexPost.Testing/Api/FakeStaff.cs` | False positive: a made-up password for in-memory test accounts (SEC-13) |
| S1075 hard-coded URI | `ApiVersions` (the sunset policy link), `OpenApiDocuments` (contact URL), `ApiPageBase` (the leading `/` of a return URL) | Published, fixed addresses and a path separator, not configuration |
| S6966 `Console.WriteLine` instead of `WriteLineAsync` | The consumer demo and the courier harness | Console programs where synchronous console output is fine |

## 7. After (Week 6)

### Before and after, measured

SonarQube's C# rules (SonarAnalyzer.CSharp 10.38) with the same scope, rules and SDK on each commit (section 5). "Before
the fixes" is the Week 6 branch just before the A1 commit `946b8d8`: it already holds the new Week 6 code (admin panel,
observability), so the issues those added are counted before they are fixed.

| Measure | Week 5 baseline `0e8ef31` | Week 6 before the A1 fixes `b1d6594` | Week 6 after `34ef238` |
|---|---|---|---|
| Issues in application code | 100 | 111 | **94** |
| Issues in test code | 27 | 29 | 29 |
| S3776 cognitive complexity above 15 (Critical) | 3 | 3 | **0** |
| S1541 cyclomatic complexity above 10 | 15 | 16 | 14 |
| S3358 nested ternary | 2 | 4 | **1** |
| S1118 static-only class without a protected constructor | 2 | 3 | **0** |
| S1994 loop condition never tested | 1 | 1 | **0** |
| S9422 use `System.Threading.Lock` | 1 | 1 | **0** |
| S6966 synchronous call where an async one exists | 21 | 22 | 19 |
| Security hotspots: S6444 regex without a timeout | 1 | 1 | **0** |
| Security hotspots: S2245 pseudo-random numbers (reviewed safe, SEC-12) | 1 | 1 | 1 |
| Security hotspots: S2068 password in code (test fake, false positive SEC-13) | 0 | 1 (test code) | 1 (test code) |
| Line coverage (coverlet) | 78.1% | n/a | **80.0%** |
| Branch coverage (coverlet) | 67.6% | n/a | **69.8%** |
| Quality gate status, duplications, technical debt and debt ratio | not measured | not measured | not measured (server not run) |

The 29 test-code issues are the same 27 as in Week 5 plus S2068 in the Week 6 test fake and S1118 on a test `Program`.
S6667 rose from 2 to 4 with the admin panel's two deliberate catches (section 6, "Rules not fixed").

### Running the server analysis later

The server (`week6-sonarqube`, SonarQube Community 26.11) and the scripts are ready. With a user token from
My Account > Security:

```bash
powershell -NoProfile -ExecutionPolicy Bypass -File .\tools\week6\save-sonar-token.ps1
```

```bash
bash tools/week6/sonar.sh gate
```

```bash
bash tools/week6/sonar.sh baseline
```

```bash
bash tools/week6/sonar.sh after
```

```bash
bash tools/week6/sonar.sh report
```

`gate` creates the quality gate in section 3; `baseline` and `after` analyse `0e8ef31` and the current commit with coverage;
`report` prints the gate status, bugs, vulnerabilities, hotspots, code smells, coverage, duplications and debt ratio of
both. The dashboard screenshots (`docs/week6/sonar/01-baseline-overview.png` to `06-vuln-demo-hotspot.png`) can only be
taken after that, so `docs/week6/sonar/` holds the analyzer output files instead.
