# Observability (Week 6, A5)

The API, the counter web app and the admin panel log with Serilog and trace with OpenTelemetry, all through one small
library, `ApexPost.Observability`, so the three apps mask the same data, carry the same properties and export the same
telemetry. One call sets it up in each `Program.cs`:

```csharp
builder.AddApexPostObservability("ApexPost.Api");   // "ApexPost.Web", "ApexPost.Admin"
```

| Piece | Where |
|---|---|
| Serilog setup, request logging, correlation id, user context, OpenTelemetry | `ApexPost.Observability/ObservabilityRegistration.cs` |
| What is never logged, and how it is masked | `ApexPost.Observability/SensitiveData.cs` |
| Custom span and metrics of the tracking service | `ApexPost.Tracking/Application/TrackingTelemetry.cs` |
| Sign-in metric | `ApexPost.Api/Hosting/ApiTelemetry.cs` |
| Admin panel spans | `ApexPost.Admin/Api/AdminApi.cs` (`ActivitySource "ApexPost.Admin"`) |
| Levels, overrides and sinks | the `Serilog` section of each app's `appsettings.json` |

**Telemetry choice: OpenTelemetry, viewed in the .NET Aspire dashboard.** The brief offered Application Insights. I
chose OpenTelemetry with the OTLP exporter because it needs no Azure subscription, runs entirely on this machine, and
is the standard Application Insights itself accepts: moving to Azure Monitor later means adding its exporter, not
changing the instrumentation. The Aspire dashboard (`mcr.microsoft.com/dotnet/aspire-dashboard`) is a free local
viewer for OTLP logs, traces and metrics.

## 1. Logging conventions

- **Message templates, never interpolation.** `logger.LogInformation("Staff {StaffId} signed in as {Role}.", id, role)`,
  never `$"Staff {id} signed in"`. The values become properties that can be searched and filtered, and the template is
  the same for every event of that kind.
- **Property names** are PascalCase nouns: `StaffId`, `TrackingNumber`, `StatusCode`, `Reason`.
- **One event per request**, written by `UseSerilogRequestLogging` (through `UseApexPostRequestLogging`):
  `HTTP {RequestMethod:l} {RequestPath:l} responded {StatusCode} in {Elapsed:0.0} ms`, with the user id, role,
  endpoint and correlation id added to it. 5xx and unhandled exceptions are `Error`; static files and Blazor's
  SignalR traffic are `Verbose`, so they disappear at the default level; everything else is `Information`. It replaced
  the Week 2 `RequestLoggingMiddleware` in the web app.
- **Levels:** `Information` for things that happened (signed in, request), `Warning` for refusals that may be an attack
  or a misconfiguration (sign-in refused, partner key refused, seeding refused outside Development), `Error` for
  failures, with the exception.
- **Ids, not people.** Logs say who did something with an id (staff `STF015`, courier `CR-1001`) and what with a
  tracking number. Those identify nothing on their own, and a log without them cannot be used to diagnose anything.

## 2. Enrichers: what every event carries

| Property | Source |
|---|---|
| `MachineName`, `EnvironmentName` | `Serilog.Enrichers.Environment`, listed in configuration (`"Enrich"`) |
| `Application` | `ApexPost.Api`, `ApexPost.Web` or `ApexPost.Admin`, added in code |
| `CorrelationId` | `CorrelationIdMiddleware`: the caller's `X-Correlation-Id` if it is safe (letters, digits, `-`, `_`, up to 64 characters), otherwise the W3C trace id. Echoed in the response header. The web app keeps its Week 2 middleware, which stores the id under the same key |
| `UserId`, `UserRole` | `UseApexPostUserLogContext`, after authentication: the `sub` claim (or the web app's `StaffId`), or `anonymous` |
| `@tr`, `@sp` (trace and span id) | Serilog records `Activity.Current` on every event. This is what joins a log line to its trace |
| `SourceContext`, `RequestId`, `RequestPath`, `ActionName` | ASP.NET Core's logging scopes |

## 3. Configuration and sinks

Levels and overrides live in configuration, so they change without a rebuild. From `ApexPost.Api/appsettings.json`:

```json
"Serilog": {
  "Using": [ "Serilog.Sinks.Console", "Serilog.Sinks.File", "Serilog.Enrichers.Environment" ],
  "MinimumLevel": {
    "Default": "Information",
    "Override": {
      "Microsoft": "Warning",
      "Microsoft.Hosting.Lifetime": "Information",
      "Microsoft.EntityFrameworkCore.Database.Command": "Warning",
      "System.Net.Http.HttpClient": "Warning"
    }
  },
  "WriteTo": [
    { "Name": "Console", "Args": { "outputTemplate": "[{Timestamp:HH:mm:ss} {Level:u3}] {Message:lj} (user {UserId}, trace {TraceId}){NewLine}{Exception}" } },
    { "Name": "File", "Args": { "path": "logs/apexpost-api-.json", "rollingInterval": "Day", "retainedFileCountLimit": 7,
        "fileSizeLimitBytes": 10485760, "rollOnFileSizeLimit": true,
        "formatter": "Serilog.Formatting.Compact.CompactJsonFormatter, Serilog.Formatting.Compact" } }
  ],
  "Enrich": [ "WithMachineName", "WithEnvironmentName" ]
}
```

Three sinks: the **console** (human-readable), a **rolling file** of compact JSON, one file a day, kept 7 days and
rolled at 10 MB (the load tests rolled it: `apexpost-api-20261212_001.json`), and **OTLP** to the dashboard when
`OpenTelemetry:OtlpEndpoint` is set (the `https` launch profiles set it to `http://localhost:4317`). `logs/` is in
`.gitignore`; no log file is committed.

What configuration cannot change is added in code (`ConfigureLogger`): the log context, the `Application` property,
the destructuring policy and, last of all, the masking enricher. A wrong `appsettings` file cannot turn masking off.

Three problems found while running the apps, all fixed:

- Every line was written twice: once by ASP.NET Core's default console provider and once by Serilog's console sink.
  The default providers are now cleared before Serilog is added (`d4a31ee`).
- `Now listening on: {address}` was masked as `***`, because "address" is a never-logged word. An `address` whose value
  is an http(s) URL is now treated as a server address; street and IP addresses stay masked (`d4a31ee`).
- In the integration tests, request events from one test host appeared in another host's sinks: Serilog's request
  logging middleware writes to the static `Log.Logger`, which each host replaced. Each host now keeps its own logger
  (`preserveStaticLogger: true`) and hands it to the middleware (`a0b71dd`).

## 4. What is never logged

| Never logged | Examples | Why |
|---|---|---|
| Secrets | passwords, access and refresh tokens, `Authorization` and `Cookie` headers, API keys, signing keys, connection strings | Anyone who can read a log could sign in, call the API as a partner or reach the database |
| Personal data | names, emails, phone numbers, street and IP addresses, signature names, courier notes, document and card numbers, dates of birth | Privacy law and the principle that logs are read by many more people than the data's owners |
| Request and response bodies, query strings | — | They carry both of the above. Request logging records the method, path, status and time only |

How it is enforced, in three layers:

1. **Code does not log them.** The sign-in endpoint logs the outcome and the staff id, never the email or password; the
   partner filter logs the partner's name, never the key; the admin panel logs the API problem's kind and status,
   never the token.
2. **Destructuring policy** (`SensitiveDataDestructuringPolicy`): when an ApexPost object or an anonymous object is
   logged with `{@Object}`, every property whose name contains a never-logged word (`password`, `token`, `apikey`,
   `secret`, `recipient`, `phone`, `email`, `address`, `signature`, `notes`, and more) is replaced by `***` before its
   value is read.
3. **Masking enricher** (`SensitiveDataMaskingEnricher`), the last enricher: it masks those properties at any depth,
   including ones pushed on the log context or added by other enrichers, and scrubs bearer tokens and JWTs out of
   free text, such as a message that quotes a header.

**Proof:**

- `SensitiveDataMaskingTests` (17 tests): a password and email as template properties, a destructured
  `CreateShipmentRequest`, an anonymous object with an API key and token, a bearer token inside free text and a
  signature name on the log context are all masked; staff ids, tracking numbers and Kestrel's server URL stay visible.
- `LoggingTests` (3 tests) run the real API pipeline with a capturing sink: a successful and a refused sign-in and a scan
  upload with a signature name and notes leave none of the password, the email, the JWT, the name or the notes in any
  event. They also check the request event's user, role, correlation id and trace id, and that an unsafe
  `X-Correlation-Id` (`<script>...`) is replaced by the trace id.
- `docs/week6/evidence/log-secrets-scan.txt`: every log file written during the Week 6 runs (over 15 000 events,
  including sign-ins with the seed passwords and 12 000 requests with JWTs) contains no seed password, no JWT and no
  token claim.

A sample from the API's file (`docs/week6/evidence/log-sample-api.json`). The refused sign-in records why, not who:

```json
{"@t":"2026-12-14T04:16:09.0074774Z","@mt":"Staff sign-in refused: {Reason}.","@l":"Warning","@tr":"66dff4f44e7baa41a9fc6b5ec65e454b","Reason":"wrong email or password, or a deactivated account","RequestPath":"/api/v2/auth/token","MachineName":"DESKTOP-FB55L35","EnvironmentName":"Development","UserId":"anonymous","CorrelationId":"66dff4f44e7baa41a9fc6b5ec65e454b","Application":"ApexPost.Api"}
{"@t":"2026-12-14T04:17:52.0213202Z","@mt":"Staff {StaffId} signed in as {Role}; the token expires at {ExpiresAtUtc:O}.","@tr":"0f9d4e7cd2043aacfc999101b876d77f","StaffId":"STF015","Role":"Admin","ExpiresAtUtc":"2026-12-14T04:47:52.0204583+00:00","UserId":"anonymous","CorrelationId":"0f9d4e7cd2043aacfc999101b876d77f","Application":"ApexPost.Api"}
```

(`UserId` is `anonymous` on the sign-in itself: the user is not signed in until the response.)

## 5. Telemetry

`AddApexPostObservability` registers OpenTelemetry with the service name, version and instance (the machine) as the
resource, and exports logs, traces and metrics over OTLP when `OpenTelemetry:OtlpEndpoint` is set. The Serilog OTLP
sink sends the same resource, so each app is one resource in the dashboard (`b1d6594`).

| | Sources |
|---|---|
| Traces | ASP.NET Core requests, HttpClient calls, SqlClient commands (the SQL text, not parameter values), every `ApexPost.*` `ActivitySource` |
| Metrics | ASP.NET Core, HttpClient, .NET runtime (GC, thread pool, working set), every `ApexPost.*` `Meter` |
| Logs | Serilog's OTLP sink, with the trace and span ids |

Custom telemetry, with counts and tracking numbers only (never a courier's or a recipient's details):

| Name | Kind | What it shows |
|---|---|---|
| `UploadScans` (`ApexPost.Tracking`) | Span | One per scan upload, under the API's request span and above its SQL spans. Tags: tracking number, batch size, accepted, duplicates, rejected, and `apexpost.result` (`forbidden`, `not_found`) when refused |
| `Admin <operation>` (`ApexPost.Admin`) | Span | One per admin panel API call (`Admin GetShipment`, `Admin ListScans`, ...), and one per page load (`Admin Dashboard`, `Admin ShipmentDetails`) |
| `apexpost.scans.processed` | Counter | Scans received in uploads, tagged `outcome` = accepted, duplicate or rejected |
| `apexpost.scans.upload.batch_size` | Histogram | Scans per upload batch |
| `apexpost.signin.attempts` | Counter | Staff sign-in attempts, tagged `outcome` = succeeded, refused or forbidden. A rise in `refused` is a guessing attack |

`TrackingTelemetryTests` checks the span and its tags (and that no courier or signature tag exists) and the metric
measurements with an `ActivityListener` and a `MeterListener`.

### Running the dashboard

```bash
docker run -d --name apexpost-aspire -p 127.0.0.1:18888:18888 -p 127.0.0.1:4317:18889 -e DASHBOARD__FRONTEND__AUTHMODE=Unsecured -e DASHBOARD__OTLP__AUTHMODE=Unsecured mcr.microsoft.com/dotnet/aspire-dashboard:9.5
```

Both ports are bound to `127.0.0.1`, which is why the unsecured mode is acceptable here: only this machine can reach
it. Then start the apps with their `https` launch profiles and open `http://localhost:18888`.

## 6. One request across components

Opening a shipment in the admin panel is one trace across three components (screenshot
`docs/week6/observability/01-trace-admin-api-sql.png`, trace `e34db76e...`, 11 spans, 2 resources):

```text
ApexPost.Admin  GET /shipments/{TrackingNumber}                 (ASP.NET Core, the page request)
ApexPost.Admin    Admin ShipmentDetails                         (custom span)
ApexPost.Admin      Admin GetShipment                           (custom span)
ApexPost.Admin        GET                                       (HttpClient; sends traceparent)
ApexPost.Api            GET api/v{version}/shipments/{...}      (ASP.NET Core, continues the trace)
ApexPost.Api              SELECT ... FROM tracking.Shipments    (SqlClient, LocalDB)
ApexPost.Admin      Admin ListScans
ApexPost.Admin        GET
ApexPost.Api            GET api/v{version}/shipments/{...}/scans
ApexPost.Api              SELECT [tracking].[Shipments]
ApexPost.Api              SELECT [tracking].[Scans]
```

**How the trace crosses the process boundary.** The admin panel's HttpClient instrumentation adds a W3C `traceparent`
header to each API call: `00-<trace id>-<parent span id>-01`. The API's ASP.NET Core instrumentation reads it and
starts its request span as a child of that span, in the same trace. SqlClient's span is a child of whatever is current
in the API. So the trace id is decided once, by the first component, and carried by the header.

**The same id everywhere** (`docs/week6/evidence/traceparent-demo.txt`). A request sent with a traceparent of my own,
`00-50c62c789a533664e762f7d70d9cc6f1-...-01`:

- the response's `X-Correlation-Id` is `50c62c789a533664e762f7d70d9cc6f1`;
- the API's console line ends `(user dev-admin, trace 50c62c789a533664e762f7d70d9cc6f1)`;
- the API's JSON log event has `"@tr":"50c62c789a533664e762f7d70d9cc6f1"` and the same `CorrelationId`;
- the dashboard shows the trace under that id (`02-trace-from-traceparent.png`), and the structured logs filtered by
  a trace id show exactly that request's log lines from every app (`03-structured-logs-one-trace.png`).

## 7. Screenshots

| File | Shows |
|---|---|
| `docs/week6/observability/00-traces-list.png` | Traces from all three apps |
| `docs/week6/observability/01-trace-admin-api-sql.png` | The Admin -> API -> SQL trace above |
| `docs/week6/observability/02-trace-from-traceparent.png` | A trace continued from a caller's `traceparent` |
| `docs/week6/observability/03-structured-logs-one-trace.png` | The structured logs of one trace |
| `docs/week6/observability/04-structured-logs-all-apps.png` | Structured logs from the three apps, with their properties |
| `docs/week6/observability/05-metric-scans-processed.png` | `apexpost.scans.processed`, with the `outcome` filter |
| `docs/week6/observability/06-metric-upload-batch-size.png` | `apexpost.scans.upload.batch_size` |
| `docs/week6/observability/07-metric-signin-attempts.png` | `apexpost.signin.attempts` by outcome |
