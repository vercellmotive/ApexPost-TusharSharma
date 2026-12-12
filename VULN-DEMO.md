# week6-vuln-demo: deliberately vulnerable code. Never merge this branch.

The Week 6 brief (A2) asks for a clearly labelled demo for every vulnerability category the real code has no instance
of. ApexPost has no raw SQL and no unencoded output, so this branch adds one of each on purpose, shows the scanners
and tests catching them, and then fixes them. The real branch, `week6-security-admin`, never contained either.

| ID | Category | Where | What is wrong |
|---|---|---|---|
| DEMO-01 | SQL injection | `ApexPost.Tracking.Infrastructure/EfShipmentStore.cs`, `ListAsync` | The city filter is pasted into `FromSqlRaw` text. `?city=x' OR '1'='1` returns every shipment. |
| DEMO-02 | Stored XSS | `ApexPost.Admin/Components/Pages/Shipments/ShipmentDetails.razor`, scan notes | Courier notes are rendered with `MarkupString`. A note containing `<img src=x onerror=...>` becomes an element. |

How each was caught, the evidence and the fix are in `SECURITY-FINDINGS.md` on the main branch, section "Vulnerability
demo branch". Only run this code on your own machine.

## Fixed

The commit after the vulnerable one puts both back the way the real branch has them:

- DEMO-01: the city is filtered with a LINQ `Where`, which EF Core sends as a SQL parameter (`@__city_0`). EF1002 no
  longer fires, and all four `InjectionTests` pass: the payloads match nothing.
- DEMO-02: the notes are written as `@(scan.Notes ?? "—")`, which Blazor HTML-encodes. The bUnit XSS test passes. The
  admin panel's CSP (`script-src 'self'`, no `'unsafe-inline'`) would also have stopped an inline `onerror` handler
  from running, but encoding is the fix; the CSP is the second line of defence.
