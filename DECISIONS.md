# Week 9: decisions

Student: Tushar Sharma. Measured on 28 and 29 December 2026. The [README](README.md) says who wrote this file and which tools were used.

**Where the figures come from:** the student's Windows 11 computer and the Android emulator running on it (Pixel 7, Android 16). **Nothing was
measured on a real phone.** Each decision says what is still missing because of that. If there is no picture link, the figure was read in the app or
from the API's log during the test.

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

| The app's camera scanner on the emulator, "Read in" on the page | Try 1 | Try 2 | Try 3 | Try 4 |
|---|---|---|---|---|
| Label `APX-10000001`, [made in the Windows app](docs/week9/decisions/d1-label-from-windows.png) ([pictures](docs/week9/decisions/d1-own-label.jpg)) | 16.05 s | 6.74 s | 11.86 s | 8.57 s |
| Label `APX-99999999`, the day before ([pictures](docs/week9/decisions/d1-three-readings.jpg)) | 41.62 s | 2.42 s | 3.63 s | not tried |

All of them were read from the QR code, and every number was right. The first try of each day was the slowest.

| Decoding only, ZXing.Net on the computer, a 1000 × 1000 picture | Try 1 | Try 2 | Try 3 |
|---|---|---|---|
| QR code, label `APX-20000002` | 22 ms | 20 ms | 29 ms |
| Code 128, the same label | 7 ms | 7 ms | 6 ms |

Decoding takes a few hundredths of a second (151 ms for the very first picture, while the library loads). So most of the seconds in the first
table are probably the emulator's: it draws the camera's picture without a graphics card, and it was slower on the second day. They say
nothing about a phone.

On Windows the app read the label from a picture file in three of three tries.

**Choice:** ZXing.Net.Maui. One package reads the codes and also makes the QR code and the Code 128 of the label. The other way needs two
packages, and the brief allows one barcode library.

**Why the other one was not tried:** it would mean a second scanner page. Its documentation says that it uses Google's ML Kit on Android and
supports Windows since version 3.0.1, so Windows is no reason against it.

**Trade-off:** ML Kit may be faster, or better with bent and badly lit labels. That was not measured, so this file cannot say.

**With more time:** scan the same creased label with both libraries on one phone.

**Still missing:** a real phone, a label on paper compared with one on a screen, and the lighting of a real counter.

## D2. Photo quality and size

**Options:** keep the photo as the camera made it, or make it smaller: a longest side of 1024, 1600 or 2400 pixels, at JPEG quality 60, 80 or 90.

**Measured** with one landscape photo of 3840 × 2160 pixels and 2,335,025 bytes, made smaller with `System.Drawing` on Windows:

| Longest side | Quality 60 | Quality 80 | Quality 90 |
|---|---|---|---|
| 1024 | 38,384 bytes | 57,660 bytes | 85,232 bytes |
| **1600** | 81,391 bytes | **123,619 bytes** | 186,328 bytes |
| 2400 | 163,748 bytes | 252,059 bytes | 389,217 bytes |

The app itself kept 121,018 bytes of the same photo, 5 % of the original ([picture](docs/week9/decisions/d2-photo-size.png); the photo is a
wallpaper of Windows and is covered). On the emulator a camera photo of 150,221 bytes became 69,351
([picture](docs/week9/android/light-uc2-intake.png)).

**Choice:** 1600 pixels at quality 80. It has about 2.4 times as many pixels as 1024, for damage that somebody wants to look at closely, and is half the size
of 2400. Photos are in the app's own folder, which other apps cannot read. They are deleted with their intake record after 30 days, when
the app starts, and their metadata is removed when they are saved.

**Trade-off:** the original is gone. Whoever needs a small detail for a claim has only the smaller picture.

**With more time:** photograph real damage at the three sizes and ask someone at a counter which one is enough.

**Still missing:** a photo of a parcel from a real phone, and a comparison by eye.

## D3. GPS accuracy and speed

**Options:** `GeolocationAccuracy.Medium` or `High`, how long to wait, and whether the last known position may be used.

**Measured:**

| Windows, indoors, no GPS | Try 1 | Try 2 | Try 3 |
|---|---|---|---|
| High | 7985 m in 0.1 s | 7985 m in 0.1 s | 7985 m in 0.1 s |
| Medium | 7985 m in 0.1 s | 7985 m in 0.1 s | 7985 m in 0.1 s |

| Android emulator, made-up position | Try 1 | Try 2 | Try 3 |
|---|---|---|---|
| High | 5 m in 3.9 s | 5 m in 4.5 s | 5 m in 3.8 s |
| Medium ([try 3](docs/week9/decisions/d3-emulator-medium.jpg)) | 5 m in 4.1 s | 5 m in 4.5 s | 5 m in 4.7 s |

Neither table shows a difference between the two settings. The emulator gives the position it was told, whatever the setting. Windows has no GPS here,
and 0.1 s is so short that it may answer with a position it already had.

An [earlier fix on Windows](docs/week9/windows/light-uc2-location.png), with the position covered, has the same accuracy.

**Choice:** High at first, with a switch for Medium in Settings. An intake proves where a parcel was handed over, and at 8 km that proof says no more than the
city. The app waits 20 seconds at most. It never asks for the last known position, because that can be from another place, and the
record would not show it. Without a position the intake is saved with the time only.

**Trade-off:** High uses more battery, and indoors it can need the full 20 seconds and still find nothing.

**With more time:** try Medium by itself when High finds nothing, and save which of the two gave the position.

**Still missing:** the real comparison: Medium and High on a phone, indoors and outdoors, three tries each. The choice above rests on what the
intake is for, and not on such figures.

## D4. When to ask for a permission, and what a refusal does

**Options:** ask for everything at the first start, or for each permission when a feature needs it. After a refusal: close the page, or leave another way.

**Observed** on the Android emulator:

| Step | Camera | Location |
|---|---|---|
| When Android asks | [Opening the scanner](docs/week9/android/light-permission-camera-question.png), or taking a photo | [*Mark received here*](docs/week9/android/light-permission-location-question.jpg), or *Nearest branch* |
| Refused once | [Message, *Retry*, *Open settings*](docs/week9/android/light-permission-camera-refused.png) | [The same](docs/week9/android/light-permission-location-refused.png) |
| Asked again | [The app gives its reason first](docs/week9/android/light-permission-camera-reason.png) | [The same](docs/week9/android/light-permission-location-reason.png) |
| Refused for good | [Only *Open settings*](docs/week9/android/light-permission-camera-blocked.png) | [The same](docs/week9/android/light-permission-location-blocked.png) |
| Question closed without an answer | [Can be asked again](docs/week9/android/dark-permission-camera-closed.png) | not pictured |

**Choice:** ask when the feature is used. Then the person sees what it is for. After a refusal the number can be typed, the parcel can be received without a
photo or a place, and the branches are listed by city.

**Trade-off:** the question comes while a customer is waiting, and not once on a quiet morning.

**With more time:** a page in Settings that shows which permissions are given, so a branch can prepare its phone before it opens.

**Still missing:** the same steps on a phone of another maker, whose settings can look different.

## D5. Errors in a CSV import

**Options:** stop at the first bad row, or go on. For a number that exists already (409): an error, or a result of its own.

**Measured** with [`samples/shipments.csv`](samples/shipments.csv): 14 rows, of which six are not valid, one has a number that exists and one a
branch that does not exist.

| Test on Windows, live API | Result line in the app |
|---|---|
| Stop at the first error: on | [Stopped at line 5: 3 imported, 1 already existed, 4 not sent, 6 not valid](docs/week9/decisions/d5-stop-at-first-error.png) |
| The same file again, switch off | [6 imported, 1 already existed, 1 refused, 6 not valid](docs/week9/decisions/d5-go-on.png) |
| [200 valid rows](docs/week9/decisions/d5-200-rows.png), made for this test | 200 imported, in about 40 s |
| [201 rows](docs/week9/decisions/d5-201-rows.png) | "The file has 201 rows. At most 200 can be imported at once, so split it." Nothing was sent |

The second line counts the whole file, so its 6 include the 3 from the first test. The API answered those eight calls in 6 to 52 ms each, except
the first one, which took 695 ms. With 200 rows an answer took 167 ms in the middle and 1.6 s at most, while the emulator was starting on the
same computer.

**Choice:** go on with the next row. One wrong phone number should not hold up the other parcels, and each row shows its own reason. The switch is there for a file
that must be complete. A 409 is shown as "Already exists" and not as a refusal: after a broken import, sending the file again is safe. A number that is twice in the file is not valid the second time.
A file may have 200 rows: that is under a minute of waiting, and still a list that one person can look through.

**Trade-off:** part of a file can be in the system while the rest is not. The person has to read the result and repair the rest.

**With more time:** save the rows that failed as a new CSV file, ready to be corrected.

**Still missing:** a file from a real customer, and the time over a mobile network.

## D6. Pass the object or pass an ID

**Options:** give the next page the whole object, or only the tracking number, and load the shipment again.

**Observed:**

| What is passed | From → to | How | Why |
|---|---|---|---|
| A shipment | List, dashboard, scanner → details; details → edit, intake, label | Tracking number | The API has the current one. The object from the list can be old |
| A dispatch bag | Scanner, bag page, summary | The object | It is in no database, so there is no ID to load it with |
| A label that was read | Scanner → intake | Text | It is only a text |

**Measured** on the emulator: the list was loaded, and then the shipment was changed from Pune to Mumbai through the API. The
[list still said Pune, and the details page said Mumbai](docs/week9/decisions/d6-list-and-details.jpg). With the object from the list, the counter
would have seen the old address.

What loading again costs: the API answered three calls for one shipment in 57, 16 and 8 ms on Windows (the second was a 404), and in 15 ms in the test above.

**Choice:** the ID, whenever the API can answer for it. The object only for the bag. [`WEEK9-DESIGN.md`](WEEK9-DESIGN.md) shows the code in sections 2 and 3.

**Trade-off:** one more call for each page, and without a connection the details page cannot open, although the list has most of what it shows.

**With more time:** show what the list knows at once, and replace it when the API answers.

**Still missing:** the time of that call over a mobile network.

## D7. Dispatch bag

**Options:** a limit of 10, 20 or 50 parcels, or none. At the limit: refuse, or only warn. Unknown numbers: refuse, or accept with a mark.

**Measured** on Windows with the limit set to 2:

| Label | What the app said | Counter |
|---|---|---|
| `APX-10000001` | Added, for Sydney | 1 of 2 |
| `APX-10000001` again | Already in this bag | 1 of 2 |
| `APX-99999999` | No shipment has this number | 1 of 2 |
| `APX-10000002` | Added, for Melbourne | 2 of 2 |
| `APX-10000003` | [The bag is full (2). Close it and start another.](docs/week9/decisions/d7-bag-full.png) | 2 of 2 |

At the limit of 20 the bag was filled with 20 different parcels, by typing their numbers. The 21st was refused:
["The bag is full (20). Close it and start another."](docs/week9/decisions/d7-bag-full-20.png) The counter turns red.

On Android the camera's frame also flashes in another colour: [a duplicate](docs/week9/android/light-uc3-duplicate.jpg),
[an unknown number](docs/week9/android/light-uc3-unknown.jpg).

**Choice:** 20 parcels, and each branch can set 2 to 100. A full bag refuses, because a warning is easy to miss while scanning. Unknown numbers are refused: a parcel
that the system does not know cannot be followed after it left. Duplicates and unknown numbers are counted in the summary.

**Trade-off:** a parcel whose shipment was not entered yet has to wait, also when it is a real one.

**With more time:** a limit by weight as well. The summary adds up the weight already.

**Still missing:** a real bag. That 20 parcels fit into one, and are not too heavy to carry, is an estimate.

## D8. Windows

**Options:** hide a feature that Windows cannot offer, show a message only, or offer something else in its place.

**Observed** on the Windows computer:

| Device feature | What Windows does | Why |
|---|---|---|
| Live scanner | [Says that it is not available](docs/week9/windows/light-uc1-scanner.png). Type the number, or open a picture of a label | The app leaves the camera scanner out on Windows on purpose. At a desk a keyboard or a saved label is at hand |
| Taking a photo | [Choose a photo file](docs/week9/windows/light-uc2-intake.png) | The photo can come from another device |
| Location | [Works](docs/week9/windows/light-uc2-location.png), here within about 8 km | Windows has a location service of its own |
| Vibration | None. [The flash and the sign](docs/week9/windows/light-uc3-duplicate.png) remain | A desktop computer has nothing that vibrates |

**Choice:** offer something else wherever it is possible, so that every use case can be finished on Windows.

**Trade-off:** typing is slower than scanning, and a mistyped number is possible. The app checks its form and asks the API.

**With more time:** support a USB scanner at the counter. Most of them type like a keyboard, so the field for the number may be nearly enough.

**Still missing:** a test on a laptop with a camera, to see whether live scanning would be worth having there too.
