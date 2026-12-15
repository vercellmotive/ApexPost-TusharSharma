# Debugging log (Week 6, A4)

Three investigations as the brief asks: a data-dependent bug with a conditional breakpoint and a tracepoint, a
performance issue with Visual Studio's diagnostic tools, and a memory leak found in a dump. Three more short ones
follow, found while building Week 6. Every investigation ends with a regression test that fails without the fix.

Evidence is command output in `docs/week6/evidence/` and screenshots in `docs/week6/debugging/`. **No dump file is
committed** (`*.dmp` is in `.gitignore`): a dump is the whole memory of the process, including the JWT signing key read
from user secrets. Both dumps were deleted as soon as they had been analysed.

A note on tools: the command-line tools (`dotnet-dump`, `dotnet-counters`, `dotnet-trace`, all in
`dotnet-tools.json`) and the logs were run and their output is committed. The Visual Studio windows (breakpoint
conditions, tracepoints, Diagnostic Tools) are interactive and **had not been run when this was submitted (15 December 2026)**. For those,
each investigation gives the exact place, condition and steps, the result to expect, and the screenshot file it belongs
in. The root causes below were found with the command-line evidence, not with Visual Studio.

## Investigation 1: a contract test that failed only for one schema, only on Windows (conditional breakpoint, tracepoint)

**Symptom.** On a fresh clone, `ContractTests.ServedDocument_ComparedWithContractsFolder_MatchesCommittedContract(v2)`
failed; `(v1)` passed. Nothing in the API had changed since Week 5, and the same commit passed when the contracts were
generated.

**Hypothesis.** The served document differs from `contracts/v2.json` in something that does not depend on the code: the
machine. One version failing and the other passing points at data that only v2 has.

**Tools and evidence.**

1. Regenerated the contract with the test's own switch (`APEXPOST_UPDATE_CONTRACTS=1`) and diffed it. Exactly one line
   differed, the description of `PartnerShipmentResponse`, a v2-only schema:
   ```text
   - "description": "What a partner may see about a shipment: ... name, phone and\naddress stay private."
   + "description": "What a partner may see about a shipment: ... name, phone and\r\naddress stay private."
   ```
2. `git ls-files --eol ApexPost.Api/Contracts/V2/PartnerShipmentResponse.cs` showed `i/lf w/crlf`: LF in the repository,
   CRLF in this working copy (`core.autocrlf=true` on Windows).
3. **Conditional breakpoint and tracepoint (still to be run in Visual Studio)** to see which schemas carry a carriage return, without stopping on the
   other twenty. In `ApexPost.Api/Hosting/OpenApiDocuments.cs`, `LineEndingTransformer.NormaliseSchema`, on the line
   `schema.Description = Normalise(schema.Description);`:
   - Breakpoint > Conditions > *Conditional expression*, *Is true*: `schema.Description != null && schema.Description.Contains('\r')`
   - Actions > *Log a message* (tracepoint), with *Continue code execution* ticked:
     `CRLF in schema {schema.Title ?? schema.Description.Substring(0, 40)}`
   - Run `ContractTests` under the debugger (Test Explorer > Debug). The breakpoint sits on the line that normalises, so it
     sees each description before the fix changes it. Expected, from the diff in step 1: the tracepoint writes **one line**
     to the Output window, for `PartnerShipmentResponse`, and the conditional breakpoint stops once among all the schemas. Its multi-line
     `<summary>` is the only XML comment on a v2 schema that wraps onto two lines.
   - Screenshots: `docs/week6/debugging/01-conditional-breakpoint.png` (the condition dialog and the stop in the Locals
     window), `docs/week6/debugging/02-tracepoint-output.png` (the Output window line).

**Root cause.** The .NET 10 XML comment generator copies a `<summary>` into the OpenAPI document exactly as the source file
has it, line ending included. The committed contract was made on a checkout with LF; a Windows checkout has CRLF, so
the same code serves a different document. The bug appears only for comments that wrap, and only on CRLF checkouts.

**Fix** (`5cd6deb`). A last document transformer normalises every description, summary and parameter text to `\n`, so
the document is the same on every machine.

**Regression test.** `ContractTests.ServedDocument_AnyCheckoutLineEndings_HasNoCarriageReturns(v1, v2)`. Without the
transformer it fails for v2 (`docs/week6/evidence/debug1-regression-test-without-fix.txt`); with it, all 10 contract
tests pass (`debug1-regression-test-with-fix.txt`).

## Investigation 2: every edit page visit read the shipment twice (Diagnostic Tools, Events)

**Symptom.** While testing the admin panel, the API's request log showed two `GET /api/v2/shipments/APX-10000001` for one
visit to `/shipments/APX-10000001/edit`, in the same second and with two different trace ids. The details page, visited just
before, made one.

**Hypothesis.** A Blazor page with Interactive Server render mode is rendered twice: once on the server for the first
HTML (prerender) and again when the SignalR circuit starts. `OnParametersSetAsync` runs both times. The details page
already keeps what it loaded with `[PersistentState]`; the edit page did not.

**Tools and evidence.**

- API log, one full page load before the fix (`docs/week6/evidence/debug2-edit-page-before.txt`):
  ```text
  [17:49:51 INF] HTTP GET /api/v2/shipments/APX-10000001 responded 200 in 21.2 ms (user STF015, trace ff4c81e2...)
  [17:49:51 INF] HTTP GET /api/v2/shipments/APX-10000001 responded 200 in 4.3 ms  (user STF015, trace ed4ce2e8...)
  ```
- The two trace ids belong to two different admin panel traces: one under the page request (prerender), one under the
  circuit's `ComponentHub/UpdateRootComponents` call. The trace view shows the duplicate `Admin GetShipment` span.
- **Visual Studio (still to be run):** Debug > Performance Profiler > *Events Viewer* (or *.NET Counters*), target the admin panel, start,
  open one edit page, stop. Filter the events on `System.Net.Http` / `RequestStart`. Expected before the fix, from
  the log above: two request events for the shipment per page load. With the debugger instead, the Diagnostic Tools *Events* tab shows the same with a breakpoint
  on `ShipmentEdit.OnParametersSetAsync` hit twice for one navigation. Screenshot:
  `docs/week6/debugging/03-diagnostic-tools-events.png`.

**Root cause.** Prerendering runs the page's data loading once for the HTML and once more in the interactive circuit,
because nothing carried the loaded shipment from the first render to the second. That doubles the API and SQL work of
the page.

**Fix** (`99f585c`). `[PersistentState] public ShipmentResponse? Loaded` on the edit page: the prerender stores the
shipment in the page and the circuit restores it instead of calling the API. After the fix, one visit, one read
(`debug2-edit-page-after.txt`):
```text
[17:50:47 INF] HTTP GET /api/v2/shipments/APX-10000001 responded 200 in 5.9 ms (user STF015, trace f43a19a9...)
```

**Regression test.** `AdminLogicTests.DataPage_Prerendered_KeepsWhatItLoadedForTheCircuit` requires every page that
loads API data (dashboard, list, details, edit) to keep it with `[PersistentState]`, so a new page cannot reintroduce the
double load unnoticed. The log count above is the behavioural evidence; the double render itself cannot be reproduced
in a unit test.

## Investigation 3: memory that grew with every request (dump analysis)

**Set-up.** The brief allows reproducing a leak on purpose. The repro is on its own branch, `week6-debug-repro`, never
merged: a request-scoped `ShipmentAuditTrail` subscribes to a singleton `ShipmentActivityNotifier` event in its
constructor and never unsubscribes (`8af7092`). It is a classic .NET leak: a short-lived object attached to a long-lived
event.

**Symptom.** Under load the API's working set kept growing. `dotnet-counters` while
`tools/week6/load-get-shipment.mjs` sent 3 000 and then 3 000 more authenticated `GET /api/v2/shipments/{id}`
(`docs/week6/evidence/debug3-counters-leak.txt`):

| | Working set |
|---|---|
| Start | 146 MB |
| After 3 000 requests | 484 MB |
| After 6 000 requests | 949 MB |

**Hypothesis.** Something long-lived keeps a reference to per-request objects, so the GC cannot collect them.

**Tools and evidence.**

```bash
dotnet dotnet-dump collect -p <pid> --type Full -o %TEMP%\apexpost-api-leak.dmp
dotnet dotnet-dump analyze %TEMP%\apexpost-api-leak.dmp
```

1. `dumpheap -stat -live`, filtered to ApexPost types (`debug3-dumpheap-stat.txt`, `debug3-gcroot.txt`):
   ```text
   6,000   192,000 ApexPost.Api.Hosting.ShipmentAuditTrail
   6,000   240,000 ApexPost.Tracking.Application.ShipmentService
   6,000   144,000 ApexPost.Tracking.Infrastructure.EfShipmentStore
   6,000   960,000 ApexPost.Tracking.Infrastructure.TrackingDbContext
       1        24 ApexPost.Api.Hosting.ShipmentActivityNotifier
   ```
   Exactly one of each per request, still reachable, with a whole `DbContext` behind each.
2. `gcroot` on one `ShipmentAuditTrail`, the end of the chain:
   ```text
   -> Microsoft.Extensions.DependencyInjection.ServiceProvider+ServiceAccessor
   -> ...ConstructorCallSite
   -> ApexPost.Api.Hosting.ShipmentActivityNotifier       (the singleton)
   -> System.EventHandler<System.String>                  (its ShipmentTouched event)
   -> System.Object[]                                     (the invocation list)
   -> System.EventHandler<System.String>
   -> ApexPost.Api.Hosting.ShipmentAuditTrail
   ```
3. `dumpobj` on that delegate: `_invocationCount` = `0x1770` = **6000** handlers.

**Root cause.** The root DI container holds the singleton notifier for the life of the process. Every request's audit trail
added a handler to its event and never removed it, so the event's invocation list held every audit trail, its shipment
service, its store and its `DbContext`. Each request also invoked every earlier handler, so throughput fell as well:
502 requests a second on the second batch.

**Fix** (`275c782`, on the repro branch). `ShipmentAuditTrail` implements `IDisposable` and unsubscribes; the request
scope disposes scoped services when the request ends. After the fix (`debug3-counters-fixed.txt`,
`debug3-dumpheap-fixed.txt`): working set 146 -> 227 -> 222 MB and flat, no live `ShipmentAuditTrail` in a second dump,
and 824 requests a second on the second batch.

**Regression test.** `AuditTrailLeakTests.RequestScopes_ThousandRequestsEnded_LeaveNoSubscribersOnTheSingleton` creates and
ends 1 000 request scopes and expects no handler left on the notifier. With `Dispose` emptied it fails:
`Expected: 0, Actual: 1000` (`debug3-regression-test-without-fix.txt`).

The evidence for this investigation is the command output committed in `docs/week6/evidence/debug3-*.txt`. Visual Studio
can open the same kind of dump (File > Open > the `.dmp`, then *Debug Managed Memory*) and shows the same counts; a
screenshot of that view would go in `docs/week6/debugging/04-vs-managed-memory.png`.

## Investigation 4: signing out without a token gave an exception instead of 400

**Symptom.** The admin panel test `Logout_WithoutAntiforgeryToken_IsRefused` expected 400 and got an unhandled
`InvalidOperationException: This form is being accessed with an invalid anti-forgery token`.

**Evidence.** The stack trace showed the antiforgery middleware running twice for one request, the second time inside
`StatusCodePagesMiddleware` re-executing the request.

**Root cause.** The minimal API correctly answered 400. `UseStatusCodePagesWithReExecute("/not-found")` then re-ran the
whole pipeline for that 400 to render a page, with the same POST and its already-rejected form. The antiforgery check
read the form again and threw.

**Fix** (`36aa5a1`). Status pages are re-executed for page navigations (GET and HEAD) only; a refused POST keeps its
status code. **Regression test:** the same test, now passing, and dynamic test P4 in SECURITY-FINDINGS.md.

## Investigation 5: a resilience test that failed only in a busy full run

**Symptom.** `ResilienceTests.GetShipment_OverallTimeout_ReturnsUnreachable` (Week 4) failed in about one full run in
three and never on its own (`--filter` passed every time).

**Root cause.** The test set a 500 ms overall timeout but kept the shared 300 ms per-attempt timeout, so the two timers
raced: under load, the attempt timeout and its retry could run past the point the test assumed. The test was checking
the overall timeout, so only that one should be able to fire.

**Fix** (`946b8d8`). The test sets the attempt timeout to 5 s; the overall timeout is the only one that can fire at
500 ms, however busy the machine is. Three full runs in a row then passed (803 passed, 36 SQL Server tests skipped).

One more run in this period failed 48 integration tests at once in two unrelated classes (admin panel and EF model
tests) and passed in full on the next run without any change. The most likely cause is outside the repository: a Visual
Studio update was installing on the machine at the same time. The Windows event log shows 1 239 installer events between
09:42 and 10:43 on 14 December; the failing run happened between the commits at 09:49 and 10:20, inside that window; and
the .NET folders the update replaced carry times in it (SDK 10.0.402 changed at 10:11, runtime 11.0.1 created at 10:24,
runtime 10.0.16 at 10:25, SDK 11.0.101 at 10:26). Replacing the SDK and runtime under a running test host would explain
failures across unrelated classes. It is a strong correlation, not a proof: I did not capture the failing run's exact time. While the same installer was still busy,
with the CPU at 100%, two other timing-sensitive Week 2 and Week 4 tests also failed once
(`Lookup_ExceedsTimeout_ThrowsTimeoutException`, which uses 5 ms and 100 ms timers, and `Startup_WeakSigningKey_RefusesToStart`);
both passed on their own, and two full runs after the installer finished were green (803 passed, 36 skipped).
Lesson: do not trust a test run while software is being installed on the machine.

## Investigation 6: request log events appearing in another test's sink

**Symptom.** The Week 2 web test `GetCatalog_UnhandledFailure_IsLoggedAs500WithTheCorrelationId` passed alone and failed in
the full run after Serilog was added.

**Root cause.** Serilog's request logging middleware writes to the static `Log.Logger` unless it is given a logger, and
each test host's `AddSerilog` replaced that static logger. With several hosts running in parallel, one host's request
events went to whichever host had set it last.

**Fix** (`a0b71dd`). Each host keeps its own logger (`preserveStaticLogger: true`) and passes it to the middleware.
**Regression test:** the same web test, plus `LoggingTests`, which assert that the API's own request event reaches its own
sink.

## Screenshots still to take in Visual Studio

These need the Visual Studio UI, so they are taken by hand. Each step above says exactly what to set and run.

| File | Investigation |
|---|---|
| `docs/week6/debugging/01-conditional-breakpoint.png` | 1: the breakpoint condition and the single stop |
| `docs/week6/debugging/02-tracepoint-output.png` | 1: the tracepoint's line in the Output window |
| `docs/week6/debugging/03-diagnostic-tools-events.png` | 2: two request events for one edit page load |
| `docs/week6/debugging/04-vs-managed-memory.png` | 3 (optional): the dump opened in Visual Studio |
