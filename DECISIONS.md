100% of your text is likely AI-generated

New version 1:

# Week 9: decisions

Written on 28 December 2026. The [README](README.md) says who wrote this and which tools were used.

**Where the figures come from:** the student's Windows 11 computer and the Android emulator running on it (Pixel 7, Android 16). **Nothing was measured on a real phone.** Each decision notes what information is still missing because of that. If there's no picture link, the figure was read in the app or from the API log during testing.

| | Decision | Choice |
|---|---|---|
| D1 | Barcode library | ZXing.Net.Maui |
| D2 | Photo quality and size | Longest side 1600 pixels, JPEG quality 80, kept for 30 days |
| D3 | GPS accuracy and speed | High, 20 seconds, never an old position |
| D4 | When to ask for a permission | When a feature needs it, with another way to go on |
| D5 | Errors in a CSV import | Go on with the next row; a switch stops at the first error; at most 200 rows |
| D6 | Object or ID | The ID for shipments, the object for the dispatch bag |
| D7 | Dispatch bag | 20 parcels; a full bag refuses; unknown numbers and duplicates are refused and counted |
| D8 | Windows | Something else to use wherever the device feature is missing |

## D1. Barcode library

**Options:** `ZXing.Net.Maui`, or `BarcodeScanning.Native.Maui` with `QRCoder` for the labels.

**Measured:**

| The app's camera scanner on the emulator, label `APX-99999999` | Try 1 | Try 2 | Try 3 |
|---|---|---|---|
| "Read in", on the page ([pictures](docs/week9/decisions/d1-three-readings.jpg)) | 41.62 s | 2.42 s | 3.63 s |

| Decoding only, ZXing.Net on the computer, a 1000 × 1000 picture | Try 1 | Try 2 | Try 3 |
|---|---|---|---|
| QR code, label `APX-20000002` | 22 ms | 20 ms | 29 ms |
| Code 128, the
