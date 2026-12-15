# Mobile security: the courier app (Week 6)

The courier app (`ApexPost.Courier`, .NET MAUI, with its logic in `ApexPost.Courier.Core` and its offline store in
`ApexPost.Courier.Offline`) runs on a phone that leaves the building, loses its signal and can be lost or stolen. This
file says what it protects, against whom, and how each protection is tested. SEC-03 in SECURITY-FINDINGS.md is the
Week 6 fix; the rest was built in Week 4 and reviewed again this week.

## 1. Threats

| Threat | Example |
|---|---|
| Lost or stolen device | Someone copies the app's data folder off an unlocked or rooted phone |
| Backups | The app's data restored onto another device, or read from a cloud backup |
| The network | Public Wi-Fi or a compromised router reads or changes requests |
| Other apps and logs | Another app, or a support engineer reading logs, sees the token or a recipient's details |
| A leaked token | Someone with a courier's token uploads scans as them, or as someone else |

## 2. Controls

| Area | Control | Where | Tested by |
|---|---|---|---|
| Access token | Stored only in MAUI `SecureStorage`: the Keychain on iOS and Mac Catalyst, the Android Keystore, DPAPI on Windows. Never in Preferences, a file or a log. A value that cannot be decrypted (restored onto a new device) is deleted, and the courier signs in again | `ApexPost.Courier/Services/PlatformServices.cs` (`SecureStorageTokenStore`) | Week 4 `ApiClientTests` (the token never appears in the log) |
| A rejected token | On a 401 the stored token is cleared and the app goes to the Login page | `ApexPost.Courier.Core/Auth/AuthHeaderHandler.cs` | `CourierAppEndToEndTests` |
| **Offline scans (SEC-03, Week 6)** | The recipient's signature name and the courier's notes are encrypted with AES-256-GCM before they are written, one random 96-bit nonce per value, with the document id and field name as associated data | `ApexPost.Courier.Offline/Storage/FieldProtection.cs`, `ScanDocumentMapper.cs` | `AesGcmFieldProtectorTests` (10), `FieldEncryptionTests` (4), `DocumentModelTests` |
| The field key | A 256-bit key made on the device the first time and kept in `SecureStorage`, never in the database folder. The harness (a desktop tool) keeps its key in a DPAPI-protected file outside its data folder | `SecureStorageFieldKey` in `PlatformServices.cs`; `ApexPost.Courier.Offline.Harness/HarnessFieldKey.cs` | — |
| No plain-text path | `CourierDatabase` refuses to open without a field protector, so no code path can store those fields in plain text by forgetting to set one | `CourierDatabase.cs` | `FieldEncryptionTests.Open_NoFieldProtector_RefusesToOpen` |
| Backups | `android:allowBackup="false"`, `fullBackupContent="false"`, and `data_extraction_rules.xml` excluding every domain from cloud backup and device transfer | `Platforms/Android/AndroidManifest.xml`, `Resources/xml/data_extraction_rules.xml` | Manifest review |
| Transport | HTTPS only: every API address in `appsettings.json` is `https://`. The development certificate is trusted only in Debug builds, only for `localhost`, `127.0.0.1` and `10.0.2.2` (the emulator's name for the developer's machine), and only for a certificate issued to `CN=localhost` | `Services/DevelopmentCertificate.cs` (`#if DEBUG`) | Week 4 review |
| Release builds | The "Get development token" button, the courier-id box and the `/dev/token` client code exist only in Debug builds | `LoginViewModel`, `ApexApiClient` (`#if DEBUG`) | Week 4 review |
| Logs | Logs record the method, path, status, retries and circuit changes, never a token, an API key or a request body | `ApexPost.Courier.Core` | `ApiClientTests` |
| Server side | A courier token can upload only scans recorded under its own courier id (403 otherwise), and since Week 6 can read signature names and notes only on its own scans (SEC-04) | API | `SecurityTests`, `Week6SecurityTests`, dynamic tests Z1 to Z3 |

### How the field encryption works

`ScanDocumentMapper` is the only place a scan becomes a Couchbase document. On the way in it calls
`protector.Protect(value, "<document id>|<field name>")`; on the way out, `Unprotect`. The stored text is `enc:v1:`
followed by base64 of nonce, ciphertext and tag. GCM's tag detects any change to the stored value, and the associated
data detects a value moved to another scan or field: both fail to decrypt rather than show the wrong person's name.
Location, scan type, times and status stay in plain text, because the app's queries filter and sort on them and they are
not personal on their own.

Before Week 6 the signature name was readable in the database files: `docs/week6/evidence/sec03-baseline-plaintext-on-disk.txt`
is the same file-level check failing on the Week 5 code. `FieldEncryptionTests` now closes the database and searches
every file in the folder, byte by byte, for the signature name and the notes, and opens the folder with plain Couchbase
Lite to check that both fields start with `enc:v1:`.

A value written by the Week 4 app, without the `enc:v1:` prefix, is still read as it is, and is encrypted the next time
the scan is saved. Uploaded scans leave the device through HTTPS and the API.

### If the key is lost

The key and the database live and die together: both are app data, and neither is backed up. Uninstalling the app
removes both. A restore cannot bring the database back without its key, because backups are off. If the key alone
were ever unreadable (for example, the Keystore reset by the system), reading a scan with an encrypted field would throw
`InvalidDataException` and those scans would have to be cleared from the device. This is not handled gracefully in the
app yet; it is a known limit, not a tested path.

## 3. Not done, and why

| Control | Decision |
|---|---|
| Encrypting the whole database file | Couchbase Lite Community Edition cannot; the Enterprise Edition can (`DatabaseConfiguration.EncryptionKey`). Field encryption covers the personal fields, which is what matters if the file is copied |
| Certificate pinning | Not added. The API is reached over HTTPS with the platform's certificate checks. Pinning would stop a man in the middle with a trusted but wrong certificate (for example a corporate proxy CA), but every certificate renewal would then need an app release, and a mistake would lock every courier out at once. For a company-managed fleet, a mobile device management profile is the better place for that decision |
| Root and jailbreak detection | Not added. It is easy to bypass and does not protect the data on its own; the encryption above does not depend on the device being intact |
| Screenshot protection (Android `FLAG_SECURE`) | Not added. The screens show only the courier's own scans, which they are entitled to see |
| Biometric unlock of the token | Not added. A courier signs in at the start of a shift; the device lock screen protects the Keychain and Keystore |

## 4. What changed in Week 6

- SEC-03: signature names and notes are encrypted on the device (`4335e8e`).
- SEC-04: a courier sees other couriers' notes and signature names as `null` (`a26c001`).
- The MAUI app was built for Windows after the change (`dotnet build -f net10.0-windows10.0.19041.0`, 0 warnings). It
  was not run on a phone or an emulator this week.
