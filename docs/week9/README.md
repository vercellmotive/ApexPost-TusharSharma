# Week 9: screenshots

Every picture is `ApexPost.Branch` running against the live API v2 on the same computer, on 26 December 2026, with fictional data.

- **Android** is the Release build on the Android emulator (Pixel 7, Android 16, screen set to 720 × 1600). The labels were on the
  wall of the emulator's virtual camera room, and the app read them live. The position, 18.5204° N, 73.8567° E, is made up
  (`adb emu geo fix`). The emulator draws the camera picture without a graphics card, so the reading times in the pictures are
  much longer than on a phone.
- **Windows** is the Debug build on Windows 11.
- A few pictures are from the first round of tests. What was changed after them is not in them: the message of a form now stays at
  the top when the form is scrolled.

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
| The intake on the details page | [open](android/light-uc2-details-intake.jpg) | [open](android/dark-uc2-details-intake.jpg) |
| **UC3** A parcel added to the bag | [open](android/light-uc3-added.jpg) | [open](android/dark-uc3-added.jpg) |
| A duplicate refused | [open](android/light-uc3-duplicate.jpg) | [open](android/dark-uc3-duplicate.jpg) |
| An unknown number refused | [open](android/light-uc3-unknown.jpg) | |
| The bag is full (limit 2, from Settings) | | [open](android/dark-uc3-full.jpg) |
| The bag, grouped, and empty | [grouped](android/light-uc3-bag.png), [empty](android/light-uc3-empty.png) | |
| The summary | [open](android/light-uc3-summary.png) | [open](android/dark-uc3-summary.png) |
| **UC4** The label. Both codes were read back from these pictures | [open](android/light-uc4-label.png) | [open](android/dark-uc4-label.png) |
| **UC5** The preview of [`samples/shipments.csv`](../../samples/shipments.csv) | [valid rows](android/light-uc5-preview.jpg), [rows that are not valid](android/light-uc5-invalid.jpg) | [open](android/dark-uc5-preview.jpg) |
| The import on its way | [open](android/light-uc5-progress.jpg) | [open](android/dark-uc5-progress.jpg) |
| The result, with the API's 409 and 400 at their rows | [open](android/light-uc5-result.jpg) | [open](android/dark-uc5-result.jpg) |
| **UC6** The branches by distance, with the details of one | [open](android/light-uc6-branches.jpg) | [open](android/dark-uc6-branches.jpg) |
| **UC7** The summary of the day | [open](android/light-uc7-report.png) | [open](android/dark-uc7-report.png) |
| Saved as CSV | [message](android/light-uc7-saved.png), [the file](android/intake-2026-12-26.csv) | |

The six shipments that each import created were deleted again after the pictures.

## Permissions on Android

| Step | Camera, light | Location |
|---|---|---|
| Android asks, when the feature is first used | [open](android/light-permission-camera-question.png) | [open (dark)](android/dark-permission-location-question.jpg) |
| Refused once: Retry and Open settings | [open](android/light-permission-camera-refused.png) | [open (light)](android/light-permission-location-refused.png), [open (dark)](android/dark-permission-location-refused.jpg) |
| The app explains why, before Android asks again | [open](android/light-permission-camera-reason.png) | [open (dark)](android/dark-permission-location-reason.png) |
| Refused for good: only Open settings | [open](android/light-permission-camera-blocked.png) | [open (dark)](android/dark-permission-location-blocked.jpg) |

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
| Photo | "Taking a photo is not available on this device": choose a photo file | [before](windows/light-uc2-intake.png), [with a file](windows/light-uc2-photo.png) | [open](windows/dark-uc2-intake.png) |
| Dispatch bag | The numbers are typed. The flash replaces the vibration | [a duplicate](windows/light-uc3-duplicate.png), [the bag](windows/light-uc3-bag.png), [the summary](windows/light-uc3-summary.png) | [empty](windows/dark-uc3-empty.png) |
| Label | The same as on Android | [open](windows/light-uc4-label.png) | [open](windows/dark-uc4-label.png) |
| CSV import | The same | [open](windows/light-uc5-preview.png) | [open](windows/dark-uc5-preview.png) |
| Location and nearest branch | They work through the location service of Windows | no picture | no picture |
| Report | The same | [open](windows/light-uc7-report.png) | [open](windows/dark-uc7-report.png) |
| Settings | The same | [open](windows/light-settings.png) | [open](windows/dark-settings.png) |
| Dashboard and details | The counter tools, and the buttons on a shipment | [dashboard](windows/light-dashboard.png), [details](windows/light-details.png) | |

There is no Windows picture with a location, because Windows gives the real position of the computer, and the distances to the
branches show it as well. The tests found it with an accuracy of about 8 km.
