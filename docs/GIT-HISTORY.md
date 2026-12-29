# Git history

Repository: <https://github.com/vercellmotive/ApexPost-TusharSharma> (earlier pull requests were opened as `vercellmotive/ApexPost`, and the old address redirects, so their links still work). A zip leaves out `.git`, so this snapshot shows how the work was done: Weeks 2 and 3 up to PR #15, and Week 4 in the last section. It can't list the commit that updates it, so GitHub is the full record.

[`GIT-DIAGRAM.md`](GIT-DIAGRAM.md) draws the branches and merges.

## Pull requests

| PR | Title | State |
|---|---|---|
| [#1](https://github.com/vercellmotive/ApexPost/pull/1) | Address Week 2 assessment remarks | MERGED |
| [#2](https://github.com/vercellmotive/ApexPost/pull/2) | Close remaining Week 2 assessment gaps | MERGED |
| [#3](https://github.com/vercellmotive/ApexPost/pull/3) | Move persistence to SQL Server with EF Core 10 | MERGED |
| [#4](https://github.com/vercellmotive/ApexPost/pull/4) | Add SQL Server evidence and replace the low-stock index | MERGED |
| [#5](https://github.com/vercellmotive/ApexPost/pull/5) | Close the remaining Week 3 assessment gaps | MERGED |
| [#6](https://github.com/vercellmotive/ApexPost/pull/6) | Close the final Week 3 assessment gaps | MERGED |
| [#7](https://github.com/vercellmotive/ApexPost/pull/7) | Close the gaps from the 91/100 review | MERGED |
| [#8](https://github.com/vercellmotive/ApexPost/pull/8) | Explain the W2 estimate mismatch | MERGED |
| [#9](https://github.com/vercellmotive/ApexPost/pull/9) | Close three small gaps from the wider checks | MERGED |
| [#10](https://github.com/vercellmotive/ApexPost/pull/10) | Close the gaps from grading against the brief | MERGED |
| [#11](https://github.com/vercellmotive/ApexPost/pull/11) | Return Problem Details from action errors | MERGED |
| [#12](https://github.com/vercellmotive/ApexPost/pull/12) | Make the README setup work from a clean unzip | MERGED |
| [#13](https://github.com/vercellmotive/ApexPost/pull/13) | Close the remaining remarks from the brief | MERGED |
| [#14](https://github.com/vercellmotive/ApexPost/pull/14) | Close the last gaps from the score card | MERGED |
| [#15](https://github.com/vercellmotive/ApexPost/pull/15) | Close the remaining code gaps from re-checking the brief | MERGED |

## Commits on `master` (merges left out)

| Commit | Date | Message |
|---|---|---|
| `07f39c7` | 2026-10-23 | Add .gitattributes, .gitignore, and README.md. |
| `4c5b571` | 2026-10-23 | Add project files. |
| `8574cdc` | 2026-10-23 | feat(domain): core domain models, business rules1-6, and xunit tests |
| `3065b8e` | 2026-10-25 | Final submittion commit. |
| `3d55179` | 2026-10-31 | fix: address Week 2 assessment remarks |
| `bc2f5dc` | 2026-10-31 | fix: close remaining Week 2 assessment gaps |
| `645175c` | 2026-10-31 | feat: move persistence to SQL Server with EF Core 10 |
| `5481b0e` | 2026-10-31 | feat: capture SQL Server evidence and replace low-stock index |
| `9b88289` | 2026-10-31 | refactor: replace ViewBag in staff and service forms |
| `e9f9868` | 2026-10-31 | feat: store shipment destination address as an owned type |
| `c2438ed` | 2026-10-31 | feat: retry sales that lose a rowversion race |
| `17164fa` | 2026-10-31 | fix: stop logging expected failures as EF Core errors |
| `ed96297` | 2026-10-31 | test: prove the least-privilege role on SQL Server |
| `3f45ba1` | 2026-10-31 | docs: describe the SQL Server system and refresh evidence |
| `b8b37b1` | 2026-10-31 | refactor: move line item and manager rules into the Domain |
| `9d9d171` | 2026-10-31 | test: force a real deadlock on SQL Server |
| `568e21e` | 2026-10-31 | test: add a load test script and its results |
| `7f900f9` | 2026-10-31 | docs: record load and deadlock evidence and Git history |
| `96f84eb` | 2026-10-31 | fix: restock voids and refunds through the procedure in one transaction |
| `92af4e2` | 2026-10-31 | docs: add ER columns, raw statistics output and consistent test counts |
| `ea1106d` | 2026-10-31 | docs: explain the W2 estimate mismatch with measured evidence |
| `4559425` | 2026-10-31 | style: apply dotnet format whitespace fixes |
| `03b908c` | 2026-10-31 | test: cover the high-value money order boundary at checkout |
| `44ddec5` | 2026-10-31 | docs: bring the Git history snapshot up to PR #8 |
| `62bd687` | 2026-10-31 | fix: record the real user on stock history and test reports on SQL Server |
| `030dc08` | 2026-10-31 | fix: make HAVING do real work in the reporting queries |
| `35d2e5a` | 2026-10-31 | test: restore the Week 2 rules file and name tests by behaviour |
| `dbfe414` | 2026-10-31 | docs: tidy ADRs, record deviations and update counts |
| `bdf981c` | 2026-10-31 | fix: return Problem Details from void, refund, stock and admin errors |
| `bafa304` | 2026-10-31 | docs: record the error boundary decision and update counts |
| `c439882` | 2026-10-31 | docs: make the README setup work from a clean unzip |
| `96d1c28` | 2026-10-31 | refactor: read basket stock in one query and move rules into the Domain |
| `a137b4f` | 2026-10-31 | docs: reproduce the W2 estimate and measure procedure against LINQ |
| `bc8fe0d` | 2026-10-31 | docs: strengthen ADR-27, add ADR-39 and update counts |
| `7ed05d4` | 2026-11-01 | fix: reject negative shipment sizes and unknown staff on stock changes |
| `be638e4` | 2026-11-01 | fix: return Problem Details from every error response |
| `22a9990` | 2026-11-01 | refactor: make QueryShapes internal |
| `36164a6` | 2026-11-01 | docs: record the staff email and Week 2 test deviations and update counts |
| `44443d8` | 2026-11-01 | build: prune the vulnerable Pkcs package instead of referencing a patched one |
| `1af8f10` | 2026-11-01 | fix: answer 400 when a form is shown again, and reject a price change that rounds to zero |
| `61d4a84` | 2026-11-01 | feat: require positive payments, unicode role names, and drop a redundant index |
| `8da478b` | 2026-11-01 | docs: measure the stock history index |

## Week 4: branches and pull requests

The four parts are chained: each branch starts from the one before it, so merge them in order, A, B, C, D. All of them are merged into `master`: #17 to #20 in order, A to D; then #21, #22 and #23, which hold the review fixes and the later documentation fixes (some commits were pushed after an earlier PR had merged, so they went into the next one). The pull request page is the record of when each merged.

| PR | Branch | Part |
|---|---|---|
| [#17](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/17) | `week4-partA` | Part A: the courier offline store |
| [#18](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/18) | `week4-partB` | Part B: the shipment REST API |
| [#19](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/19) | `week4-partC` | Part C: OpenAPI, versioning and the client SDK |
| [#20](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/20) | `week4-partD` | Part D: security and the courier app |
| [#21](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/21) | `week4-review-fixes` | Review fixes: security hardening, sync bugs, refreshed evidence |
| [#22](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/22) | `week4-final-review-fixes` | Dev-token guards, 429 declared, AllowedHosts, API-NOTES and README fixes |
| [#23](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/23) | `week4-review-docs-and-capture` | Wording fixes and the evidence capture scripts |

### Part A: the courier offline store (`week4-partA`)

| Commit | Date | Message |
|---|---|---|
| `aa772af` | 2026-11-02 | feat(courier): add the offline library with the scan model, database, indexes and change listener |
| `8a7c350` | 2026-11-02 | feat(courier): add the scan repository with key-value CRUD and parameterised SQL++ |
| `6d4e93d` | 2026-11-02 | feat(courier): add the outbox service and a fake uploader |
| `e6585ff` | 2026-11-02 | feat(courier): add the console test harness |
| `c5f0ee9` | 2026-11-02 | test(courier): add tests for the offline library and the harness |
| `07af09c` | 2026-11-02 | docs(courier): add the design note, README section and evidence |

### Part B: the shipment REST API (`week4-partB`)

| Commit | Date | Message |
|---|---|---|
| `c6262e3` | 2026-11-09 | feat(tracking): add the shipment and scan domain and the shipment service |
| `39fe7d0` | 2026-11-09 | feat(tracking): add the tracking schema, migration and EF Core store |
| `510677a` | 2026-11-09 | feat(api): add the shipment REST API |
| `8d248d7` | 2026-11-09 | test(api): cover the rules, the service, every status code and SQL Server |
| `de44b98` | 2026-11-09 | docs(api): add API-NOTES.md, the README section and the request file notes |

### Part C: OpenAPI, versioning and the client SDK (`week4-partC`)

| Commit | Date | Message |
|---|---|---|
| `1f5799e` | 2026-11-09 | feat(api): add URL versioning, per-version OpenAPI documents and Swagger UI |
| `89a39f0` | 2026-11-09 | feat(client): generate the v2 client with NSwag and add a console consumer |
| `efb5e57` | 2026-11-09 | docs(api): add VERSIONING.md, the OpenAPI explanation and Part C evidence |

### Part D: security and the courier app (`week4-partD`)

| Commit | Date | Message |
|---|---|---|
| `c548a98` | 2026-11-09 | feat(api): secure the API with JWT bearer tokens, roles and partner API keys |
| `5ffd5d9` | 2026-11-09 | feat(offline): keep an optional recipient signature on a scan |
| `448787e` | 2026-11-09 | feat(courier): add the typed API client, resilience, JSON, sync and view models |
| `5860fe3` | 2026-11-09 | feat(courier): add the .NET MAUI app with Login, New Scan, Pending and Sync Status |
| `7dfc3f6` | 2026-11-09 | docs: add SECURITY.md, RESILIENCE.md, the Part D README section and evidence |

## Week 5: testing (`week5-testing`)

One branch, merged into `master` with a merge commit (not squashed), so the `RED:`, `GREEN:` and `REFACTOR:` commits of the TDD cycle stay visible in `master`. The strategy was committed first, before any test changed. Every commit builds, and every commit's tests pass, except the `RED:` commit, which fails on purpose (TDD-LOG.md).

| Commit | Date | Message |
|---|---|---|
| `df1d417` | 2026-11-14 | docs: write the Week 5 testing strategy before changing any test |
| `076dc00` | 2026-11-14 | test: reorganise the suites into unit, integration and shared test-support projects |
| `2c363a6` | 2026-11-14 | test: apply the naming, AAA and determinism rules to every kept test |
| `dd2d896` | 2026-11-14 | test: add boundary, exception and Moq unit tests for the shipment rules |
| `3f34acd` | 2026-11-14 | fix: refuse tracking and phone numbers that end in a line break |
| `04fbf67` | 2026-11-14 | test: test the typed API client against fake and mocked HTTP handlers |
| `ce548c7` | 2026-11-14 | test: run the EF Core shipment store against SQLite in memory |
| `5aa7626` | 2026-11-15 | test: exercise the shipment API end to end against a SQLite test database |
| `2d72146` | 2026-11-15 | RED: a scan recorded after its shipment was closed must be rejected |
| `24cbdb7` | 2026-11-15 | GREEN: reject a scan recorded after its shipment was closed |
| `b9aa7ba` | 2026-11-15 | REFACTOR: move the closed-shipment rule into the Shipment domain object |
| `ccd7880` | 2026-11-15 | docs: write the TDD log and test the extracted domain members |
| `34eb19f` | 2026-11-15 | test: add Reqnroll acceptance scenarios for shipment creation and scan sync |
| `3754163` | 2026-11-15 | test: add Copilot-drafted outbox unit tests and access-control feature, reviewed |
| `f80c0bb` | 2026-11-15 | docs: Week 5 results, coverage, README testing section and reflection |

The branch was merged into `master` through [PR #27](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/27) as merge commit `2e1dc34`. Its parents are `946a0e9`, the previous `master`, and `f80c0bb`, so every commit above is in `master`'s history.

### Week 5 follow-up (`week5-polish`)

A review of the merged branch against the brief found 181 test names that did not fully follow `Method_Scenario_ExpectedResult`, and a few places where the documents did not link their evidence. This follow-up branch adds new commits on top of `master` and rewrites none.

| Commit | Date | Message |
|---|---|---|
| `9cbcef7` | 2026-11-15 | test: give the remaining 181 tests three-part Method_Scenario_ExpectedResult names |
| `5fab7c5` | 2026-11-15 | docs: link the TDD evidence and note the SpecFlow migration and the main branch |

Merged into `master` through [PR #28](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/28) as `e01b489`.

### Week 5 AAA review (`week5-aaa`)

A strict check of the Arrange-Act-Assert layout found 157 tests that did not keep it. They combined Act and Assert, acted twice, or called a response-checking helper before `// Assert`. Each test now has one Act and one Assert. No test was split or dropped, and the counts did not change. `tools/check-test-conventions.py` checks both rules for every test. As before, this branch adds new commits and rewrites none.

| Commit | Date | Message |
|---|---|---|
| `e2d9863` | 2026-11-15 | test: give every test exactly one Act and one Assert section |
| `28e50ea` | 2026-11-15 | docs: record the AAA review and how the conventions are checked |

Merged into `master` through [PR #29](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/29) as `615512f`.

### Week 5 document check (`week5-doc-fixes`)

Checking the documents against the code turned up two code samples that did not match. The naming example in `TESTING-STRATEGY.md` section 7 named a test that does not exist, and the first failing test in `TDD-LOG.md` left out two of the assertions in RED commit `2d72146`. The example now names a real test, and the log's code and output blocks match commits `2d72146` and `24cbdb7` and the saved run in `docs/week5/tdd/1-red.txt`. No test or production code changed.

| Commit | Date | Message |
|---|---|---|
| (this file) | 2026-11-15 | docs: make the naming example and the TDD log match the code |

## Week 6: security, quality, observability and the admin panel (`week6-security-admin`)

The branch started from `master` at `0e8ef31`. Every fix has its own commit, and the finding IDs in the messages
(SEC-01 and so on) are the rows of `SECURITY-FINDINGS.md`.

| Commit | Date | Message |
|---|---|---|
| `955f423` | 2026-12-12 | fix(security): pin Microsoft.Bcl.Cryptography 10.0.16 for CVE-2026-128145 (SEC-01) |
| `5cd6deb` | 2026-12-12 | fix(api): make the OpenAPI documents independent of checkout line endings |
| `a26c001` | 2026-12-12 | fix(security): API headers, scan privacy and Swagger token storage (SEC-02, SEC-04, SEC-05) |
| `4335e8e` | 2026-12-12 | fix(security): encrypt signature names and notes in the courier's offline store (SEC-03) |
| `b68ea56` | 2026-12-12 | fix(security): seed the demo staff accounts only in Development (SEC-06) |
| `0246e37` | 2026-12-12 | feat(api): staff sign-in for the admin panel (POST /api/v2/auth/token) |
| `a0b71dd` | 2026-12-12 | feat(observability): Serilog structured logging, masking and OpenTelemetry (A5) |
| `d4a31ee` | 2026-12-12 | fix(observability): one console line per event, and server URLs are not masked |
| `36aa5a1` | 2026-12-12 | feat(admin): Blazor admin panel on top of the ApexPost API (Part B) |
| `826dfe9` | 2026-12-12 | test(security): SQL injection and stored XSS regression tests (A2, A3) |
| `99f585c` | 2026-12-12 | perf(admin): read a shipment once per edit page visit (DEBUGGING-LOG investigation 2) |
| `27b5f4d` | 2026-12-12 | docs(week6): evidence from the demo and debug branches |
| `519754a` | 2026-12-12 | test(security): repeatable A3 dynamic tests, through Burp or direct |
| `b1d6594` | 2026-12-14 | docs(week6): admin panel and telemetry screenshots, traceparent evidence |
| `946b8d8` | 2026-12-14 | refactor(quality): A1 cognitive complexity, code smells and a hotspot |
| `3bd8ef0` | 2026-12-14 | docs(week6): the six Week 6 reports, coverage and the README section |
| `b834b1e` | 2026-12-14 | fix(security): runtime 10.0.16 on this machine, and pin the repository to a .NET 10 SDK (SEC-11) |
| `ed49145` | 2026-12-14 | docs(week6): say plainly that the Burp and Visual Studio steps have not been run yet |

`946b8d8`'s message names the refactored checkout method `CounterCheckoutService.CheckoutAsync`; the class is
`TransactionService` (QUALITY-REPORT.md section 6 has the right name). The message was left as it is, because rewriting it
would change the hash of every later commit.

Merged into `master` through [PR #31](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/31) as merge commit
`72cc923` on 2026-12-15. Its parents are `0e8ef31`, the previous `master`, and `ed49145`.

### Branches that are never merged

Both are pushed so their history can be checked, and both end with the fix.

| Branch | Commits | What it shows |
|---|---|---|
| [`week6-vuln-demo`](https://github.com/vercellmotive/ApexPost-TusharSharma/commits/week6-vuln-demo) | `ad11fb4` deliberately vulnerable (SQL injection in the city filter, stored XSS through `MarkupString`); `f789ed5` the fix | A2: the EF Core analyzer (EF1002) failing the build and the regression tests failing on `ad11fb4`, all passing on `f789ed5` (SECURITY-FINDINGS.md section 4) |
| [`week6-debug-repro`](https://github.com/vercellmotive/ApexPost-TusharSharma/commits/week6-debug-repro) | `8af7092` deliberate leak (an event handler that is never unsubscribed); `275c782` the fix | A4: the memory dump investigation (DEBUGGING-LOG.md, investigation 3) |

### Week 6 follow-up (`week6-security-admin`, PR #32)

A review of the merged work against the brief found gaps, which these commits on the same branch close. They were merged
into `master` through [PR #32](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/32) as `5568234` on 15 December
2026 (parents `72cc923` and `71ab692`).

| Commit | Date | Message |
|---|---|---|
| `e7cd4d6` | 2026-12-15 | fix(admin): offer Delete and Edit only when the API accepts them, and show statuses as words (B3) |
| `34ef238` | 2026-12-15 | test(security): no passwords in the dynamic test script, and an HSTS test outside Development (A3) |
| `bb65f93` | 2026-12-15 | fix(admin): clearer reason when Delete is not offered, and a new screenshot of it |
| `6ed4fc4` | 2026-12-15 | test(security): prove the value leaked in history (SEC-08) opens no staff account |
| `64da2c3` | 2026-12-15 | chore(quality): same-scope SonarAnalyzer runs for the Week 5 baseline, before and after the fixes (A1) |
| `d0ca990` | 2026-12-15 | docs(security): the dynamic tests run through Burp, with Repeater and Decoder screenshots (A3) |
| `3606fe8` | 2026-12-15 | docs: Week 6 test-run log, admin panel notes, README and this history |
| `af17b36` | 2026-12-15 | chore(quality): sonar.sh takes the server and token file from the environment, and sets the gate to 90% new-code coverage |
| `5ac38e3` | 2026-12-15 | test(admin, observability): shipment list, pager and log-masking branches that had no test |
| `71ab692` | 2026-12-15 | chore(quality): run the SonarQube analysis in a .NET SDK container, and never let the token reach a log |

### Week 6 final gaps (`week6-final-gaps`)

A second review scored the merged work and listed what was still missing: the SonarQube server had never been run, no
scanner caught the XSS demo, and the Visual Studio debugger steps were not done. This branch starts from `master` at
`5568234` and closes the first two; the debugger screenshots need typing in Visual Studio and are taken by the student.
It was merged into `master` through [PR #33](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/33) as `7afe9a8`.

| Commit | Date | Message |
|---|---|---|
| `e4b1f0c` | 2026-12-15 | chore(quality, security): SonarQube analysis works in the container; Semgrep catches the XSS demo (A1, A2) |
| `0b952e1` | 2026-12-15 | chore(quality): new code in SonarQube = lines changed after the last Week 5 commit |
| `bff4102` | 2026-12-15 | chore(quality): set the new-code period on the main branch, which this SonarQube version requires |
| `ce44097` | 2026-12-15 | chore(quality): date the baseline analysis to its commit so SonarQube sees Week 6 lines as new code |
| `f80ef4d` | 2026-12-15 | test: cover the telemetry set-up, request log levels, correlation ids, the login and error pages; random test password |
| `e79e356` | 2026-12-15 | Week 6: clear the SonarQube reliability and security findings |
| `69bb287` | 2026-12-15 | Week 6: refuse an omitted identity document type (SonarQube S6964) |
| `d84937d` | 2026-12-15 | docs: SonarQube server results, screenshots and reports (A1, A2) |

## Weeks 7 and 8: the branch app (`week7-8-maui`)

The branch starts from `master` at `7afe9a8` and adds `ApexPost.Branch`. No back-end project changes. Week 7 ends with
`8e53102`, where the app runs on sample data; `79f46e1` adds the live API service and switches to it in one line. The branch
was merged into `master` through [PR #34](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/34) as `2df9479` on 22
December 2026 (parents `7afe9a8` and `eecc5ac`).

| Commit | Date | Message |
|---|---|---|
| `33151d7` | 2026-12-22 | feat(branch): .NET MAUI project for Android and Windows, with its icon, splash, fonts and images |
| `83f960b` | 2026-12-22 | feat(branch): ObservableObject, RelayCommand and AsyncRelayCommand |
| `a531c6d` | 2026-12-22 | feat(branch): IShipmentDataService and the in-memory sample data (Week 7) |
| `521f204` | 2026-12-22 | feat(branch): ViewModelBase with the busy flag, messages and retry; FormField |
| `e7c56b5` | 2026-12-22 | feat(branch): styles, and light and dark themes switched at run time |
| `e534433` | 2026-12-22 | feat(branch): converters and the StatusText markup extension |
| `2718268` | 2026-12-22 | feat(branch): reusable controls: badge, stat card, form field, message banner, bottom bar |
| `fe94a95` | 2026-12-22 | feat(branch): handler customisations for Entry, Picker and Button |
| `dbef918` | 2026-12-22 | build: add ApexPost.Branch to the solutions; ApexPost.Backend.slnf builds and tests without the MAUI workload |
| `da4879c` | 2026-12-22 | feat(branch): one ViewModel per screen, with commands for every API call |
| `16f82ea` | 2026-12-22 | feat(branch): the seven screens and their content views in XAML |
| `8e53102` | 2026-12-22 | feat(branch): sign-in page, then the Shell with flyout and routes; runs on the sample data (Week 7) |
| `79f46e1` | 2026-12-22 | feat(branch): live data from ApexPost API v2 through the typed client; one line in App switches to it (Week 8) |
| `14cfa48` | 2026-12-22 | fix(branch): keep form fields above the on-screen keyboard on Android |
| `4400774` | 2026-12-22 | fix(branch): readable status bar icons on Android and window title on Windows in both themes |
| `be64cc1` | 2026-12-22 | docs(branch): MAUI-DESIGN.md: handlers, XAML, layouts, MVVM, navigation, endpoints and what the API lacks |
| `edc638a` | 2026-12-22 | docs(week7-8): every screen in both themes and every refused request, on Windows and Android, with the live API |
| `0df58c1` | 2026-12-22 | docs: how to run the branch app, the tools used and the AI usage note (Weeks 7 and 8) |
| `eecc5ac` | 2026-12-22 | docs: git history for Weeks 7 and 8, and the merge of PR #33 |

## Weeks 7 and 8: fixes after the review (`week7-8-review-fixes`)

The branch starts from `master` at `2df9479`, the merge of PR #34, and fixes the findings of a review of the merged work, one
topic per commit. The branch was merged into `master` through [PR #35](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/35) as `4b1b516` on 22 December 2026
(parents `2df9479` and `6ef7205`).

| Commit | Date | Message |
|---|---|---|
| `721488c` | 2026-12-22 | fix(branch): an error in any command, also one that only opens a page, becomes a message instead of closing the app |
| `0012a0e` | 2026-12-22 | fix(branch): a dashboard card clears the old search, and paging keeps the submitted search, not the text being typed |
| `49fe7c2` | 2026-12-22 | refactor(branch): the dashboard's latest shipments are an ObservableCollection |
| `48f70c6` | 2026-12-22 | fix(branch): the sample data gives a new object after an edit, so the details page shows the new values |
| `10e0e88` | 2026-12-22 | feat(branch): a branch code can be typed, so the first shipment can be made when no code is known |
| `2e46d16` | 2026-12-22 | feat(branch): columns follow the width of the window, and every OnIdiom size has a value for a tablet |
| `c7fee04` | 2026-12-22 | fix(branch): the Android status bar follows the theme, also above the open flyout |
| `e4bea23` | 2026-12-22 | docs(week7-8): Android pictures with the themed status bar; narrow and wide windows and an unknown branch code |
| `38ba93c` | 2026-12-22 | docs(branch): design document: the changes after the review, two corrections and the parts it did not mention |
| `1dc918b` | 2026-12-22 | docs: AI usage note says what the student did; the merge of PR #34; how to run both apps at once; the SDK 10 cause |
| `80c15cc` | 2026-12-22 | fix(branch): one MAUI version for every SDK; with the older one of SDK 10 the Sign in button could stay disabled |
| `6ef7205` | 2026-12-22 | docs: the app builds with the .NET 10 SDK; the right command for Windows; what the workload install changed |

## Weeks 7 and 8: loading fixes after the second review (`week7-8-loading-fixes`)

The branch starts from `master` at `4b1b516`, the merge of PR #35. It fixes the two loading faults that a second review found,
and completes this document. It was merged into `master` through [PR #36](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/36) as `2a43fc0` on 22 December 2026
(parents `4b1b516` and `9ec1e3c`).

| Commit | Date | Message |
|---|---|---|
| `4a5db0c` | 2026-12-22 | fix(branch): a dashboard card tapped during a load gets its own list; a failed load of the branch codes is made up for later |
| `9ec1e3c` | 2026-12-22 | docs: the merge of PR #35; the second review's loading faults; what to look at after a MAUI update |

## Week 9: `week9-branch-ops`

The branch starts from `master` at `2a43fc0`, the merge of PR #36. Each feature is one commit, and the mistakes that the tests on
Android showed are separate fixes. It was merged into `master` through [PR #37](https://github.com/vercellmotive/ApexPost-TusharSharma/pull/37) as `1d13f29` on 28 December 2026
(parents `2a43fc0` and `8fd7d32`).

| Commit | Date | Message |
|---|---|---|
| `ec858ed` | 2026-12-26 | build(branch): add the two Community Toolkits and ZXing.Net.Maui, and fail the build on a binding that is not compiled |
| `7517a79` | 2026-12-26 | refactor(branch): MVVM from the Community Toolkit instead of our own ObservableObject and commands |
| `78db4c3` | 2026-12-26 | feat(branch): converters and behaviors, ours and the Toolkit's, and compiled bindings in every control |
| `9da6bd4` | 2026-12-26 | feat(branch): a light, dark or system theme, with fixed sizes as StaticResource and every colour of a theme as DynamicResource |
| `0d8c46d` | 2026-12-26 | feat(branch): Shell routes with URIs and query parameters instead of constructor passing, and Scan in the bottom bar |
| `990d555` | 2026-12-26 | feat(branch): ask for camera and location when a feature needs them, and offer the settings after a refusal |
| `be754e1` | 2026-12-26 | feat(branch): scan to find, one scanner page for three purposes, and a picture or a typed number where there is no camera |
| `0cd1d23` | 2026-12-26 | feat(branch): receive a parcel at the counter with a photo, its condition and the place, kept on this device |
| `2d63f81` | 2026-12-26 | feat(branch): the dispatch bag, which refuses duplicates and unknown numbers, and its summary |
| `7c9a688` | 2026-12-26 | feat(branch): a label with a QR code and a Code 128, drawn in whole pixels, which can be saved as a picture |
| `717f036` | 2026-12-26 | feat(branch): import shipments from a CSV file, with a preview, progress, Cancel, and the API's answer at each row |
| `66a209d` | 2026-12-26 | feat(branch): the nearest branch, from a list of twelve in the app |
| `bed0048` | 2026-12-26 | feat(branch): the end-of-day report, saved as CSV with the Toolkit's FileSaver |
| `30bb5b5` | 2026-12-26 | feat(branch): no native border on Editor and DatePicker, and white window buttons on the navy title bar |
| `15c6ce5` | 2026-12-26 | fix(branch): the camera or the location starts by itself when it was allowed in the settings |
| `7c10cf9` | 2026-12-26 | fix(branch): messages stay visible above a form that is scrolled down |
| `a4362a2` | 2026-12-26 | fix(branch): the bag lists a refused label once per reason, however often the camera reads it |
| `63d28ae` | 2026-12-26 | fix(branch): System keeps following the device, and Android's own circles and buttons follow the theme |
| `893aa0d` | 2026-12-26 | fix(branch): four items fit the bottom bar of a phone; no hairlines in the QR code; full words in the report |
| `ce44340` | 2026-12-26 | docs(week9): screenshots of the seven use cases, the permissions, the themes and the Windows alternatives |
| `8fd7d32` | 2026-12-26 | docs(week9): the design of the toolkit, how to run it on a device, the AI note and the history |

## Week 9: fixes after the review (`week9-review-fixes`)

The branch starts from `master` at `1d13f29`, the merge of PR #37. It fixes the points of the review of 28 December 2026.

| Commit | Date | Message |
|---|---|---|
| `91b4871` | 2026-12-28 | refactor(branch): what the app decides without a screen moves to ApexPost.Branch.Core |
| `44765f1` | 2026-12-28 | style(branch): sizes in the pages come from named values in Styles.xaml |
| `9446332` | 2026-12-28 | feat(branch): an import can stop at the first error, and Cancel ends the call that is on its way |
| `73d517c` | 2026-12-28 | refactor(branch): the container makes the sign-in page and the Shell too |
| `2b7f8be` | 2026-12-28 | fix(branch): a bag starts with its first scan, and an empty bag takes a new limit |
| `820c468` | 2026-12-28 | fix(branch): a wrong label blocks Save intake; photos never grow; a photo can be saved as a file |
| `4342947` | 2026-12-28 | fix(branch): a permission question that was closed is not a refusal for good |
| `388d2de` | 2026-12-28 | test(branch): 65 tests for the bag, the CSV file, the import, the intake and the permissions |
| `1179650` | 2026-12-28 | build(branch): -p:SampleData=true builds the app with sample data, for a phone without the API |
| `21557cd` | 2026-12-28 | docs(week9): a recording on the emulator, and pictures of the changed pages, both themes and Windows with a covered position |

The last commits hold the documents. A commit cannot contain its own hash, nor a branch the hash of its own merge. Git has
both, and this command lists every merge into `master` with its pull request:

```powershell
git log --merges --first-parent --format="%h %ad %s" --date=short master
```

## Week 9: the decisions and the git diagram (`week9-git-diagram`)

The branch starts from `master` at `1eaa0e9`. `master` was merged into it twice, because `DECISIONS.md`, and later `README.md` too, had changed on both.

| Commit | Date | Message |
|---|---|---|
| `11ce032` | 2026-12-29 | docs: a git diagram of every branch and merge up to PR #38 |
| `f3b4e9a` | 2026-12-29 | docs(week9): put back the rest of D1 and D2 to D8, cut off in d02dbf8 |
| `a84723e` | 2026-12-29 | docs(week9): new measurements for D1, D5, D6 and D7, on Windows and on the emulator |
| `b547408` | 2026-12-29 | docs: the AI usage note says who wrote DECISIONS.md and what is not made yet |

## Early commit messages

The first commits have weak messages, such as `3065b8e` ("Final submittion commit."), which holds 84 files. They stay as they are: rewriting them would change every later commit hash on `master`, and break the links from the pull requests above. Work since then uses a feature branch, a pull request and a message that says what changed.
