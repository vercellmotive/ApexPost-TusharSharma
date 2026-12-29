Week 9 decisions, ApexPost
Name: Tushar Sharma
Date: 29th Dec. 2026

Week 9 decisions: worksheet

Working notes, not for submission. For each decision you get the facts of your app, the evidence you already have, an empty table
for your own test, and questions. Your answers to the questions, in your own words, are the text of DECISIONS.md.

Pictures marked (emulator) or (Windows) were not taken on a phone. Say so wherever you use them.

Before you start: one phone session covers D1, D2, D3 and D7

1. On the laptop, build the app that needs no server:

dotnet build ApexPost.Branch -c Release -f net10.0-android -r android-arm64 -p:SampleData=true -p:AndroidPackageFormat=apk -p:AndroidEnableProfiledAot=false

2. Copy ApexPost.Branch\bin\Release\net10.0-android\android-arm64\com.apexpost.example.branch-Signed.apk to the phone and install it.
Any email and password sign in. Its shipments are APX-20000001 to APX-20000024.
3. Take a screenshot at every reading. Suggested folder: docs/week9/phone/.

D1. Barcode library

Your app: ZXing.Net.Maui.Controls 0.10.4 reads the codes and encodes the QR code and Code 128 of the label. The label is drawn by
your own BarcodeView, because the library's generator view failed on Windows.
The other option: BarcodeScanning.Native.Maui with QRCoder.
Evidence so far: three readings: 41.62 s, 2.42 s, 3.63 s (emulator).

Test: show this label (APX-10000001) on the laptop. On the phone press Scan. The sample
build does not know this number, so the page stays open and shows "Read in … s". Press Scan again for the next try.

Try	Label on	Light	Read in	Screenshot
1				
2				
3				

• Which library did you choose, and what decided it?
• Were the three times close? If one was slow, what was different about it?
• What did you not test (paper, creased label, the other library)?
• What do you lose with this choice? What would you improve?

D2. Photo size and retention

Your app: longest side 1600 px, JPEG quality 80, kept 30 days (ApexPost.Branch/Services/AppSettings.cs). These are constants, not
settings on a page. Metadata is removed. Old photos are deleted when the app starts. Photos stay on the phone, not in the API.
Evidence so far: 2,335,025 bytes became 121,018 bytes, picture (Windows, a wallpaper and not a parcel).

Test: open a shipment, Receive at counter, Take photo of a real parcel. The line under the photo shows the new and the original size.
To compare another quality, change PhotoQuality, build again and photograph the same parcel.

Quality	Pixels	Original	Kept	Small print readable?	Screenshot
80					
					

• How many times smaller is it? What does that make for 100 parcels a day?
• Why is 30 days enough, or not enough, for a complaint?
• What happens to the photos if the phone is lost?
• What do you lose with this choice? What would you improve?

D3. GPS accuracy

Your app: High at first, waits at most 20 seconds, never uses the last known position. Settings → Exact location on is High, off is Medium.
Evidence so far: High and Medium both 5 m in about 4 s (emulator, made-up position); both 7985 m in 0.1 s (Windows, no GPS). Neither
says which setting is better. This is the biggest gap in your evidence.

Test: on the intake page press Mark received here. It shows "Accurate to … m, found in … s". Use the same two places for both settings.

Setting	Place	Try 1	Try 2	Try 3	Screenshots
High	Indoors				
Medium	Indoors				
High	Outdoors				
Medium	Outdoors				

• Did High and Medium differ on your phone? Did indoors and outdoors?
• Do your figures support High and 20 seconds? If not, change the app or explain why you keep them.
• Why is an old position worse than none for an intake?
• What do you lose with this choice? What would you improve?

D4. Permissions

Your app: asks only when a feature is used, never at start.

Case	What the app offers	Camera (emulator)	Location (emulator)
Refused once	Try again, Open settings	picture	picture
Asked again	The reason first, then Android's question	picture	picture
Refused for good	Only Open settings	picture	picture

Without the camera the number can be typed. Without a location the intake saves the time only, and branches are listed by city.

• Why is this better at a counter than asking for everything at the start?
• Which alternative matters most to a clerk?
• What do you lose with this choice? What would you improve?

D5. CSV import

Your app: skips a bad row and goes on. The switch Stop at the first error is off at first. At most 200 rows and 1 MB. A number twice in the
file is not valid. A 409 shows as "already existed". Cancel breaks off the current call, and that row says "No answer".

Test with samples/shipments.csv (14 rows) (Windows, live API)	Result
Switch on	Stopped at line 5: 3 imported, 1 already existed, 4 not sent, 6 not valid
Same file again, switch off	6 imported, 1 already existed, 1 refused, 6 not valid

The 6 in the second line include the 3 from the first test.

• Why should one bad row not stop the others? When would you want it to?
• Why is sending the same file twice safe?
• Is 200 rows a tested limit or an estimate?
• What do you lose with this choice? What would you improve?

D6. Object or ID

Your app:

Passed	To	Example
Tracking number	Details, edit, intake, label	shipment-details?trackingNumber=APX-12345678
The DispatchBag object	Scanner, bag page, summary	ShellNavigationQueryParameters in Routes.GoToAsync

Evidence so far: details with a new intake, bag summary (emulator).

• What could go wrong if the list passed its own copy of a shipment?
• Why can the bag not be passed by ID?
• What happens on the details page without a connection?
• What do you lose with this choice? What would you improve?

D7. Dispatch bag

Your app: 20 parcels at first, 2 to 100 in Settings. A full bag refuses more. Duplicates and unknown numbers are refused and listed with a
reason and a count. The counter turns brown at 80 percent and red when full. Accepted: green, one short buzz. Refused: red, two long ones.
Evidence so far: full bag at a limit of 2 (Windows), duplicate,
unknown number (emulator).

Test on the phone: set the limit to 2. You need labels of the sample shipments, for example the Label tab of the sample build on Windows.

Scan	What the app said	Counter	Felt the vibration?	Screenshot
First parcel				
The same again				
An unknown number				
Second parcel				
Third parcel				

• Where does 20 come from? Say so if it is a guess.
• Why refuse and not only warn? Why refuse an unknown parcel?
• What do you lose with this choice? What would you improve?

D8. Windows

Feature	Android	Windows
Scan	Live camera	Type the number, or open a picture of a label
Photo	Camera	Choose a photo file
Location	GPS	Windows location service, within about 8 km
Vibration	Yes	None. Flash and sign only

• Why offer something else and not hide the feature?
• Is 8 km of any use for an intake?
• What do you lose with this choice? What would you improve?

Signature: Tushar Sharma
