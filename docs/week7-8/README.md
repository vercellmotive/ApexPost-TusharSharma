# Weeks 7 and 8: screenshots

Every picture is `ApexPost.Branch` running against the live API v2 on the same computer, on 22 December 2026, with
fictional data. The API ran in Development on the addresses in [README.md](../../README.md#1-start-the-api).

- **Windows** is the Debug build on Windows 11.
- **Android** is the Release build on the Android emulator (Pixel 7, Android 16, screen set to 720 × 1600). The emulator was
  paused at times, so its clock runs behind the API's.

## Every screen, light and dark

| Screen | Windows, light | Windows, dark | Android, light | Android, dark |
|---|---|---|---|---|
| Sign-in | [open](windows/light-01-sign-in.png) | [open](windows/dark-01-sign-in.png) | [open](android/light-01-sign-in.png) | [open](android/dark-01-sign-in.png) |
| Dashboard | [open](windows/light-02-dashboard.png) | [open](windows/dark-02-dashboard.png) | [open](android/light-02-dashboard.png) | [open](android/dark-02-dashboard.png) |
| Shipments | [open](windows/light-03-shipments.png) | [open](windows/dark-03-shipments.png) | [open](android/light-03-shipments.png) | [open](android/dark-03-shipments.png) |
| Details, overview | [open](windows/light-04-details-overview.png) | [open](windows/dark-04-details-overview.png) | [open](android/light-04-details-overview.png) | [open](android/dark-04-details-overview.png) |
| Details, scan history | [open](windows/light-05-details-scan-history.png) | [open](windows/dark-05-details-scan-history.png) | [open](android/light-05-details-scan-history.png) | [open](android/dark-05-details-scan-history.png) |
| New shipment | [open](windows/light-06-new-shipment.png) | [open](windows/dark-06-new-shipment.png) | [open](android/light-06-new-shipment.png) | [open](android/dark-06-new-shipment.png) |
| Edit shipment | [open](windows/light-07-edit-shipment.png) | [open](windows/dark-07-edit-shipment.png) | [open](android/light-07-edit-shipment.png) | [open](android/dark-07-edit-shipment.png) |
| Settings | [open](windows/light-08-settings.png) | [open](windows/dark-08-settings.png) | [open](android/light-08-settings.png) | [open](android/dark-08-settings.png) |
| Flyout | always open, in every picture | always open, in every picture | [open](android/light-09-flyout.png) | [open](android/dark-09-flyout.png) |

The Android pictures in the dark theme, and the first two and the flyout in the light one, were taken again after the status
bar began to follow the theme.

## Columns follow the window's width (Windows)

The same pages at the narrowest window, at the start size (in the table above) and at 1600 wide:

| Page | 760 wide | 1600 wide |
|---|---|---|
| Dashboard | [open](windows/width-narrow-dashboard.png): 2 cards a row | 3 cards a row, as at the start size |
| Shipments | [open](windows/width-narrow-shipments.png): 1 column | [open](windows/width-wide-shipments.png): 3 columns |

## What the API refused

| Case | How it was made | Windows | Android |
|---|---|---|---|
| **400** validation, next to the fields | New shipment with phone `12` and weight `99` | [open](windows/error-400-validation.png) | [open](android/error-400-validation.png) |
| 400 branch | New shipment with the typed branch code `B999` | [open](windows/error-400-unknown-branch.png) | [open](android/error-400-unknown-branch.png) |
| **409** duplicate | New shipment with a tracking number that exists | [open](windows/error-409-duplicate-tracking-number.png) | [open](android/error-409-duplicate-tracking-number.png) |
| 409 delete | Delete a delivered shipment | [open](windows/error-409-delete-not-allowed.png) | [open](android/error-409-delete-not-allowed.png) |
| **403** role | The administrator changes a status, which the API allows couriers only | [open](windows/error-403-status-needs-courier.png) | [open](android/error-403-status-needs-courier.png) |
| 403 role | The auditor saves a new shipment | [open](windows/error-403-auditor-cannot-create.png) | [open](android/error-403-auditor-cannot-create.png) |
| **Session expired** | The API ran with `Jwt__AccessTokenMinutes=1`; Refresh after the token had expired got a real 401 | [open](windows/session-expired.png) | [open](android/session-expired.png) |
| 401 on sign-in | A wrong password | [open](windows/error-401-wrong-password.png) | [open](android/error-401-wrong-password.png) |
| 404 | The shipment was deleted through the API while it was open in the app | [open](windows/error-404-deleted-by-someone-else.png) | [open](android/error-404-deleted-by-someone-else.png) |
| 429 | An eleventh sign-in within a minute | [open](windows/error-429-too-many-sign-ins.png) | [open](android/error-429-too-many-sign-ins.png) |
| No connection | The API was stopped. After it was started again, **Retry** signed in | [open](windows/error-network-server-unreachable.png) | [open](android/error-network-server-unreachable.png) |
| 500 | Not staged: the first sign-in after LocalDB had gone to sleep | [open](windows/error-500-server-fault-with-retry.png) | not seen |
| Asking before a delete | Delete on the edit page | [open](windows/delete-confirmation.png) | [open](android/delete-confirmation.png) |

## Flows run on both platforms

Sign in; dashboard; list, next page, search by city, an empty result; details and scan history; create, edit and delete a
shipment (`APX-70000020` on Windows, `APX-70000040` on Android); theme switch; sign out. After each change the list or the
details page showed the new data from the API.

The Windows pictures in the second table, except *no connection* and *session expired*, were taken before the title bar got
its themed colour. Nothing else on those screens changed.
