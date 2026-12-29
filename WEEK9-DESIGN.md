# ApexPost Branch, Week 9: the Branch Operations Toolkit

Week 9 adds the work at the counter to `ApexPost.Branch`: scan to find a parcel, receive it with a photo and a place, fill a
dispatch bag, show a label, import a customer's CSV file, find the nearest branch, and save the day's report. The app still
works against the live API through `ApexPost.Client`, and the API did not change. What Weeks 7 and 8 built is in
[MAUI-DESIGN.md](MAUI-DESIGN.md). How to run the app is in [README.md](README.md#week-9-the-branch-operations-toolkit).
Screenshots are in [`docs/week9`](docs/week9/README.md). The choices and the measurements behind them are in [`DECISIONS.md`](DECISIONS.md); the README says who made them.

| Section | Assignment part |
|---|---|
| [1. Data binding](#1-data-binding) | A |
| [2. Routes](#2-routes) | B |
| [3. Passing a complex object](#3-passing-a-complex-object) | B |
| [4. From our own MVVM classes to the Toolkit](#4-from-our-own-mvvm-classes-to-the-toolkit) | C |
| [5. Converters and behaviors](#5-converters-and-behaviors) | A, C |
| [6. The seven use cases](#6-the-seven-use-cases) | D |
| [7. Permissions](#7-permissions) | D |
| [8. Windows](#8-windows) | D |
| [9. Themes](#9-themes) | E |
| [10. Layout, handlers and platform styles](#10-layout-handlers-and-platform-styles) | F |
| [11. What the API does not support](#11-what-the-api-does-not-support) | D |
| [12. Tests](#12-tests) | D |

## 1. Data binding

- **Compiled everywhere.** Every page, `ContentView`, `ControlTemplate` and `DataTemplate` has `x:DataType`. The project turns
  `XC0022` (a binding without a type) and `XC0025` (a binding with a `Source` that cannot be compiled) into errors, and sets
  `MauiEnableXamlCBindingWithSourceCompilation`. A wrong name in any page fails the build.
- **Two-way.** Every form, the Settings page (`RadioButtonGroup.SelectedValue`, `Stepper.Value`, `Switch.IsToggled`), the intake
  page (condition, notes), the import page (*Stop at the first error*), the report's date and the typed tracking number are bound
  two-way. The rows of an import change through `[ObservableProperty]` while it runs.
- **StringFormat** for weights (`{0:F2} kg`), local dates and times, accuracy (`Accurate to {0:F0} m`), distances
  (`{0} from here`) and progress (`{0} of {1} imported`, a `MultiBinding`).

## 2. Routes

The four flyout pages are Shell content. The other ten are registered in [`Routes.cs`](ApexPost.Branch/Routes.cs) with
`Routing.RegisterRoute`. No page gets anything through a constructor except its ViewModel, and no ViewModel gets anything
except services: both come from the container in [`MauiProgram.cs`](ApexPost.Branch/MauiProgram.cs). This holds for the sign-in page
and the Shell too, which have no route because one replaces the other: the data service says that a session started or ended, and
`App` puts the right one in the window. Who signed in, and whether a session expired, their ViewModels read from the service.

| Route | Page | Parameters | Opened from | URI |
|---|---|---|---|---|
| `dashboard` | Dashboard | none | Flyout, bottom bar | `//dashboard` |
| `shipments` | Shipments | `status` (text) | Flyout, bottom bar, a dashboard card | `//shipments?status=Failed` |
| `newshipment` | New shipment | `trackingNumber` (text) | Flyout, dashboard, a scan that found nothing | `//newshipment?trackingNumber=APX-12345678` |
| `settings` | Settings | none | Flyout, bottom bar | `//settings` |
| `shipment-details` | Shipment details | `trackingNumber` (text) | List, dashboard, scanner | `shipment-details?trackingNumber=APX-12345678`, from the scanner `../shipment-details?…` |
| `shipment-edit` | Edit shipment | `trackingNumber` (text) | Details | `shipment-edit?trackingNumber=…`; after a delete it goes back two pages with `../..` |
| `scanner` | Scanner | `purpose` (`find`, `intake` or `bag`); `bag` (object) | Bottom bar, intake, dispatch bag | `scanner?purpose=find` |
| `intake` | Receive at counter | `trackingNumber` (text); `scanned` (text, on the way back) | Details, dashboard | `intake?trackingNumber=…` |
| `dispatch-bag` | Dispatch bag | `bag` (object, on the way back) | Dashboard, bag summary | `dispatch-bag` |
| `bag-summary` | Bag summary | `bag` (object) | Dispatch bag | `../bag-summary` |
| `label` | Label | `trackingNumber` (text) | Details | `label?trackingNumber=…` |
| `csv-import` | Import CSV | none | Dashboard | `csv-import` |
| `branch-finder` | Nearest branch | none | Dashboard | `branch-finder` |
| `day-report` | End-of-day report | none | Dashboard | `day-report` |

ViewModels read their parameters with `IQueryAttributable`, which works on a ViewModel without the page's help.

Three details matter:

- **`../route` replaces a page.** After a scan the details page takes the scanner's place, so Back goes to where the person
  was and not to a camera. A closed bag cannot be opened again, so the summary takes the place of the bag page.
- **Shell keeps the text of a URI** and applies it again whenever the page comes back. The shipments list and the New shipment page
  empty the query once they have used it. Otherwise going back from a shipment would undo a filter chosen since.
- **Create shipment takes two steps**: `..`, then `//newshipment?…`. New shipment is a flyout page, and with one step the scanner
  would stay on top of the page below it.

## 3. Passing a complex object

The dispatch bag is in no database, so there is no ID to pass. `Routes.GoToAsync` puts the
[`DispatchBag`](ApexPost.Branch.Core/Models/DispatchBag.cs) itself in `ShellNavigationQueryParameters`:

```csharp
Bag.Close();
await Routes.GoToAsync($"../{Routes.BagSummary}", (Routes.Bag, Bag));
```

```csharp
public void ApplyQueryAttributes(IDictionary<string, object> query)
{
    if (query.TryGetValue(Routes.Bag, out var bag))
    {
        Bag = (DispatchBag)bag;
    }
}
```

Shell hands `ShellNavigationQueryParameters` over once and forgets them, unlike a plain dictionary. So a page that comes back
later does not get an old object again.

**A result on the way back** works the same way. The scanner page answers with `GoToAsync("..", (Routes.Scanned, value))` for the
intake page and with the bag for the bag page. The page below gets it in `ApplyQueryAttributes`. The scanner does not know who asked.

A shipment is passed by its tracking number instead, although an object would save a call: the details page loads the shipment
anyway, and what it shows is what the API has now.

## 4. From our own MVVM classes to the Toolkit

`ObservableObject`, `RelayCommand`, `AsyncRelayCommand` and the attached property `PageEvents` were written by hand in Weeks 7
and 8. All four files are deleted. `ViewModelBase` stays, now on the Toolkit's `ObservableObject`: it holds what the Toolkit does
not have, such as the busy flag, the message, Retry and the wait of a page that appears while another call runs.

`ShipmentDetailsViewModel` before (shortened):

```csharp
public sealed class ShipmentDetailsViewModel : ViewModelBase
{
    public ShipmentDetailsViewModel(IShipmentDataService data, ShipmentResponse shipment)
    {
        _data = data;
        Shipment = shipment;
        ShowTabCommand = new RelayCommand(tab => SelectedTab = Convert.ToInt32(tab, CultureInfo.InvariantCulture));
        EditCommand = BusyCommand(() => Shell.Current.Navigation.PushAsync(
            new EditShipmentPage(new EditShipmentViewModel(_data, Shipment))));
    }

    public ShipmentResponse Shipment { get; private set => SetProperty(ref field, value); }

    public AsyncRelayCommand EditCommand { get; }
```

After:

```csharp
public sealed partial class ShipmentDetailsViewModel(IShipmentDataService data, IntakeStore intake)
    : ViewModelBase, IQueryAttributable
{
    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(EditCommand), nameof(ReceiveCommand), nameof(OpenLabelCommand))]
    public partial ShipmentResponse? Shipment { get; private set; }

    public void ApplyQueryAttributes(IDictionary<string, object> query) =>
        TrackingNumber = Routes.Text(query, Routes.TrackingNumber) ?? TrackingNumber;

    private bool HasShipment() => IsIdle && Shipment is not null;

    [RelayCommand(CanExecute = nameof(HasShipment))]
    private Task EditAsync() => OpenAsync(Routes.ShipmentEdit);
```

The old ViewModel made a page. The new one knows a route. The property and the command say in attributes what they depend on.

| Toolkit feature | Where |
|---|---|
| `[ObservableProperty]` on partial properties | Every ViewModel, `FormField`, `StatusFilter`, `CsvRow` |
| `[RelayCommand]`, sync and async, with `CanExecute` | Every ViewModel, and `BottomBar` |
| `[NotifyCanExecuteChangedFor]` | `IntakeViewModel.ReceivedAt`, `ScannerViewModel.TypedNumber` and others |
| `[NotifyPropertyChangedFor]` | `CsvImportViewModel.Sent` for `Progress`, `ScannerViewModel.Purpose` for `Title` and `Hint` |
| `AllowConcurrentExecutions = false` | Save of a shipment and of an intake, Import, Save as CSV |
| `IncludeCancelCommand` and a `CancellationToken` | `CsvImportViewModel.ImportAsync`. The token goes through `IShipmentDataService` to the HTTP call |

One difference needs care: the Toolkit's async command throws an error on, and in a MAUI app that closes the app. So each command
does its work inside `RunAsync` (a call, with the busy flag) or `GuardAsync` (a step to another page). Both turn an error into a message.

## 5. Converters and behaviors

| Our converter | From | To |
|---|---|---|
| `PhotoPathToImageConverter` | The path of a photo | A picture, or the placeholder when there is no photo or its file is gone |
| `CoordinatesConverter` | `GeoPoint` | `18.5204° N, 73.8567° E` |
| `DistanceConverter` | Metres | `850 m`, `2.4 km`, `118 km` |
| `CsvRowStateToColorConverter` | The state of a CSV row | The colour of its badge |
| `BagFillToColorConverter` | Count and limit of the bag | Teal, brown from 80 percent on, red when it is full |

From the Toolkit: `IsStringNotNullOrEmptyConverter`, `IsNotNullConverter` and `InvertedBoolConverter`. The first replaced our own
`HasValueConverter`. The converters of Weeks 7 and 8 (status colour and name, local time, columns) are unchanged.

| Behavior | On | What it does |
|---|---|---|
| `TrackingNumberBehavior` (ours) | `Entry` | Upper case, only `APX-` and eight digits; adds the prefix to typed digits. `IsInvalid` is true until the number is whole |
| `NumericRangeBehavior` (ours) | `Entry` | Marks a weight outside 0.1 to 70. It changes nothing and stops nobody, because the API decides |
| `EventToCommandBehavior` (Toolkit) | Pages, the shipments list | `Appearing`, `Disappearing` and `SelectionChanged` run a command, so no code-behind |

A behavior has no visual of its own. `FormFieldView` binds its `IsInvalid` to the behavior, and draws the red border and the hint.
The Toolkit's behaviors do not inherit the `BindingContext`, so it is bound to the page's.

## 6. The seven use cases

| Use case | Flow | What the code decides |
|---|---|---|
| **UC1 Scan to find** | Scan in the bottom bar → the camera reads a QR code or Code 128 → the shipment opens, or *Create shipment* with the number filled in | The page always shows the text that was read, also when it is no tracking number, and how long the reading took |
| **UC2 Counter intake** | *Receive at counter* on the details page → photo, condition, notes, *Mark received here*, Save → the Intake tab | The photo is scaled to 1600 pixels at JPEG quality 80, and its metadata goes. A small photo that would grow that way keeps its own bytes, without the metadata. A missing location does not stop the intake; the label of another parcel does, until the right one is scanned. *Save photo* on the Intake tab saves a copy with `FileSaver` |
| **UC3 Dispatch bag** | *Scan parcels* → each label is checked with the API → *Close bag* → summary | A label that stays in view counts once, until it was out of view for 3 seconds. Each refused label has one line per reason, with how many times it was refused. The bag starts with its first scan, not when the page is opened. While it is empty it takes a new limit from Settings; with parcels in it, it keeps its own |
| **UC4 Label** | The Label tab, or the label on a page of its own → *Save as picture* for printing | Black on white in both themes. Every module is a whole number of pixels |
| **UC5 CSV import** | *Choose file* → valid and invalid rows with the reason → *Import* → the API's answer at each row | *Stop at the first error* decides whether a row that is not valid, or that the API refuses, stops the rows after it. A server that is gone always stops the import, and the rest can be sent again |
| **UC6 Nearest branch** | The list by city → the device's place → the list by distance → tap for the details | The list is there before the location, and stays when none is found |
| **UC7 End-of-day report** | The day → counts by condition → *Save as CSV* | The file is UTF-8 with a byte order mark, which Excel needs. It holds no typed text, so no cell can act as a formula |

**Intake records** are JSON in `AppDataDirectory/intake`, with the photos beside them. Other apps cannot read the folder, and
`allowBackup` is off. Records and photos are deleted after 30 days, and photos without a record when the app starts.

**The CSV file** needs a header row with the seven column names, in any order. Values may be in double quotes. A file has at most
200 rows and 1 MB. The app checks what it can know (the number's shape, weight, phone, length of each text, missing values, a number
twice in the file); the API checks everything again. The app's limits are a copy of the API's, and a test holds the two together.
[`samples/shipments.csv`](samples/shipments.csv) has 14 rows: six invalid ones with six different
reasons, one with an existing number (409) and one with an unknown branch (400).

**Cancel** breaks off the call that is on its way. Before, it waited for the answer, which could take the whole timeout of 30 seconds.
Now nobody can know whether that row was created, so it says *No answer*, and why. Sending it again is safe, because the API
refuses a second shipment with the same number (409). The rows after it say *Not sent*. *Import* goes on with all of them.

**Stop at the first error** is off at first and is remembered. When it is on, the rows go in the order of the file until the first
one that is not valid or that the API refuses, and the result names its line. *Import* then goes on after that line.

**The codes on the label** are encoded by ZXing and drawn by [`BarcodeView`](ApexPost.Branch/Controls/BarcodeView.cs). The library's
own `BarcodeGeneratorView` was tried first. On Windows it threw an error for a Code 128 while the view had no size yet, and drew
nothing afterwards.

## 7. Permissions

A permission is asked for at the moment a feature needs it, never at the start. [`PermissionService`](ApexPost.Branch/Services/PermissionService.cs)
is the only place that asks.

```text
feature → already allowed? ── yes ──────────────────────────────→ go on
              │ no
              ├─ refused before? → say why the app needs it
              └─ Android's question ── allowed ─────────────────→ go on
                        │ refused
                        ├─ closed without an answer → message, Retry, Open settings
                        ├─ can be asked again       → message, Retry, Open settings
                        └─ blocked for good         → message, Open settings
```

Android reports "denied" for all three. It wants the app to explain itself only after a refusal, and no more after a refusal for
good. So without an explanation wanted, an earlier refusal decides: the app remembers that there was one. Without it, the question was only
closed ([`PermissionRefusals`](ApexPost.Branch.Core/Models/PermissionRefusal.cs)).

| Feature | Permission | Without it |
|---|---|---|
| Scanner | Camera | The page stays, and the number can be typed |
| Intake photo | Camera | The parcel can be received without a photo |
| *Mark received here* | Location | The time is recorded, the place stays empty |
| Nearest branch | Location | The branches are in the order of their cities |
| Vibration | `VIBRATE`, which Android gives without asking | The colour flash remains |
| Choosing a file, saving a file, location of the photo | None on Android 13 and later; the system's own dialogs | |

*Approximate location* counts as allowed: it is less exact, and the accuracy is shown.

The Android manifest declares camera, coarse and fine location and vibration. Its `uses-feature` entries have
`required="false"`, so a device without a camera can install the app. The Windows manifest declares `location` and `webcam`.

## 8. Windows

| Feature | On Windows |
|---|---|
| Live scanning | "Live scanning is not available on this device". The number can be typed, or *Open a picture of a label* reads the code from a file. The bag and the intake use the same page |
| Torch | The button is not there |
| Taking a photo | "Taking a photo is not available on this device." *Choose a photo file* takes its place |
| Location | Works through Windows. When it is off, the message says so, with *Open settings* |
| Vibration | None; the flash and the sign (tick or cross) say the same |
| Label, CSV import, report | The same as on Android, with the Windows file dialogs |

The app asks what the device can do (`MediaPicker.IsCaptureSupported`, `Vibration.IsSupported`) and does not wait for an error.
The camera view is made only once the camera may be used, so on Windows it does not exist at all.

## 9. Themes

`App.xaml` merges `Colors.xaml`, `Styles.xaml`, `DarkTheme.xaml` and `LightTheme.xaml`. The two themes have the same keys, and in a
list of merged dictionaries the last one counts. `ThemeService` moves the chosen one to the end.

- **`StaticResource`** for what never changes: spacing, padding, text sizes, widths, corner radius, brand and status colours, the
  styles themselves. All of them are in `Styles.xaml`, under names that say what they are for. No page or control types such a number.
- **`DynamicResource`** for every colour of a theme, so all open pages repaint at once.
- **`AppThemeBinding`** for one value that belongs to neither: the edge of the paper label, black on the light page and white on the dark one.
- **Implicit styles** for labels, buttons, inputs, radio buttons, the stepper, progress bars and pages; **`BasedOn`** for the variants, such as
  `Banner` on `Card` and `PaperStrong` on `PaperText`.

Settings offers System, Light and Dark. The choice is kept with `Preferences`; the switch of Weeks 7 and 8 is read once and
converted. With System the app listens to `RequestedThemeChanged`, so it follows the device while it is open. `UserAppTheme` is
set as well, for the parts the app does not draw: dialogs, pickers and `AppThemeBinding`.

The handler of `RequestedThemeChanged` is a static method, not a lambda. MAUI holds the handlers of this event weakly, and a lambda
with a captured variable was collected as garbage after some minutes: the app then stopped following the device.

The camera area and the label keep their colours in both themes: the first is a camera picture, the second is paper.

## 10. Layout, handlers and platform styles

- **Scanner**: a `Grid` puts the preview, the frame, the flash and the controls on top of each other. The frame is a second grid of
  three by three with dimmed outer cells. An `AbsoluteLayout` keeps the bag counter and the torch in their corners.
- **Grouped lists** for the CSV preview (valid, not valid) and the bag (in the bag, rejected), each with an `EmptyView`.
- **Handlers** (new): `Editor` (the notes) and `DatePicker` (the report's day) lose their native border, because `FormFieldView`
  draws one. On Android the notes also start at the top of the field. On Windows the window buttons are white on the navy title bar.
  On Android the circle of `RadioButton` and the two buttons of `Stepper` get their colours again at each theme switch. Android colours
  them once, from the device's theme, so Dark on a light device left dark circles on a dark card.
- **Platform styles** (new): `ScanFrame` is thick and round on Android and thin and square on Windows. `RadioButton` is 48 high for a
  finger and 32 for a mouse.
- **Feedback** after a scan: green with a tick and one short buzz, or red with a cross and two long ones. The sign is there for
  people who do not see the difference between red and green.

## 11. What the API does not support

The API could not change, so this data stays on the device, and each gap is recorded here.

| Wanted | What the API has | What the app does |
|---|---|---|
| Intake with photo, condition, notes and place | No endpoint for an intake, and none for files | Keeps the record and the photo on this device for 30 days. Another counter does not see them |
| "Received at counter" in the scan history | `POST …/scans` is for couriers only | The Intake tab is separate from Scan history |
| A dispatch bag | No bag and no endpoint for a group of shipments | The bag lives in memory until the app closes. The shipments' status does not change |
| Checking a bag's parcels at once | One shipment per call | One call per scan |
| Import of many shipments | `POST /shipments` takes one | One call per row, one after the other, below the limit of 600 calls a minute |
| Branches with their places | No branch endpoint | `branches.json` in the app. B001 to B005 are the codes the API knows; B006 to B012 are examples, and the API refuses them for a new shipment |
| The day's report for the whole branch | Nothing about intakes | The report covers this device only, and says so by what it lists |

## 12. Tests

What the app decides without a screen or a device is in a plain .NET library, [`ApexPost.Branch.Core`](ApexPost.Branch.Core), so it is
tested without the MAUI workload. The 65 tests are in [`ApexPost.UnitTests/BranchApp`](ApexPost.UnitTests/BranchApp):

| Tests | What they hold |
|---|---|
| `DispatchBagTests` | When a bag starts and how long it took, the limit of an empty and of a filled bag, duplicates and how often they were refused |
| `CsvShipmentReaderTests` | Quotes, line breaks and the order of columns, each reason for a bad row, the sample file, and that the app and the API's own validation agree on every limit |
| `ShipmentImporterTests` | The order of the rows, the two settings of the switch, Cancel during a call, and what a lost server leaves behind |
| `IntakeTests` | The shape of a tracking number, a photo without its metadata, the three meanings of a refused permission, and the report on a device in another language |

```powershell
dotnet test ApexPost.UnitTests --filter "FullyQualifiedName~BranchApp"
```

The camera, the location, the file dialogs and the pages have no automated tests. They were tried on the Android emulator and on Windows.
