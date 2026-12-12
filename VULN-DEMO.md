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
