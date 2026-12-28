# ApexPost Branch: design of the .NET MAUI app (Weeks 7 and 8)

`ApexPost.Branch` is the counter staff's app for Android and Windows. It signs in with a staff account, shows the
dashboard and the shipments, and creates, edits and deletes shipments. It keeps no data of its own and adds no business
rules: ApexPost API v2 decides what is valid, who may do what, and which status can follow which. The app shows its answers.

**This document describes the app as it was after Weeks 7 and 8.** Week 9 replaced some of it: our own MVVM classes by the
Community Toolkit, passing through constructors by routes with parameters, the one data service in `App` by a container, and
the dark-theme switch by a choice of System, Light and Dark. What is true now is in [WEEK9-DESIGN.md](WEEK9-DESIGN.md).

How to run it is in [README.md](README.md#weeks-7-and-8-the-branch-app-net-maui). Screenshots of every screen, against the
live API, are in [`docs/week7-8`](docs/week7-8/README.md).

| Section | Assignment part |
|---|---|
| [1. Project structure](#1-project-structure) | 1 |
| [2. From control to native view](#2-from-control-to-native-view) | 1 |
| [3. XAML decisions](#3-xaml-decisions) | 2 |
| [4. Layouts, screen by screen](#4-layouts-screen-by-screen) | 3 |
| [5. Controls and customisation](#5-controls-and-customisation) | 4 |
| [6. MVVM](#6-mvvm) | 5 |
| [7. Navigation](#7-navigation) | 6 |
| [8. Working with the API](#8-working-with-the-api) | 7 |
| [9. What the API does not support](#9-what-the-api-does-not-support) | 7, 8 |

## 1. Project structure

One project, two targets: `net10.0-android` and `net10.0-windows10.0.19041.0`. It references **`ApexPost.Client`** (the
Week 4 typed client) and nothing else of the back end, so it cannot reach an entity, a rule or the database by accident.

```text
ApexPost.Branch/
  App.xaml(.cs)          the one data service; sign-in page or Shell
  AppShell.xaml(.cs)     flyout, routes, the four flyout pages
  Routes.cs              the route names, used by the Shell, the bottom bar and the ViewModels
  MauiProgram.cs         fonts and handler customisations
  Models/                session, list query, dashboard numbers, status names, filter chip
  Services/              IShipmentDataService, its two implementations, error mapping, token handler, API address, theme
  Mvvm/                  ObservableObject, RelayCommand, AsyncRelayCommand, ViewModelBase, FormField
  ViewModels/            one per screen, plus the flyout header's
  Views/                 one page per screen, and the content views they are made of
  Controls/              StatusBadge, StatCard, ShipmentCard, FormFieldView, MessageBanner, BottomBar, ContentSwitcher, AdaptiveGrid, PageEvents
  Converters/            status to colour, status to words, UTC to local time, has-a-value, width to columns
  MarkupExtensions/      {ext:StatusText}
  Handlers/              the platform-free half of the handler customisations
  Platforms/Android/     activity, manifest, network rules, Android half of the handler customisations
  Platforms/Windows/     WinUI app, manifests, Windows half of the handler customisations
  Resources/             one icon, one splash, fonts, SVG images and styles, shared by both platforms
```

**Shared and platform code.** The build turns the one SVG icon, splash and image set into every size each platform needs.
Code in `Platforms/<name>` is compiled for that platform only. Three mechanisms keep the rest of the code free of it:

| Mechanism | Where | Why this one |
|---|---|---|
| `#if ANDROID` / `#elif WINDOWS` | [`ApiEnvironment.cs`](ApexPost.Branch/Services/ApiEnvironment.cs) | One value differs: the API's address. It is needed before any page exists, so not in XAML |
| `partial` methods, one half per `Platforms` folder | [`HandlerCustomisations.cs`](ApexPost.Branch/Handlers/HandlerCustomisations.cs) | Whole methods differ and use native types |
| `OnPlatform` / `OnIdiom` in XAML | [`Styles.xaml`](ApexPost.Branch/Resources/Styles/Styles.xaml), pages | Sizes and corners differ |

`OnPlatform` answers "Android or Windows?" and is used for looks. `OnIdiom` answers "phone, tablet or desktop?" and is used
for sizes; each has a `Default` or a tablet value. How many columns fit is a question of width, not of device, so section 4
answers it with the width.

**On Windows** the app is built without an installer (`WindowsPackageType` is `None`): `dotnet run` starts a plain
`.exe`, and nobody needs a certificate to install a package. `App` opens the window at 1180 × 860 and stops it at 760 × 600,
because below that the open flyout leaves too little room for a form.

**One MAUI version for every build.** The project file sets `MauiVersion` to 10.0.110. Without it the app gets the version of
the installed workload, which differs between SDKs: with 10.0.20 the *Sign in* button on Windows stayed disabled after a script
had filled in both fields, and with 10.0.110 it does not.

**After raising that version**, look at the Android status bar on every page and above the open flyout, in both themes.
[`HandlerCustomisations.Android.cs`](ApexPost.Branch/Platforms/Android/HandlerCustomisations.Android.cs) colours it through
parts of MAUI that are not a public contract: the `AppBarLayout` around a page's title, the id `flyoutcontent_appbar`, and a
flyout header that ends lower than 64 units from the top. If MAUI removes the id, the build fails. If it changes the layout,
the build still passes, and the clock could be hard to read or a strip could show in the wrong colour. Nothing else breaks.

## 2. From control to native view

A MAUI control such as `Entry` draws nothing. It is a cross-platform description: its text, its colours, its keyboard.
A **handler** turns the description into a real native control, and keeps the two in step.

```mermaid
flowchart LR
    E["Entry<br/>(virtual view, IEntry)"] --> H["EntryHandler<br/>PropertyMapper + CommandMapper"]
    H -->|net10.0-android| A["AppCompatEditText<br/>(an Android EditText)"]
    H -->|net10.0-windows| W["TextBox<br/>(WinUI 3)"]
    A -->|"text typed"| H
    W -->|"text typed"| H
    H --> E
```

1. When the page is shown, MAUI looks up the handler registered for `Entry`: `EntryHandler`.
2. The handler creates the platform's own control (`CreatePlatformView`): an `EditText` on Android, a `TextBox` on Windows.
3. Its **property mapper** is a dictionary from a property name to a method. Every entry runs once at the start, and again
   when that property changes: `Text` sets `EditText.Text` on Android and `TextBox.Text` on Windows.
4. Events go the other way: typing raises the native event, the handler sets `Entry.Text`, and the two-way binding carries
   it to the ViewModel.

Because the mapper is an ordinary dictionary, an app can add to it. That is how section 5 changes native details that MAUI
has no property for, without a custom control. It is also why the same page has an Android look on Android and a Windows
look on Windows: the controls are the platform's own.

## 3. XAML decisions

- **XAML compilation is on** for every page, in Debug as well as Release: `<MauiXamlInflator>XamlC</MauiXamlInflator>` in
  the project file. The XAML is compiled to IL during the build. A misspelt property, a missing resource type or a value of
  the wrong type is a build error with a file and line, not a crash when the page opens, and pages open faster because no
  XML is parsed on the device. The .NET 10 default is to parse the XAML at run time in Debug, which would hide such mistakes
  until a page is opened. (It found one here: `{StaticResource {x:Type Label}}` is not valid in MAUI, so the base styles have
  names.) The cost is no XAML Hot Reload.
- **Compiled bindings (`x:DataType`) are not used**; the assignment puts them out of scope. The compiler's hints about them
  (XC0022, XC0023, XC0025) are switched off in the project file, with the reason beside them.
- **`x:Class`** joins each file to its C# half. **`x:Name`** is used only where XAML or purely visual code needs the element:
  the root of a control that binds to its own properties, the items of the bottom bar, the shipments list (its column count
  follows its own width), the Shell's four contents.
- **`clr-namespace`** prefixes: `local` (routes), `controls`, `views`, `viewmodels`, `converters`, `ext` (markup extensions)
  and `api` (the typed client's assembly, for its `ShipmentStatus`).
- **Property elements** where a value is not text: `Border.StrokeShape`, `CollectionView.ItemTemplate`, `Label.Text` with a
  `MultiBinding`, `Button.Triggers`.
- **Attached properties**: `Grid.Row`, `AbsoluteLayout.LayoutBounds`, `BindableLayout.ItemsSource`,
  `SemanticProperties.Description`, and one of our own, `controls:PageEvents.AppearingCommand`.

| Markup extension | Example | Used for |
|---|---|---|
| `StaticResource` | `Style="{StaticResource Card}"` | What never changes while the app runs |
| `DynamicResource` | `{DynamicResource Surface}` | Every themed colour, so a theme switch repaints open pages |
| `Binding` + converter | `{Binding Status, Converter={StaticResource StatusColor}}` | The badge's colour and words, local times, the list's columns |
| `Binding` + `StringFormat` | `StringFormat='{0:F2} kg'` | `2.50 kg`, dates |
| `x:Static` | `{x:Static local:Routes.Shipments}`, `{x:Static api:ShipmentStatus.Failed}` | Routes and statuses, never typed twice |
| `OnPlatform`, `OnIdiom` | `{OnIdiom Phone=28, Default=30}` | Sizes and corners, section 1 |
| `RelativeSource`, `x:Reference` | `{RelativeSource AncestorType={x:Type viewmodels:ShipmentsViewModel}}` | From an item to its screen's command |
| **Our own**: `{ext:StatusText InTransit}` | `Title="{ext:StatusText OutForDelivery}"` | A status in the same words as the badges. A status the API does not have does not compile |

**Styles** are in one place, `Resources/Styles`: `Colors.xaml` (brand and status colours, the same in both themes),
`LightTheme.xaml` and `DarkTheme.xaml` (the same keys, different colours) and `Styles.xaml`. Styles without a key are
implicit (`Label`, `Button`, `Entry`, `Picker`, every page); named ones build on each other with `BasedOn`, for example
`BaseButton` → `SecondaryButton` → `ChipButton`.

**Visual states.** `VisualStateManager` changes a look with a control's state, without code. The base button style has a
`Disabled` state (45% opacity), so every button shows when its command cannot run. The flyout's item template in
`AppShell.xaml` has a `Selected` state that marks the open page.

**Themes.** [`ThemeService`](ApexPost.Branch/Services/ThemeService.cs) swaps the theme dictionary while the app runs. It
starts with the device's theme, and remembers the choice made in Settings. It also sets `UserAppTheme`, so the dialogs and
pickers that the platform draws match.

The choice is **stored on the device** with MAUI's `Preferences`, as one true or false under the key `theme`. It is the only
thing the app stores: the token, the session and the shipments are in memory only.

## 4. Layouts, screen by screen

| Screen | Layout | Why |
|---|---|---|
| Sign-in | `VerticalStackLayout` in a `ScrollView`, at most 420 wide | A short column in one order; it scrolls when the keyboard covers half a phone |
| Dashboard | `Grid` for the cards (`AdaptiveGrid`, below): 2 columns on a phone or in a narrow window, 3 where there is room | The cards must line up in rows and columns and share the width equally |
| Dashboard | `FlexLayout` for the quick actions | Buttons of different widths that wrap when the row is full |
| Dashboard | `BindableLayout` on a `VerticalStackLayout` for the latest five | A few rows inside a page that scrolls; a `CollectionView` must not be in a `ScrollView` |
| Shipments | `AbsoluteLayout` around the page | The "+ New" button and the bottom bar float over the list, at a corner and at the centre |
| Shipments | `Grid` rows `Auto,Auto,Auto,*,Auto` | The list gets all the height that the search, chips and pager leave |
| Shipments | `FlexLayout` for the status chips | Seven chips: several lines on a phone, one on a desktop |
| Shipments | `CollectionView` with a `GridItemsLayout`: 1, 2 or 3 columns, by the list's width | Only the visible rows exist; it scrolls by itself, so there is no `ScrollView` around it |
| Details, overview | `Grid` of label and value; the two cards are side by side where both fit, otherwise stacked (`AdaptiveGrid`) | Values line up whatever the length of their labels |
| Details, scan history | `CollectionView` | A list of any length |
| New and edit | `ScrollView` > `VerticalStackLayout` > `Grid` rows of fields: name and phone are side by side where both fit, otherwise stacked (`AdaptiveGrid`) | A form longer than a phone; short fields share a row where there is room |
| New | `HorizontalStackLayout` for Save and Cancel | Two buttons side by side |
| Edit | `FlexLayout` for Save, Cancel and Delete | Three buttons may not fit one row with large text |
| Settings | `Grid` in cards | A label and its value, a label and its switch |
| Bottom bar | `HorizontalStackLayout` of three equal items | One row, sized by its content |

**Columns follow the width, not the device.** [`AdaptiveGrid`](ApexPost.Branch/Controls/AdaptiveGrid.cs) is a `Grid` with a
`MinimumColumnWidth` and a `MaximumColumns`. When its size changes it works out how many columns fit and puts its children in
the cells in reading order. The columns of a `CollectionView` are a number, so the shipments list binds its `Span` to its own
width through `WidthToColumnsConverter`. Both also react when a desktop window is resized:

| Window on Windows | Dashboard cards | Shipments list | Details, name and phone |
|---|---|---|---|
| 760 wide (the narrowest) | 2 columns | 1 | stacked |
| 1180 (at the start) | 3 | 2 | side by side |
| 1600 | 3 | 3 | side by side |

The Shell adapts by device: the flyout slides in on a phone (`Flyout`) and stays open on a desktop (`Locked`).

## 5. Controls and customisation

**Reusable controls** with `BindableProperty`: `StatusBadge` (`Status`), `StatCard` (`Title`, `Value`, `AccentColor`,
`Command`, `CommandParameter`), `FormFieldView` (`Title`, `Error`, and any input inside it, through a `ControlTemplate`),
`MessageBanner` (`Message`, `CanRetry`, `RetryCommand`), `BottomBar` (`ActiveRoute`), `ContentSwitcher` (`SelectedIndex`) and
`AdaptiveGrid` (`MinimumColumnWidth`, `MaximumColumns`).

**Two more dashboard cards than asked for.** The brief names four: shipments today, in transit, delivered and failed. *Out for
delivery* and *Awaiting pickup* were added, because those are the parcels the counter still has to act on or answer for. They
cost no extra kind of call: like the others, each is the `totalCount` of one status.

**The branch field** is a `Picker` with the known codes, and *Type a code…* as its first choice, which opens an `Entry` in the
same field. Where no shipment exists yet no code is known, and the `Entry` opens by itself. The API checks the code either way,
and its message, such as "Branch B999 does not exist.", appears at the field.

**The icons of the bottom bar** are vector paths (`Path` with a `Geometry` in `BottomBar.xaml`), not image files. An item
changes the icon's colour with its state, and a path takes a `Fill`; an image would need one file for each colour.

**Handler customisations**, all made once in `MauiProgram` through the mappers:

| Mapper | Method | Android | Windows |
|---|---|---|---|
| `EntryHandler`, `PickerHandler` | `AppendToMapping` | Hides the underline (a transparent background tint) | Removes the border and fill, also while the field has the focus |
| `ButtonHandler` | `AppendToMapping` | No capitals, letter spacing or shadow | An amber ring around the button that has the keyboard focus, instead of WinUI's black and white one |
| `PageHandler` | `AppendToMapping` | The bar behind the clock takes the theme's colour, on every page and above the flyout. Dark clock and battery icons on the light sign-in page, which has no such bar | Not needed |

The first one has a reason: `FormFieldView` draws the field's border and turns it red when the API refuses the value. With
the native line still there, each field would have two borders.

The Windows button first got a hover colour through the resource `ButtonBackgroundPointerOver`. It was dropped: MAUI sets the
same resources when it maps the button's background, WinUI refuses to overwrite one that is already set (0x800F0902), and
removing it first left enabled buttons without their colour. A handler customisation should stay away from what MAUI maps
itself.

**Differences to see** between the platforms, from `OnPlatform` in the styles:

| | Android | Windows |
|---|---|---|
| Buttons | Round ends, 48 high for a finger | Corners of 4, 36 high for a mouse |
| Cards | Corners of 16, more padding | Corners of 6, compact |
| Status badges | Round | Almost square |
| Fields | Corners of 12 | Corners of 4 |
| Bottom bar | A pill | A rounded rectangle |

**Found by running it**, and fixed without platform code in the pages:

- On Android the keyboard covered the lower half of a form. The three pages with a form now have `SafeAreaEdges="All"`, and
  the activity resizes (`SoftInput.AdjustResize`), so the field being filled in stays above the keyboard.
- On Android the area behind the clock kept the light theme's blue in the dark theme, and was white above the flyout in the
  light one, which hid the clock. Android draws it with the app bar under it, whose colour the Shell leaves as it was. The
  `PageHandler` customisation paints both app bars and the top of the flyout, and again on each theme switch.
- On Windows the window's title was black on the dark theme, because Windows colours it for its own theme. `App` sets a
  `TitleBar` whose colours are `DynamicResource`s, so it follows the app's theme.

## 6. MVVM

```mermaid
flowchart TB
    subgraph Views["Views (XAML)"]
        P["Pages and content views"]
    end
    subgraph VMs["ViewModels"]
        VM["SignIn, Dashboard, Shipments, ShipmentDetails,<br/>CreateShipment, EditShipment, Settings, AppShell"]
        B["ViewModelBase: IsBusy, Message, CanRetry, RunAsync"]
        O["ObservableObject: SetProperty"]
        C["RelayCommand, AsyncRelayCommand"]
    end
    subgraph Services
        I["IShipmentDataService"]
        M["InMemoryShipmentDataService<br/>(Week 7)"]
        A["ApiShipmentDataService<br/>(Week 8)"]
    end
    T["ApexPost.Client<br/>ApexPostClient (Week 4)"]
    API["ApexPost.Api v2"]

    P -->|"bindings, commands"| VM
    VM --> B --> O
    VM --> C
    VM --> I
    I -.- M
    I -.- A
    A --> T -->|"HTTPS, Bearer JWT"| API
```

- **Code-behind** holds `InitializeComponent`, the `BindingContext` and, in the controls, bindable properties and purely
  visual code. No page has an event handler: a page loads through `PageEvents.AppearingCommand`, and a tap on a shipment
  runs `SelectionChangedCommand`.
- **The data service is created once**, in `App`, and handed on through constructors. There is no DI container. Changing
  the app from sample data to the live API is one line, and no page or ViewModel changes:

  ```csharp
  _data = new ApiShipmentDataService(ApiEnvironment.BaseAddress);   // Week 7: new InMemoryShipmentDataService()
  ```

- **`ObservableObject`, `RelayCommand` and `AsyncRelayCommand` are our own**; there is no MVVM package.
- **An API command cannot run twice.** `AsyncRelayCommand` refuses to start while it runs, and `ViewModelBase.BusyCommand`
  also refuses while any other command of the screen does. Both raise `CanExecuteChanged`, so the buttons go grey.
- **No command can close the app.** `ICommand.Execute` is an `async void`, where an error that nobody catches ends the
  process. `AsyncRelayCommand` catches it and hands it to its `onError` method, which every command must be given.
  `ViewModelBase` makes the commands, also those that only open a page (`NavigationCommand`), and shows the error in the
  screen's message banner. The bottom bar has no ViewModel, so it shows an alert.
- **`RunAsync`** is the only way a ViewModel calls the service. It sets `IsBusy`, clears the old message, and turns a
  failure into a message, so a failed call cannot crash the app or leave the spinner turning.
- **`CanExecute` and required fields.** Sign in needs both fields and Save needs all of them. That is all the app checks,
  apart from turning the typed weight into a number, because the API's JSON has no place for text there.
- **`FormField`** is the text of one field, bound two-way, and its message, bound one-way. Typing clears the message.
- **Collections** that change on screen are `ObservableCollection`: shipments, filter chips, the dashboard's latest shipments,
  scans and branch codes.
- **The list keeps the search it shows.** The text in the box counts once *Search* is pressed. Next, Previous, a status chip and
  Refresh use that search, not text that is still being typed. A dashboard card clears it, so the list has as many shipments
  as the card says.
- **A page that appears during a call loads after it.** A button is refused while the screen is busy, but the list must not
  be: a dashboard card may just have asked for other shipments. `ViewModelBase.AppearingLoad` waits for the running call and
  then loads. `ShipmentsViewModel` drops the answer to the old question, so the old list never shows under the new filter.
- **The branch codes are asked for until the API has given some.** The ViewModel remembers that it has them. The number of
  codes in the picker would not tell, because a typed code joins them after a save.

ViewModels do call `Shell.Current` to change pages and to ask for confirmation. A navigation service would hide that, but
the assignment puts one out of scope, and there is one way to do each.

## 7. Navigation

```mermaid
flowchart TB
    S["Sign-in page<br/>(root of the window)"] -->|"signed in: the window's root becomes AppShell"| D
    subgraph Shell["AppShell: flyout, bottom bar"]
        D["//dashboard"]
        L["//shipments"]
        N["//newshipment"]
        G["//settings"]
        X["Shipment details"]
        E["Edit shipment"]
        D <-->|GoToAsync| L
        L <-->|GoToAsync| G
        D -->|GoToAsync| N
        L -->|"PushAsync(shipment)"| X
        D -->|"PushAsync(shipment)"| X
        X -->|"PushAsync(shipment)"| E
        E -->|"saved or cancelled: PopAsync"| X
        E -->|"deleted: PopToRootAsync"| R["The page it was opened from:<br/>shipments or dashboard"]
        N -->|"saved or cancelled: GoToAsync"| L
    end
    G -->|"Sign out"| S
    Shell -->|"any 401: Session expired"| S
```

- **The window has two roots.** Before sign-in it is the sign-in page alone; after it, `AppShell`. Nothing of the Shell
  exists until somebody has signed in, and Back cannot return to a page of an ended session.
- **Flyout pages** are reached by absolute routes, `//shipments`. The names are constants in `Routes.cs`, which the
  `FlyoutItem`s, the bottom bar and the ViewModels all use, so they always match.
- **List → details → edit** uses `Navigation.PushAsync`, inside the Shell's own navigation stack (there is no
  `NavigationPage`). The shipment goes from one ViewModel to the next through its constructor.
- **After a change** the page returned to loads again from the API, because loading is tied to the page appearing. Nothing
  is patched in memory, so what is shown is what the API has.
- **After a delete** the details page is about a shipment that is gone, so `PopToRootAsync` skips it. Each flyout page has its
  own stack: that is the list for a shipment opened from the list, and the dashboard for one opened from the dashboard.
- **Details** has a small header, *Overview* and *Scan history*, that swaps one `ContentView` for the other in a
  `ContentSwitcher`. The page, its ViewModel and the loaded shipment stay.
- **The bottom bar** is our own `ContentView`. Each page sets `ActiveRoute` to its own route: that item is highlighted, and
  its command cannot execute, so tapping it does not open the page again.

## 8. Working with the API

| Screen | Call | Endpoint (API v2) |
|---|---|---|
| Sign-in | `SignInAsync` | `POST /api/v2/auth/token` |
| Dashboard | `ListShipmentsAsync`, one page of one shipment per status for its `totalCount`, and the latest shipments | `GET /api/v2/shipments?status=&page=&pageSize=` |
| Shipments | `ListShipmentsAsync`; `FindShipmentAsync` when a tracking number is searched for | `GET /api/v2/shipments?status=&city=&page=&pageSize=`, `GET /api/v2/shipments/{trackingNumber}` |
| Details | `GetShipmentAsync`, `ListScansAsync`, at the same time | `GET /api/v2/shipments/{trackingNumber}`, `GET …/scans` |
| New shipment | `CreateShipmentAsync`; `ListShipmentsAsync` for the branch codes | `POST /api/v2/shipments` |
| Edit | `UpdateShipmentAsync` when the details changed, `UpdateShipmentStatusAsync` when the status did | `PUT /api/v2/shipments/{trackingNumber}`, `PATCH …/status` |
| Edit, Delete | `DeleteShipmentAsync`, after a confirmation | `DELETE /api/v2/shipments/{trackingNumber}` |
| Settings | None. Sign out forgets the token | |

**The token** is kept in one object in memory, [`BearerTokenHandler`](ApexPost.Branch/Services/BearerTokenHandler.cs),
which adds it to every request. It is never stored, logged or shown, and closing the app forgets it.

**Errors.** [`ApiErrorMapper`](ApexPost.Branch/Services/ApiErrorMapper.cs) turns everything the typed client can throw into
one exception type with a message for the person at the counter:

| Answer | What the app shows |
|---|---|
| 400 | Each message from `errors` next to its field; one that has no field goes above the form |
| 401 on sign-in | The API's "The email or password is incorrect." |
| 401 on any other call | Clears the token, back to the sign-in page: "Session expired. Sign in again." |
| 403 | "You don't have permission to do this." On sign-in, the API's own reason, because it says which accounts may use the app |
| 404 | "Shipment not found. It may have been deleted." |
| 409 | The API's `detail`, for example which status does not allow the change. For a new shipment the tracking number is marked too |
| 429 | "Too many attempts. Wait a minute and try again." |
| No answer in 30 seconds, or no connection | "Can't reach the server. Check the connection and try again.", with **Retry** |
| 500, or an unreadable answer | "The server had a problem. Try again in a moment.", with **Retry** |

**Buttons are not hidden by role.** The app shows *Edit*, *Save* and *Delete* to an auditor too, and shows the API's
refusal. Hiding them would put a second copy of the role rules in the app, and the refusal has to be handled anyway.

**The API's address** is in one place, `ApiEnvironment.cs`:

| Platform | Address | Why |
|---|---|---|
| Windows | `https://localhost:7180` | The API's development address, with the ASP.NET Core development certificate |
| Android emulator | `http://10.0.2.2:5180` | Inside the emulator `localhost` is the emulator; `10.0.2.2` is the computer. HTTP, in Development only, because the emulator does not trust the development certificate |

Android blocks unencrypted traffic by default. `Platforms/Android/Resources/xml/network_security_config.xml` allows it for
`10.0.2.2` and for no other host, so the app still cannot send anything unencrypted to a real server.

## 9. What the API does not support

The assignment allows no back-end change, so these are recorded here and not worked around with rules in the app.

| Wanted | What the API has | What the app does |
|---|---|---|
| Staff change a status on the edit page | `PATCH …/status` is for the **Courier** role only, and couriers cannot sign in with a staff account | Sends the change and shows the 403. If the details were saved first, the message says so |
| Counter clerks and branch managers use the app | `POST /auth/token` gives a token to the **Administrator** and **Auditor** accounts only; the others get a 403 | Shows the API's reason on the sign-in page |
| Numbers for the dashboard | No summary endpoint | Asks for one shipment per status and uses `totalCount`: six small calls |
| "Delivered today", "failed today" | Shipments can be filtered by status and city, not by date, and carry no delivery date | *Created today* is counted from the newest-first list; the other cards are totals, and are named without "today" |
| A list of branches for the picker | No branch endpoint in v2 | Offers the branch codes found on the latest 50 shipments, and *Type a code…* for any other. The API checks the code |
| Search by recipient or part of a word | `city` matches a whole city name; nothing searches text | The search box takes a whole city name or a full tracking number, and says so |
| Sign out | No endpoint; a token is valid until it expires (30 minutes) | Forgets the token, which was only in memory |
| Android over HTTPS | The development certificate is for `localhost` | A second, HTTP-only instance of the API for the emulator, in Development (README) |
