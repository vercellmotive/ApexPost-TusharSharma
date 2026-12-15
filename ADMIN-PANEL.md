# ApexPost Admin panel (Week 6, Part B)

`ApexPost.Admin` is a Blazor Web App for back-office staff to manage shipments without calling the API by hand. Its only
backend is the ApexPost API: it has no database, no connection string, no reference to Infrastructure or EF Core, and
no secret of its own. It calls the API through the Week 4 typed client (`ApexPost.Client`, generated with NSwag from
`contracts/v2.json`).

Run it with the API (README, "Week 6: admin panel"), then open `https://localhost:7190`. Screens:
`docs/week6/admin/01-...png` to `17-...png`.

## 1. Decisions

| Decision | Choice | Why |
|---|---|---|
| Hosting model | Blazor Web App, **Interactive Server** render mode, prerendered | The API token never reaches the browser: it stays on the server, in the circuit. With WebAssembly the token would have to live in the browser (memory or storage), where any script injected into the page could read it. Server also starts instantly and the typed client runs unchanged. The cost is a SignalR connection per user, which is fine for a small back office |
| Login page | Static server rendering (`[ExcludeFromInteractiveRouting]`), a normal form POST | Signing in sets a cookie, which needs a real HTTP response. The form posts with an antiforgery token, and the password field is never rendered back |
| Session | ASP.NET Core cookie authentication; the API's JWT is a claim inside the encrypted cookie | The browser holds one HttpOnly, Secure, SameSite=Strict cookie with the `__Host-` prefix (no domain, path `/`, HTTPS only). Data Protection encrypts it, so the token is never visible to the browser or to script |
| Sign-in | The API's new `POST /api/v2/auth/token`, with the Week 3 staff accounts | The brief asks for "a simple login using the API's JWT". `/dev/token` is a development shortcut with no password. Administrators get the Admin role; Auditors get a read-only Auditor role; counter staff get 403 |
| API access | `AdminApi`: a typed client per call, around a fresh `HttpClient` from `IHttpClientFactory`, with the user's token | A token is never put on a shared client. An expired token is never sent. Every call becomes a span in the trace |
| Component library | Plain Bootstrap 5 (from the template) | No extra dependency to keep up to date or review for this week's security work. The panel needs tables, forms, alerts, badges and a modal, which Bootstrap has. MudBlazor or Radzen would add value for grids with sorting and inline editing, which the API does not support anyway |
| Paging and filters | In the URL (`/shipments?page=2&status=InTransit&city=Perth&size=50`) | Bookmarkable and shareable, the browser's back button works, and the pager is plain links |
| Data on prerender | `[PersistentState]` on every page that loads data | Otherwise every visit calls the API twice: once for the prerender, once for the circuit (DEBUGGING-LOG investigation 2) |
| Validation | DataAnnotations on the form model, mirroring the API's rules, plus the API's answer | Most mistakes are caught before a request, but the API decides: its ValidationProblemDetails messages appear under the same fields |
| Content Security Policy | `script-src 'self'; style-src 'self'`, no `'unsafe-inline'`, `frame-ancestors 'none'` | A second line of defence against XSS. The template's inline `onclick` and import map were removed to make that possible |

## 2. Structure

```text
ApexPost.Admin/
  Program.cs                      Observability, services, pipeline (three lines)
  Hosting/AdminHosting.cs         Services, cookie auth, policies, pipeline, security headers
  Auth/AdminSession.cs            Roles, policies, claims; expiry rules; the revalidating state provider
  Auth/AdminSignIn.cs             Sign-in through the API, the cookie principal, safe return URLs, POST /logout
  Api/AdminApi.cs                 The only path to the API
  Api/ApiProblem.cs               ApiProblem, ApiResult<T>, ApiErrorMapper
  Forms/ShipmentForm.cs           The create and edit model; display helpers
  Components/
    App.razor, Routes.razor       Render modes; AuthorizeRouteView with RedirectToLogin
    Layout/                       MainLayout (user, role, session end, sign-out), NavMenu, AuthLayout
    Pages/                        Login, Home (dashboard), AccessDenied, NotFound, Error
    Pages/Shipments/              ShipmentList, ShipmentDetails (with scans), ShipmentCreate, ShipmentEdit
    Shared/                       ApiPageBase, ProblemAlert, ApiValidationErrors, ShipmentTable, ShipmentFields,
                                  Pager, StatusBadge, JourneyTracker, ConfirmDialog, RedirectToLogin, Loading
```

Pages that call the API inherit `ApiPageBase`. Its `Accept(result)` keeps a failed call's problem for `ProblemAlert`, and
handles the one problem a page cannot show (an expired session) by sending the user to sign in again.

## 3. Login, protected routes, logout and token expiry (B1)

**Sign-in.** The login form posts the email and password. `AdminSignIn` calls `POST /api/v2/auth/token` and builds the
cookie principal from the answer: the staff id (read from the token's `sub`), the display name, the roles, the token and
its expiry. The cookie's `ExpiresUtc` is the token's expiry, with no sliding renewal. The password is never stored, logged
or written back into the page. The return URL is honoured only if it is a path of this app (`ReturnUrls.IsLocal`), so the
login page cannot be used to send someone to another site.

**Protected routes.** Every page in `Components/Pages` needs the `AdminPanel` policy (Admin or Auditor) through
`Pages/_Imports.razor`; only Login, Error, NotFound and AccessDenied are `[AllowAnonymous]`. Create and edit also need
the `CanEdit` policy (Admin). The checks happen in two places:

- a normal HTTP request is checked by the authorization middleware, so an anonymous request is redirected to
  `/login?ReturnUrl=...` and an Auditor opening `/shipments/new` is sent to `/access-denied`;
- an in-app navigation is checked by `AuthorizeRouteView`, which shows `RedirectToLogin` instead of the page.

Buttons the role cannot use are not shown (`AuthorizeView Policy="CanEdit"`), but the API decides: an Auditor token gets
403 from every write endpoint whatever the panel shows.

**Logout.** The *Sign out* button is a form that POSTs to `/logout` with an antiforgery token. The endpoint deletes the
cookie, and with it the panel's only copy of the token, then redirects to `/login?reason=signed-out`. A POST without the
token gets 400. A JWT cannot be revoked, so staff tokens are short-lived (30 minutes) instead.

**How the panel handles an expired token.** Three checks, so the user is never left on a page that silently fails:

1. **Any HTTP request** (navigation, refresh): the cookie handler's `OnValidatePrincipal` (`AdminSession.RejectExpiredAsync`)
   rejects a cookie whose token has expired and signs out, so the request is redirected to the login page.
2. **An open interactive page:** the circuit read the cookie once, when it started, so `TokenExpiryAuthenticationStateProvider`
   checks the expiry every 15 seconds. When it has passed, the user becomes anonymous in the circuit,
   `AuthorizeRouteView` replaces the page with `RedirectToLogin`, and the login page says *"Your session has expired.
   Sign in again to continue."*, then sends the user back to the same page after signing in.
3. **Any API call:** `AdminApi` checks the expiry before sending and does not send an expired token. If the API still
   answers 401 (its clock, or a changed signing key), the page sends the user to `/login?reason=expired&ReturnUrl=...`,
   and the login page deletes the old cookie first.

Screens: `01-login-redirect.png`, `13-signed-out.png`, `16-session-expired.png`, `15-auditor-access-denied.png`.

## 4. CRUD against the API (B2)

The API exposes shipments (list, read, create, replace details, change status, delete), their scan history (read) and
scan uploads (couriers only), and a partner route that uses an API key.

| Operation | API call | Panel |
|---|---|---|
| Read: list | `GET /api/v2/shipments?page&pageSize&status&city` | `/shipments`: status and city filters, 10, 20 or 50 per page, pager (`04`, `05`) |
| Read: summary | The same endpoint, one call per status with a page size of 1 (`totalCount`) | Dashboard `/`: counts by status and the latest shipments (`03`) |
| Read: details | `GET /api/v2/shipments/{trackingNumber}` | `/shipments/{trackingNumber}`: shipment, recipient, latest scan, journey (`06`) |
| Read: scans | `GET /api/v2/shipments/{trackingNumber}/scans` | The scan history table on the details page. Admin sees signature names and notes; an Auditor sees them hidden, as the API returns them (SEC-04) (`06`, `14`) |
| Create | `POST /api/v2/shipments` | `/shipments/new` (Admin) (`07`, `08`) |
| Update | `PUT /api/v2/shipments/{trackingNumber}` | `/shipments/{trackingNumber}/edit` (Admin); tracking number and origin are read-only because the API does not change them (`12`). *Edit details* is not offered for a closed (Delivered or Failed) shipment, which the API would refuse with 409 |
| Delete | `DELETE /api/v2/shipments/{trackingNumber}` | *Delete* on the details page, with a confirmation dialog (Admin) (`09`). Offered only while the shipment is in Created, the one status the API deletes; otherwise the page says why instead (`10`) |
| Change status | `PATCH .../status` | Not offered, by design. The Week 5 contract allows status changes and scan uploads to Courier tokens only, and the Week 5 test `SecurityTests.StatusAndScanWrites_ByRole_OnlyCourierSucceeds` requires Admin and Auditor tokens to get 403. Giving the panel this operation would mean widening an API rule the brief says to keep, so couriers move shipments along from their app. The details page shows the journey and says so |
| Upload scans | `POST .../scans` | Not offered: only a courier's device uploads its own scans |
| Partner tracking | `GET /api/v2/partner/...` | Not offered: it is for partner systems with an API key, and returns less than the panel already shows |

## 5. API errors and usability (B3)

`ApiErrorMapper` turns what the typed client throws into an `ApiProblem`: a kind, the API's title and detail
(ProblemDetails), the field errors (ValidationProblemDetails) and the trace id. `ProblemAlert` shows it, always as
encoded text, with a plain headline, the API's own explanation, and `HTTP <status> · <title> · trace <id>` to quote
when reporting a problem.

| Answer | What the user sees |
|---|---|
| 400 ValidationProblemDetails | "Some fields need attention." Each message under its field (`ApiValidationErrors` matches `recipientPhone` to `RecipientPhone`) and in the summary; messages for fields the form does not have go to the summary. A field's server message clears when the user edits that field (`07`) |
| 401 | Sent to sign in again, with the page to come back to; nothing is lost but the unsaved form |
| 403 | "You do not have permission to do that." with the API's reason. On the login page: the API's text for counter staff (`17`) |
| 404 | A "not found" panel with the tracking number and a link back to the list (`11`) |
| 409 | "That change is not possible right now." with the API's reason: a closed shipment, a shipment past Created, or a taken tracking number, which is also shown on the tracking number field (`08`). Status names in the API's text are written as words ("in transit", not `InTransit`). A 409 on Delete can still happen when a courier picks the shipment up while the page is open; the page then reloads the shipment, shows the reason and stops offering Delete (`10` shows the result) |
| 429 | "Too many requests. Wait a minute and try again." |
| 5xx | "The API could not complete the request..." with the trace id |
| No answer | "The ApexPost API cannot be reached." (connection refused, or no answer within `ApexPostApi:TimeoutSeconds`) |

Usability details: every form shows field errors next to the fields; buttons say what they do ("Create shipment",
"Delete shipment") and are disabled while a request is running; actions the API would refuse are not offered, and the
page says why;
dates are shown in UTC with the zone named; success messages appear after create, edit and delete; the top bar shows who is
signed in, the role and when the session ends.

## 6. Tests

| Test class | Kind | Count | What it covers |
|---|---|---|---|
| `IntegrationTests/Admin/AdminPanelTests` | The real panel and the real API pipeline, in process | 18 | Redirect to login; sign-in sets a strict cookie; wrong password, counter staff (403), open-redirect attempts; list, filter, details with scans as Admin and as Auditor; 404; Auditor sent to access denied; token expiry redirects; logout with and without an antiforgery token; CSP and headers; the panel references no database or Infrastructure assembly |
| `UnitTests/Admin/AdminComponentTests` | bUnit, with a stub API | 23 | Create: 201 with the bearer token, 400 field errors, 409 duplicate, 401, an expired token never sent, client-side validation; details: no Delete or Edit for shipments past Created or closed (every such status), delete 409 when the shipment was picked up meanwhile, delete 204, Auditor without buttons, script in names and notes shown as text; edit 409; `ProblemAlert` encoding and styles; `RedirectToLogin` |
| `UnitTests/Admin/AdminLogicTests` | Unit | 58 | Return URLs, session expiry, revalidation, the cookie principal, error mapping for every status, field matching, form mapping, display, status names in API messages, the panel's Delete and Edit rules checked against the tracking domain's `CanBeDeleted` and `IsClosed` for every status, `[PersistentState]` on every data page |

## 7. Known limits

- A JWT cannot be revoked (SEC-14). Short lifetimes are the mitigation until a real identity provider with refresh tokens
  replaces staff sign-in.
- Sign-in attempts are rate limited per caller address, and every panel user reaches the API from the panel's server, so
  the limit is shared (SEC-15).
- The dashboard makes seven list calls (one per status). The API has no summary endpoint; one would turn them into one
  query if the dashboard became slow.
