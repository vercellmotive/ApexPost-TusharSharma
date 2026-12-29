# Week 9: screenshots and a recording

Every picture is `ApexPost.Branch` running against the live API v2 on the same computer, with fictional data. They were taken
with scripts on 26 December 2026, and on 28 December 2026 the ones of the pages that changed after the review. None is from a real
phone.

- **Android** is the Release build on the Android emulator (Pixel 7, Android 16, screen set to 720 × 1600). The labels were on the
  wall of the emulator's virtual camera room, and the app read them live. The position, 18.5204° N, 73.8567° E, is made up
  (`adb emu geo fix`). The emulator draws the camera picture without a graphics card, so the reading times in the pictures are
  much longer than on a phone.
- **Windows** is the Debug build on Windows 11. Windows gives the real position of the computer, so the position and the distances are
  covered with grey in those pictures.
- In a few of the older pictures the message of a form is not at the top of a scrolled form. It is now.

## The recording

[`recording-emulator.mp4`](recording-emulator.mp4) (75 seconds, no sound) is one run through the counter's work on the Android emulator:
scan a label, its details, the intake with photo, condition and position, the details again with that intake, then a bag with three
scans and its summary. Two labels stay in view a little too long, and the bag refuses them the second time.

The run took seven minutes, because the emulator draws the camera picture without a graphics card. The video leaves out most of the
waiting: it keeps every change of the screen, in order, and shortens the time between two changes. The times on the pages themselves,
such as "Read in 15.31 s", are the emulator's and say nothing about a phone.

## The seven use cases on Android

| Use case | Light | Dark |
|---|---|---|
| **UC1** The scanner | [open](android/light-uc1-scanner.jpg) | [open](android/dark-uc1-scanner.jpg) |
| A label in the frame, then found, then its details | [in the frame](android/light-uc1-preview.jpg), [found](android/light-uc1-found.jpg), [details](android/light-uc1-details.png) | |
| A number that no shipment has: Create shipment | [open](android/light-uc1-create-shipment.jpg) | [open](android/dark-uc1-create-shipment.jpg) |
| New shipment with that number filled in | | [open](android/dark-uc1-new-shipment.png) |
| A QR code that is not a parcel: its content is shown | [open](android/light-uc1-other-code.jpg) | |
| The torch switched on | [open](android/light-uc1-torch.jpg) | |
| **UC2** Intake with photo, condition and location | [photo](android/light-uc2-photo.png), [condition and location](android/light-uc2-intake.png) | [open](android/dark-uc2-intake.jpg) |
| The intake on the details page, with Save photo | [open](android/light-uc2-details-intake.jpg), [after saving](android/light-uc2-photo-saved.jpg) | [open](android/dark-uc2-details-intake.jpg) |
| **UC3** A parcel added to the bag | [open](android/light-uc3-added.jpg) | [open](android/dark-uc3-added.jpg) |
| A duplicate refused | [open](android/light-uc3-duplicate.jpg) | [open](android/dark-uc3-duplicate.jpg) |
| An unknown number refused | [open](android/light-uc3-unknown.jpg) | |
| The bag is full (limit 2, from Settings) | | [open](android/dark-uc3-full.jpg) |
| The bag, grouped, and empty | [grouped](android/light-uc3-bag.jpg), [empty](android/light-uc3-empty.png) | |
| The summary | [open](android/light-uc3-summary.png) | [open](android/dark-uc3-summary.png) |
| **UC4** The label. Both codes were read back from these pictures | [open](android/light-uc4-label.png) | [open](android/dark-uc4-label.png) |
| **UC5** The preview of [`samples/shipments.csv`](../../samples/shipments.csv) | [valid rows](android/light-uc5-preview.jpg), [rows that are not valid](android/light-uc5-invalid.jpg) | [open](android/dark-uc5-preview.jpg) |
| The import on its way | [open](android/light-uc5-progress.jpg) | [open](android/dark-uc5-progress.jpg) |
| Cancelled during a call: that row has no answer, the next was not sent | | [open](android/dark-uc5-cancelled.jpg) |
| Stop at the first error: it ended at line 5 | [open](android/light-uc5-stopped.jpg) | |
| The result, with the API's 409 and 400 at their rows | [open](android/light-uc5-result.jpg) | [open](android/dark-uc5-result.jpg) |
| **UC6** The branches by distance, with the details of one | [open](android/light-uc6-branches.jpg) | [open](android/dark-uc6-branches.jpg) |
| **UC7** The summary of the day | [open](android/light-uc7-report.png) | [open](android/dark-uc7-report.png) |
| Saved as CSV | [message](android/light-uc7-saved.png), [the file](android/intake-2026-12-26.csv) | |

The shipments that the imports created were deleted again after the pictures. For the pictures of the import on its way and of Cancel, a
small proxy passed each creation on to the API three seconds late.

## Permissions on Android

| Step | Camera | Location |
|---|---|---|
| Android asks, when the feature is first used | [light](android/light-permission-camera-question.png), [dark](android/dark-permission-camera-question.png) | [light](android/light-permission-location-question.jpg), [dark](android/dark-permission-location-question.jpg) |
| The question was closed without an answer: not a refusal, so the app may ask again | [dark](android/dark-permission-camera-closed.png) | |
| Refused once: Retry and Open settings | [light](android/light-permission-camera-refused.png), [dark](android/dark-permission-camera-refused.png) | [light](android/light-permission-location-refused.png), [dark](android/dark-permission-location-refused.jpg) |
| The app explains why, before Android asks again | [light](android/light-permission-camera-reason.png), [dark](android/dark-permission-camera-reason.png) | [light](android/light-permission-location-reason.png), [dark](android/dark-permission-location-reason.png) |
| Refused for good: only Open settings | [light](android/light-permission-camera-blocked.png), [dark](android/dark-permission-camera-blocked.png) | [light](android/light-permission-location-blocked.png), [dark](android/dark-permission-location-blocked.jpg) |

After the permission was given in Android's settings, both features started by themselves on return to the app.

## Themes on Android

| Choice in Settings | Device in light | Device in dark |
|---|---|---|
| System | [open](android/light-settings-system.jpg) | [open](android/dark-settings.jpg) |
| Light | [open](android/light-settings-light.jpg) | |
| Dark | [open](android/light-settings-dark.jpg) | |

The dashboard with the counter tools: [dark](android/dark-dashboard.png).

## Windows, with the alternative for each device feature

| Feature | What Windows shows | Light | Dark |
|---|---|---|---|
| Scan | "Live scanning is not available on this device": type the number, or open a picture of a label | [open](windows/light-uc1-scanner.png) | [open](windows/dark-uc1-scanner.png) |
| Photo | "Taking a photo is not available on this device": choose a photo file | [before](windows/light-uc2-intake.png), [with a file](windows/light-uc2-photo.png), [with the wrong label scanned](windows/light-uc2-wrong-label.png) | [open](windows/dark-uc2-intake.png) |
| Dispatch bag | The numbers are typed. The flash replaces the vibration | [a duplicate](windows/light-uc3-duplicate.png), [the bag](windows/light-uc3-bag.png), [the summary](windows/light-uc3-summary.png) | [empty](windows/dark-uc3-empty.png) |
| Label | The same as on Android | [open](windows/light-uc4-label.png) | [open](windows/dark-uc4-label.png) |
| CSV import | The same | [open](windows/light-uc5-preview.png) | [open](windows/dark-uc5-preview.png) |
| Location | It works through the location service of Windows, here within about 8 km. The position is covered | [open](windows/light-uc2-location.png) | [open](windows/dark-uc2-location.png) |
| Nearest branch | The same. The position, the distances and the nearest branch are covered | [open](windows/light-uc6-branches.png) | [open](windows/dark-uc6-branches.png) |
| Report | The same | [open](windows/light-uc7-report.png) | [open](windows/dark-uc7-report.png) |
| Settings | The same | [open](windows/light-settings.png) | [open](windows/dark-settings.png) |
| Dashboard and details | The counter tools, and the buttons on a shipment | [dashboard](windows/light-dashboard.png), [details](windows/light-details.png) | |

## For the decisions

Taken for [`DECISIONS.md`](../../DECISIONS.md) on 28 and 29 December 2026. The pictures are of the app against the live API, except where the table says otherwise.

| Decision | Picture |
|---|---|
| D1 | [A label in the Windows app](decisions/d1-label-from-windows.png), and [the emulator's camera reading that label four times](decisions/d1-own-label.jpg), the last time up to the details page. The label hung on the wall of the virtual camera's room |
| D1 | [Three readings of another label](decisions/d1-three-readings.jpg) on the emulator, with the sample data build |
| D2 | [The size of a photo before and after](decisions/d2-photo-size.png). The photo is a wallpaper of Windows and is covered |
| D3 | [A position with *Exact location* off](decisions/d3-emulator-medium.jpg) on the emulator. The position is made up |
| D5 | [Stop at the first error](decisions/d5-stop-at-first-error.png), then [the same file with the switch off](decisions/d5-go-on.png) |
| D5 | [200 rows imported](decisions/d5-200-rows.png), and [a file of 201 rows refused](decisions/d5-201-rows.png) |
| D6 | [A list with the old city, and the details page with the new one](decisions/d6-list-and-details.jpg), on the emulator |
| D7 | [A full bag at a limit of 2](decisions/d7-bag-full.png), and [at the limit of 20](decisions/d7-bag-full-20.png) |

The other decisions link to pictures from the tables above. The shipments made for these tests were deleted again.
