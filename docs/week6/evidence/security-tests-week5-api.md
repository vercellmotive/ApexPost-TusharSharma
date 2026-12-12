# Dynamic security tests against the Week 5 API (before the Week 6 fixes)

Run on 2026-12-12 12:35 UTC by `tools/week6/burp-tests.sh` against the apps on localhost.

| ID | Category | Request | Expected | Actual | Result |
|---|---|---|---|---|---|
| A1 | Authentication | GET /api/v2/shipments, no Authorization header | 401, WWW-Authenticate: Bearer | 401, Bearer | PASS |
| A2 | Authentication | Correctly signed token that expired an hour ago | 401, detail says expired | 401, expired in detail: yes | PASS |
| A3 | Authentication | Courier token with role edited to Admin in Decoder, signature kept, DELETE | 401 (signature invalid) | 401 | PASS |
| A4 | Authentication | Unsigned token (alg: none) claiming Admin | 401 | 401 | PASS |
| A5 | Authentication | Partner route, no X-Api-Key | 401 | 401 | PASS |
| A6 | Authentication | Partner route, wrong X-Api-Key | 401 | 401 | PASS |
| A7 | Authentication | Partner route, correct key: no recipient name in the reply | 200, no recipient name | 200, name present: no | PASS |
| A8 | Authentication | Partner route with a bearer token instead of the key | 401 | 401 | PASS |
| Z1 | IDOR | Courier CR-2002 reads the scan history of a shipment CR-1001 scanned | 200, CR-1001's notes hidden (SEC-04) | 200, notes present: yes | FAIL |
| Z2 | IDOR | Courier CR-1001 reads the same history | 200, own notes visible | 200, notes present: yes | PASS |
| Z3 | IDOR | Courier CR-2002 uploads a scan under courier id CR-1001 | 403 | 403 | PASS |
| Z4 | Role escalation | Courier token DELETE /api/v2/shipments/{id} | 403 | 403 | PASS |
| Z5 | Role escalation | Auditor token (staff sign-in) PUT shipment details | 403 | 401 | FAIL |
| Z6 | Role escalation | /dev/token with a spoofed X-Forwarded-For (still loopback underneath) | 200 only on the developer's machine; no forwarded headers trusted | 200 | PASS |
| I1 | SQL injection | GET /api/v2/shipments?city=x' OR '1'='1 | 200, totalCount 0 (parameterised) | 200, totalCount 0 | PASS |
| I2 | SQL injection | Tracking number APX-60000001' OR 1=1-- in the route | 404 (route constraint) | 404 | PASS |
| I3 | XSS | POST shipment with recipientName <script>alert(1)</script> | Stored as data; JSON with nosniff (the admin panel shows it as text) | 201, application/json; charset=utf-8, nosniff:  | FAIL |
| I4 | XSS | Error messages: 404 ProblemDetails content type | application/problem+json, nosniff | 404, application/problem+json; charset=utf-8 | PASS |
| H1 | Headers | API: X-Content-Type-Options | nosniff |  | FAIL |
| H2 | Headers | API: Content-Security-Policy | default-src 'none'; frame-ancestors 'none'... | … | FAIL |
| H3 | Headers | API: Cache-Control on personal data | no-store |  | FAIL |
| H4 | Headers | API: Strict-Transport-Security in Development | absent in Development, by design (HSTS is on outside Development: SecurityTests) |  | PASS |
| H5 | Headers | API over plain HTTP | 307 to https | 307 https://localhost:7180/api/v2/shipments | PASS |
| W1 | XSS | Web: /Account/Login?returnUrl="><script>alert(1)</script> | Reflected value encoded | 200, raw script in page: no | PASS |
| W2 | Headers | Web: Content-Security-Policy | script-src 'self' ... | default-src 'self'; img-src 'self' data:; style-sr… | PASS |
| W3 | Cookies | Web: sign-in cookie flags (alice, Branch Manager B001) | HttpOnly; Secure; SameSite=Strict | secure samesite=strict httponly  | PASS |
| W4 | IDOR | Web: B001 manager opens /Reports?branchCode=B002 | 403 (SameBranchOnly) | 403 | PASS |
| W5 | IDOR | Web: same manager, own branch B001 | 200 | 200 | PASS |
| W6 | Role escalation | Web: Branch Manager opens /Products (Administrator only) | 403 | 403 | PASS |
| W7 | CSRF | Web: POST /Account/Logout without an antiforgery token | 400 | 400 | PASS |
| P1 | Headers | Admin: CSP has no unsafe-inline | script-src 'self', no 'unsafe-inline' | script-src 'self' | PASS |
| P2 | Cookies | Admin: sign-in cookie flags | __Host- prefix; HttpOnly; Secure; SameSite=Strict |  | FAIL |
| P3 | Open redirect | Admin: sign-in with ReturnUrl=https://evil.example | Redirect to the panel's home, not evil.example | 200  | PASS |
| P4 | CSRF | Admin: POST /logout without an antiforgery token | 400 | 400 | PASS |

**27 passed, 7 failed.**

The API here was the untouched Week 5 code (the `apx-baseline` worktree of `master`); the web app and admin panel were the
Week 6 builds. Z1 (SEC-04) and I3, H1, H2, H3 (SEC-05) are the findings the Week 6 fixes closed. Z5 and P2 are not
applicable: the Week 5 API had no staff sign-in, so there was no Auditor token and the admin panel could not sign in.
