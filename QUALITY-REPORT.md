# Quality report (Week 6, A1)

## Status

| Part | State |
|---|---|
| SonarQube Community Build 26.12 server, in a local Docker container (`apexpost-sonar-w6`, `http://localhost:9010`) | **Run**: Week 5 baseline, every Week 6 commit, and the vulnerable demo as a separate project |
| Quality gate "ApexPost Week 6", new-code coverage at least 90% | **Passed** on the final commit `69bb287`: new-code coverage 91.4% (section 3) |
| Coverage imported from the test suite (OpenCover) | Done: 81.6% overall, 91.4% on new code (section 4) |
| Duplications and technical debt (server) | Duplication 0.4% overall, 0.0% on new code; debt 0 min, debt ratio 0.0% (section 7) |
| Dashboard screenshots | `docs/week6/sonar/01` to `07` (section 8) |
| Fixes: complexity refactors, code smells, hotspots, then every server finding | Done: sections 6 and 7. Overall Security, Reliability and Maintainability are all **A**; 0 bugs, 0 vulnerabilities, 0 hotspots |
| SonarQube's C# rules run locally on the same commits (SonarAnalyzer.CSharp 10.38) | Done earlier: `tools/week6/sonar-local.sh`, section 5. Kept as a second, server-free check |

Nothing in this report is estimated: every number comes from the server's API or from a tool's output committed under
`docs/week6/`.

## 1. Set-up

- **Server:** SonarQube Community Build 26.12 (`sonarqube:community`), a new container started for this report on
  15 December 2026, bound to `127.0.0.1:9010` only, on its own Docker network `apexpost-sonar-net`. The admin
  password was changed on first start; it and the analysis token are kept in files in the user profile
  (`%USERPROFILE%\.apexpost-sonar-w6\`), never in the repository. The project is readable without signing in on this
  local server only, so the screenshots could be taken headlessly.
- **Scanner:** `dotnet-sonarscanner` 12.1 (begin, build, test, end), run by `tools/week6/sonar-docker.sh` inside the
  `mcr.microsoft.com/dotnet/sdk:10.0` container. It clones the commit to analyse from the local repository (read-only
  mount), so the working tree is never touched, and masks the token in everything it prints. It runs in a container
  because the scanner's Java engine could not open its loopback socket on this Windows machine.
- **Scope:** `ApexPost.slnx`: the API, the counter web app, the admin panel, Application, Domain, Infrastructure,
  Tracking, the courier Core and Offline libraries, the observability library and the tests. The MAUI app is in
  `ApexPost.Mobile.slnx` and needs mobile workloads, so it is not part of the analysis.
- **Exclusions**, and why: EF Core `Migrations` and the NSwag client in `Generated/` are generated code; `wwwroot/lib`
  is Bootstrap; `docs`, `contracts`, `sql` and PDFs are not code. Test projects and the demo console apps are
  excluded from coverage (they are the tests, not the code under test) but still analysed with Sonar's test rules.
- **Coverage:** coverlet's collector in OpenCover format, `--collect:"XPlat Code Coverage;Format=opencover"`, imported
  with `sonar.cs.opencover.reportsPaths`. All 880 tests run in every analysis (36 SQL Server tests are skipped).
- **New code:** "previous version". The baseline `0e8ef31` is analysed as version `week5-baseline`, dated to its own
  commit (17 November 2026) with `sonar.projectDate`; every Week 6 analysis is version `week6`. SonarQube decides what
  is new from each line's git blame date against that baseline, so new code is exactly the lines Week 6 added or changed
  (1 525 lines to cover).

```bash
bash tools/week6/sonar.sh gate
SONAR_PROJECT_DATE=2026-11-17 bash tools/week6/sonar-docker.sh 0e8ef31 apexpost week5-baseline
bash tools/week6/sonar-docker.sh HEAD apexpost week6
```

(`SONAR_HOST` and `SONAR_TOKEN_FILE` point the scripts at the server and the token file.)

## 2. Baseline (before any fix)

The baseline is the Week 5 code exactly as submitted, `0e8ef31`, analysed on the server with the same scanner, scope and
exclusions as the Week 6 code. Its restore fails NuGet audit (SEC-01, a December 2026 advisory), so analysis builds
run with the audit off; the Week 6 code restores with the audit on.

| Measure | Week 5 baseline |
|---|---|
| Quality gate | Passed (the gate judges new code only, and the baseline is the first analysis) |
| Overall ratings: Security, Reliability, Maintainability | **D, D, A** |
| Issues (SonarQube server) | 109: 18 with a security impact, 49 with a reliability impact, 74 with a maintainability impact (an issue can have more than one) |
| Vulnerabilities (Standard Experience) | 2 |
| Security hotspots | 0 open |
| Coverage, line coverage, branch coverage (server) | **79.0%, 81.7%, 69.3%** |
| Duplicated lines | 0.5% (4 blocks) |
| Technical debt | 260 min, debt ratio 0.1% |
| Lines of code | 12 205 |
| Cognitive complexity above 15 (S3776, Critical) | **3** in application code (`DatabaseSeeder.BuildHistory` 30, `ScanSyncService.RunAsync` 24, `TransactionService.CheckoutAsync` 19), from `sonar-local.sh` |
| Tests | 655 passed, 36 skipped |

## 3. Quality gate: "ApexPost Week 6"

`bash tools/week6/sonar.sh gate` creates it, selects it for the project and sets the new-code definition
(`docs/week6/sonar/03-quality-gate-definition.png`). Every condition is on **new code**, so the gate judges what Week 6
changed and does not fail for weeks 1 to 5. The final commit passes every condition
(`docs/week6/sonar/01-after-new-code-gate-passed.png`):

| Condition | Threshold | Result on `69bb287` | Why this one |
|---|---|---|---|
| Coverage on new code | at least **90%** | **91.4%** (96 of 1 525 lines not covered) | Week 6 code is new and written with its tests, so it can meet a high bar; the whole code base (81.6%) is held to the Week 5 level by not getting worse. 100% would push tests that assert nothing |
| New Blocker and High issues | 0 | 0 and 0 | The brief's rule. These are the issues most likely to be real defects |
| Security hotspots reviewed on new code | 100% | no hotspots in new code | A hotspot is code a human must look at. Reviewing it, safe or not, is the minimum |
| Duplicated lines on new code | at most 3% | 0.0% | Copy-paste spreads bugs; 3% is Sonar's default |
| Reliability, security and maintainability rating on new code | A | A, A, A | No new bug, vulnerability or debt above Sonar's A threshold |

The gate failed on the first Week 6 analysis (`ce44097`): new-code coverage was 88.3% and the security rating C, from
the hard-coded test password (S2068, SEC-13). Tests for the admin list and pager, the log masking, the telemetry set-up,
the request log levels, the correlation ids and the login and error pages, and a password generated per test run, made
it pass (`f80ef4d`). The gate was then kept green through the fixes in section 7.

The default "Sonar way" gate also fails on any new issue. That condition was removed from this gate, because the 11
new-code issues left are all Info level (section 7) and are not defects.

## 4. Coverage after Week 6

From the SonarQube server, which imports the coverage of all 880 tests:

| Measure | Week 5 baseline `0e8ef31` | Week 6 `69bb287` |
|---|---|---|
| Coverage (lines and branches) | 79.0% | **81.6%** |
| Line coverage | 81.7% | **83.9%** |
| Branch coverage | 69.3% | **74.3%** |
| Coverage on new code | — | **91.4%** (gate: at least 90%) |
| Tests | 655 passed, 36 skipped | **880 passed, 36 skipped** (`docs/week6/evidence/test-run-week6.txt`) |

`docs/week6/sonar/05-new-code-coverage-by-file.png` lists new-code coverage per file. ReportGenerator's figures for
the same suite (`docs/week6/coverage/Summary.txt`, before the follow-up tests) were 80.0% line and 69.8% branch; the server
counts lines slightly differently (it also covers Razor files), so the two are not mixed in one table.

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

S3776 is the only Critical rule the local analyzer reported in application code, and all three are fixed. On the server,
the High-impact issues left after that were S6967 (false positives, below); the final analysis has 0 Blocker, 0 High,
0 Medium and 0 Low open issues.

### Every server finding, reviewed

After the A1 fixes the server still reported issues that the local rules had listed as "not fixed". Each one was looked
at again; most were fixed, and the rest were marked on the server with the reason in a comment
(`docs/week6/sonar/06-reviewed-issues-with-reasons.png`). No rule was switched off and no `NOSONAR` was added.

| Rule | Where | Outcome |
|---|---|---|
| S2068 hard-coded password (Vulnerability) | `ApexPost.Testing/Api/FakeStaff.cs` | **Fixed** (`f80ef4d`): the test password is generated per run (SEC-13) |
| S6964 value-type input under-posting (11) | Web view models | **6 fixed** (`e79e356`, `69bb287`): `QuantityDelta`, `ReasonCode`, staff `Role` and the three `DocumentType` inputs are nullable and required, so an omitted field is refused instead of becoming 0, the first reason, the first role or Passport. Tests: `PostStockAdjust_FieldOmitted_Returns400...`, `RequiredWhenVerifyingAttributeTests`. **5 accepted**: bools bound from a checkbox or hidden flag, where "omitted means false" is how HTML forms work |
| S6966 synchronous call where an async one exists (19) | Consumer demo, courier harness | **Fixed** (`e79e356`): they await `WriteLineAsync` |
| python:S8786 super-linear regex | `tools/check-test-conventions.py` | **Fixed** (`e79e356`): the method pattern cannot backtrack; the checker's output on all tests is unchanged |
| S6967 `ModelState.IsValid` not checked (15) | Web MVC actions | **False positive**: the global `ValidationActionFilter` checks it before every action. Now proved by `ValidationActionFilterTests` and `MvcOptions_EveryController_RunsTheValidationFilter` |
| S6932 raw request data | `IntegrationController.ParcelStatus` | **Accepted**: `Request.Query` is read only to tell a blank tracking id (400) from a missing one (the documented demo default) |
| S2245 pseudo-random generator (Vulnerability) | `DatabaseSeeder` | **False positive**: fictional seed data with a fixed seed (SEC-12); nothing secret comes from it |
| S6667 exception not logged in a catch | `AdminApi`, `AdminSignIn` | Deliberate: the catches handle expected API answers; logging the exception would log the API's response body |
| S1144, S1075 | `Shipment.Id`, published URLs | False positives, as in Week 6's first pass |

## 7. After (Week 6)

### Before and after, measured on the server

| Measure | Week 5 baseline `0e8ef31` | First Week 6 analysis `ce44097` | Week 6 final `69bb287` |
|---|---|---|---|
| Quality gate (new code) | — | **Failed** (coverage 88.3%, security C) | **Passed** |
| Security rating (overall) | D | D | **A** |
| Reliability rating (overall) | D | D | **A** |
| Maintainability rating (overall) | A | A | **A** |
| Vulnerabilities | 2 | 2 | **0** |
| Bugs | 0 | 0 | 0 |
| Open issues | 109 | 113 | **64**, all Info level |
| Issues with a security impact | 18 | 18 | **0** |
| Issues with a reliability impact | 49 | 47 | **0** |
| Security hotspots | 0 | 0 | 0 |
| Coverage, overall | 79.0% | 80.9% | **81.6%** |
| Coverage, new code | — | 88.3% | **91.4%** |
| Duplicated lines | 0.5% | 0.4% | 0.4% (0.0% on new code) |
| Technical debt | 260 min (0.1%) | 250 min (0.1%) | **0 min (0.0%)** |
| Lines of code | 12 205 | 14 767 | 14 801 |

`docs/week6/sonar/04-activity-baseline-to-week6.png` shows the issue count over the analyses.

The 64 open issues are .NET analyzer hints imported at Info level (CA1861 constant arrays, CA1873 logging argument
evaluation, SYSLIB1045 generated regex, CA1859 concrete types). 11 of them are in new code. None has a security or
reliability impact.

The local SonarAnalyzer comparison (section 5) is kept below, because it shows the complexity fixes that the server
numbers include.

| Measure (SonarAnalyzer.CSharp, local) | Week 5 baseline `0e8ef31` | Week 6 before the A1 fixes `b1d6594` | Week 6 after `34ef238` |
|---|---|---|---|
| Issues in application code | 100 | 111 | 94 |
| S3776 cognitive complexity above 15 (Critical) | 3 | 3 | **0** |
| S1541 cyclomatic complexity above 10 | 15 | 16 | 14 |
| S3358 nested ternary | 2 | 4 | 1 |
| Security hotspots: S6444 regex without a timeout | 1 | 1 | **0** |

### The vulnerable demo on the server

`ad11fb4` (branch `week6-vuln-demo`, never merged) was analysed as a separate project, `apexpost-vuln-demo`, so it
never enters the main project's history. SonarQube reports the SQL injection twice on `EfShipmentStore.cs:29`: its own
rule S2077 "Use a parameterized query instead of string formatting" and the imported EF1002
(`docs/week6/sonar/07-vuln-demo-sql-injection-caught.png`). The tests in the same run fail where they should
(`docs/week6/sonar/sonarqube-server-vuln-demo-run.txt`). SonarQube does not flag the XSS demo (`MarkupString`), so
Semgrep does (SECURITY-FINDINGS.md, section 4).

## 8. Evidence

| File | Shows |
|---|---|
| `docs/week6/sonar/01-after-new-code-gate-passed.png` | Gate passed, new-code coverage 91.4%, duplication 0.0% |
| `docs/week6/sonar/02-after-overall.png` | Overall: Security, Reliability and Maintainability A, coverage 81.6%, duplication 0.4% |
| `docs/week6/sonar/03-quality-gate-definition.png` | The "ApexPost Week 6" conditions |
| `docs/week6/sonar/04-activity-baseline-to-week6.png` | The analyses from the Week 5 baseline to the final commit |
| `docs/week6/sonar/05-new-code-coverage-by-file.png` | New-code coverage per file |
| `docs/week6/sonar/06-reviewed-issues-with-reasons.png` | The issues marked false positive or accepted, each with a comment |
| `docs/week6/sonar/07-vuln-demo-sql-injection-caught.png` | S2077 and EF1002 on the demo's SQL injection |
| `docs/week6/sonar/sonarqube-server-*-run.txt` | The scanner output of the baseline, final and demo runs (token masked) |
