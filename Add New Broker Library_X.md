# Add New Broker: `Library_X` (technical guide)

This guide describes how to implement and package a new broker module (`Library_*`) using the **public contracts provided by the `EventViewer.Contract` project**. A broker module must reference **only** `EventViewer.Contract` at compile time (not `EventViewer.Library`, `EventViewer.Controls`, or `EventViewer`), plus its own dependencies.

A broker module also contains **no user interface**: it never opens a window itself. When the broker
needs its own views, they live in a separate **views module** — see §9.

A broker module is discovered and loaded through:

- **Assembly-level attributes** declared in the broker module `AssemblyInfo.cs`
- **Conventional type discovery** inside the broker assembly (suffix-based)

---

## 1) Discovery and loading (overview)

`EventViewer.Library.Helpers.BrokerHelper.CheckManagedBrokers()` scans broker folders and builds an in-memory registry (`BrokerHelper.ManagedBrokers`). The application runs it at startup and every time the brokers are changed from the configurator.

For each broker folder it:

1. Locates a DLL which name contains `Library_`.
2. Reads assembly metadata to extract:
   - `[assembly: Broker(...)]`
   - `[assembly: BrokerDependency(...)]` (0..N entries)
   - `[assembly: BrokerViewsModule(...)]` (optional, see §9)
3. Verifies that all declared dependency DLLs exist in the same folder.
4. When a views module is declared, verifies it exists and matches the declared version, then copies
   it (and the managed assemblies **it** declares as `[BrokerDependency]`) into the application
   folder, so that its views can be registered at startup.
5. Compares the `EventViewer.Contract` version the broker library (and its views module) was compiled
   against with the one the application uses. A mismatch does **not** skip the broker: it is logged,
   reported to the user in a single message at startup, and asked for confirmation when the broker is
   installed from the configurator (see §6). `EventViewer.Contract` is not strong-named, so without
   this check a mismatch would only show up later as missing types or methods.
6. Creates a `BrokerModel` with:
   - broker key/name
   - display label
   - broker assembly version
   - dependency list (managed vs native + load order + required version for managed assemblies)
   - views module name (if any)
   - Contract version warning (if any)

To activate a broker, a host typically:

- calls `BrokerHelper.LoadBrokerDlls(brokerModel)` to register assemblies
- calls `EventViewer.Contract.Broker.BrokerFactory.CreateBroker(brokerModel)` to create the `IBrokerService`
- calls `BrokerFactory.GetFeatures(brokerModel)` to enable/disable features in the host

---

## 2) Broker module requirements

### 2.1 Project

- Output: `Library_X.dll`
- Target: **.NET Framework 4.8**
- Reference: `EventViewer.Contract` (project/assembly) + all dependencies needed by your broker
- Compile against the **same `EventViewer.Contract` version** shipped with the application: a broker
  built against another version is still loaded, but the user is warned that it may not work (§1)
- Repository: a broker lives in its own repository (for example `EventViewer.Brokers.X`, holding
  `Library_X`, the optional views module and the optional common project), not in the application
  repository. The application repositories are gathered by `EventViewer.Master`, a solution that has them
  as git submodules.
- Reference the Contract in a way that works in both situations, with a small `.props` file imported by
  the csproj in place of a `ProjectReference` (the same for `EventViewer.Library`, only for the views
  module):

      <Project xmlns="http://schemas.microsoft.com/developer/msbuild/2003">
        <PropertyGroup>
          <EventViewerDepsDir>$(MSBuildThisFileDirectory)Assemblies\EventViewer\</EventViewerDepsDir>
        </PropertyGroup>
        <!-- inside EventViewer.Master: EventViewerMasterRoot is defined by its Directory.Build.props -->
        <ItemGroup Condition="'$(EventViewerMasterRoot)' != ''">
          <ProjectReference Include="$(EventViewerMasterRoot)EventViewer.App\EventViewer.Contract\EventViewer.Contract.csproj">
            <Project>{GUID of EventViewer.Contract}</Project>
            <Private>False</Private>
          </ProjectReference>
        </ItemGroup>
        <!-- standalone repository: the DLL exported by the application build, committed in the repository -->
        <ItemGroup Condition="'$(EventViewerMasterRoot)' == ''">
          <Reference Include="EventViewer.Contract">
            <HintPath>$(EventViewerDepsDir)EventViewer.Contract.dll</HintPath>
            <Private>False</Private>
          </Reference>
        </ItemGroup>
      </Project>

  `Private=False` keeps the Contract out of the broker output: the application already loaded it.
  When the Contract changes, export the DLLs again (`Tools\Export-Dependencies.ps1` in
  `EventViewer.Master`) and commit them in the broker repository.
- Do not use `$(SolutionDir)` in project files or build events: the solution differs between the
  standalone repository and `EventViewer.Master`. Use `$(ProjectDir)` / `$(TargetDir)`.
- List in `packages.config` every NuGet package a project references: a restore only downloads the
  listed ones, so a package missing from the file breaks the build on a clean clone.
- Do **not** reference any UI assembly (`PresentationFramework`, `WindowsBase`, `System.Windows.Forms`,
  `WPF_Core`, …) unless the broker really needs it: the user interface belongs to the views module (§9).
  The only UI a broker library invokes directly is through the Contract facades
  (`MessageViewHelper` for messages/confirmations/wait windows, `ViewHelper` for its own views).
  `MessageViewHelper` can be called from any thread, even before the main window is ready: messages
  raised too early are queued and shown as soon as it is.

### 2.2 Broker identity and assembly naming

A broker is identified by the **broker key** declared in `[assembly: Broker("...")]`.

Recommended conventions:

- Broker key: `X`
- Main broker DLL: `Library_X.dll`

This alignment is important because `BrokerFactory` resolves the broker assembly name as:

- `BrokerFactory.GetBrokerAssemblyName(broker) => $"Library_{broker.Name}"`

---

## 3) Assembly attributes (AssemblyInfo.cs)

Broker discovery is driven by assembly attributes.

### 3.1 `[assembly: Broker(...)]`

Namespace:

- `using EventViewer.Contract.Broker.Attributes;`

Usage:

- `[assembly: Broker("X")]`
- `[assembly: Broker("X", "Human readable label")]`

Meaning:

- First parameter (`Broker`) is the unique broker key used for identification.
- Second parameter (`BrokerLabel`) is a display label that a host may show.

Examples:

- `[assembly: Broker("X")]`
- `[assembly: Broker("X", "My Custom Broker")]`

### 3.2 `[assembly: BrokerDependency(...)]` (repeatable)

Attribute:

- `[assembly: BrokerDependency("DependencyName", isManagedAssembly: false, loadOrder: N)]`
- `[assembly: BrokerDependency("DependencyName", isManagedAssembly: true, loadOrder: N, version: "A.B.C.D")]`

Rules:

- `DependencyName` is the DLL name **without extension**.
- The file `<DependencyName>.dll` must exist in the broker folder.
- `isManagedAssembly`:
  - `true`: it will be registered as a managed assembly
  - `false`: it is treated as a required native/unmanaged dependency (presence is required)
- `loadOrder` (`uint`) is used to sort dependencies (lower numbers loaded first).

- **`version` is mandatory when `isManagedAssembly == true`.** The attribute constructor throws
  `ArgumentException` if it is missing or blank. EventViewer validates the dependency assembly
  version at discovery time and **skips the broker** if it does not match.
- `version` is ignored (and can be omitted) for native dependencies.

Notes:

- Dependencies are registered before the main broker DLL.

### 3.3 `[assembly: BrokerViewsModule(...)]` (optional)

Attribute:

- `[assembly: BrokerViewsModule("EventViewer.Views.X", "A.B.C.D")]`

Declares that the broker ships a **views module** (§9). The application verifies that
`EventViewer.Views.X.dll` exists in the broker folder and that its `AssemblyFileVersion` matches the
declared version, then copies it into the application folder. A missing module or a version mismatch
**skips the broker**.

#### Example AssemblyInfo snippet

    using EventViewer.Contract.Broker.Attributes;
    using System.Reflection;

    [assembly: AssemblyTitle("Library_X")]

    [assembly: Broker("X", "My Custom Broker")]

    [assembly: BrokerDependency("SomeManagedDependency", true, 1, "1.0.0.0")]
    [assembly: BrokerDependency("SomeNativeDependency", false, 2)]
    [assembly: BrokerDependency("X.Common", true, 3, "1.0.0.0")]

    [assembly: BrokerViewsModule("EventViewer.Views.X", "1.0.0.0")]

## 4) Required runtime types inside `Library_X`

### 4.1 Broker service (`IBrokerService`)

Implement:

- `EventViewer.Contract.Broker.Interfaces.IBrokerService`

Key members:

- `bool IsConnected { get; }`
- `Assembly[] MessagesDefinitions { get; }`
- `void SetArea(string area)`
- `void LoadAndRegisterDefinitionAssemblies()`
- `bool Connect(IConnectionInfo connectionInfo)`
- `void Disconnect()`
- `event EventHandler<MessageBuffer> MessageReceived`
- `event EventHandler ConnectionDown`
- `event EventHandler ConnectionUp`
- `void Send(object message, object messageId = null)`
- `void Send(MessageBuffer message)`
- `void Dispose()`

#### Message emission

When you receive a message from the underlying broker, raise `MessageReceived` with a `MessageBuffer`
(both `MessageBuffer` and `MessageHeader` live in `EventViewer.Contract.Models`):

- `MessageBuffer.Header` (a `MessageHeader`) must include meaningful metadata:
  - `ReceivedDate`
  - `Host`, `IpAdd`, `Source`
  - `MessageName` (used by hosts for labeling/filtering or as a char ID)
  - `MessageCode` (if the broker uses a numeric identifier, optional)
- `MessageBuffer.Message` contains the payload.

When the payload is deserialized by the broker (for example with a `BinaryFormatter`), the sender may
have used another version of an assembly the broker loads too, such as the broker client DLL itself.
The application resolves the request with the loaded assembly of the same name and public key token,
whatever its version, and logs a warning once per requested version. The serialized types must stay
compatible across the versions.

#### Connection lost and restored

The host does not disconnect when the connection drops: it keeps the session and expects the broker
to restore it.

- Raise `ConnectionDown` when the connection with the broker is lost while connected. The footer shows
  **Connection lost** and `IsConnected` of the host stays `true`.
- Raise `ConnectionUp` when the connection is restored: the footer goes back to **Connected**.
- Events raised while the host is not connected (for example during `Disconnect`), or by a broker
  service that has been replaced, are ignored. A drop caused by `Disconnect` must not be reported.
- Log the drop with `showBanner: true` (§4.3) so the user also sees a banner above the message list.
- If the underlying client does not report the restored connection, check its state cyclically after
  the drop (for example with a timer every few seconds), and start a new attempt when the client gives
  up reconnecting.

#### Definitions

The Event Viewer app needs message definition assemblies:

- implement `LoadAndRegisterDefinitionAssemblies()` to load assemblies for the current area.
- set `MessagesDefinitions` accordingly.

### 4.2 Connection info (`IConnectionInfo`)

`Connect` does **not** receive an address/port pair: it receives an `IConnectionInfo` instance
produced by the broker itself. This lets every broker declare its own connection parameters, which
the host renders dynamically in the connection popup.

Implement:

- `EventViewer.Contract.Broker.Interfaces.IConnectionInfo`, preferably by inheriting
  `EventViewer.Contract.Broker.ConnectionInfoBase` (it already provides `Address`).

Members:

- `string Address { get; set; }` — provided by `ConnectionInfoBase`
- `string ToString()` — serialize the connection info to a single string (this is what gets persisted
  in the address list)
- `IConnectionInfo FromString(string connectionInfo)` — parse that string back and **return `this`**

Declare each user-editable field with `EventViewer.Contract.Broker.Attributes.ConnectionField`:

- `[ConnectionField("Display name")]`
- `[ConnectionField("Display name", "Tooltip shown in the UI")]`

The host builds the connection form from these attributes, so any property without
`[ConnectionField]` will not be editable by the user.

Example:

    internal class XConnectionInfo : ConnectionInfoBase
    {
        // Optional field: when null the broker uses its own default port
        [ConnectionField("Port", "Port of the host to connect to")]
        public int? Port { get; set; }

        public override string ToString() => Port.HasValue ? $"{Address}:{Port}" : Address;

        public override IConnectionInfo FromString(string connectionInfo)
        {
            var parts = connectionInfo.Split(':');
            Address = parts[0];
            if (parts.Length > 1)
            {
                if (int.TryParse(parts[1], out int port))
                    Port = port;
                else
                    Logger_Manager.LogError("Invalid port format. Expected format: 'address:port' or 'address'");
            }

            return this;
        }
    }

Inside `Connect`, cast the argument to your own type to read the broker-specific fields.

### 4.3 Logging (`Logger_Manager`)

Brokers **must not** take a log delegate and **must not** reference `WPF_Core` for logging. Use the
Contract logging facade:

- `EventViewer.Contract.Logging.Logger_Manager`

Available methods (all take an optional `showBanner` flag and an optional `methodName`, filled
automatically via `[CallerMemberName]`):

- `LogDeep(string)` — verbose/diagnostic tracing
- `LogDebug(string)`, `LogInfo(string)`, `LogWarn(string)`, `LogError(string)`, `LogFatal(string)`
- `LogException(Exception)` — writes the exception details plus all inner exceptions

Status banners:

- Pass `showBanner: true` for the few events the user must notice while working, for example a lost
  connection: besides being logged, the message appears as a **banner above the message list** of the
  Home view, and stays there until the user closes it. Repeated messages are grouped in a single
  banner with an occurrence count.
- Keep it for exceptional conditions: routine messages belong in the log only.

      Logger_Manager.LogWarn("Connection with the X server lost", true);

Notes:

- The facade is wired at startup by the host (`EventViewer.Library.Logging.Logger_ManagerHost`) to the
  real `WPF_Core` logger; a broker only calls the static methods.
- Logs written through `Logger_Manager` also feed the Log Viewer page and the status banners. Writing
  to `WPF_Core.Helpers.LoggerHelper` directly bypasses both.
- The effective verbosity is the log level configured by the user in the configurator.
- Logs written before the application has started (for example from the broker service constructor)
  are kept in memory and written as soon as the WPF_Core logger is ready.
- `Logger_Manager` is the only logging API of the Contract: the old `EventViewer.Contract.Logging.Logger`
  has been removed.
- A broker that writes its own log files (for example a native client) purges them with the retention
  configured by the user: `Logger_Manager.LogPurgeDays` (0 or less = purge disabled), already set when
  the broker service is created: delete the files older than that number of days, for example from the
  broker service constructor.

### 4.4 Message definitions updater (`IMessageDefinitionUpdater`)

`IMessageDefinitionUpdater` inherits `IProgressReporter`
(`EventViewer.Contract.Broker.Interfaces.Features`), so an updater always exposes its progress and
**never** touches a UI control:

- `event EventHandler<int> ProgressInitialized` — raised when the total amount of work is known
- `event EventHandler<int> ProgressChanged` — raised with the work done so far
- `event EventHandler ProgressCompleted` — raised when the operation ends, successfully or not

The caller decides how to show it (for example passing the reporter to
`MessageViewHelper.CreateWait(...)` or to `Utils.RunOperationWithWait(...)`, which display a wait
window with a progress bar). An updater that has nothing to report simply never raises the events.

### 4.5 Message subscription configuration (`IMessageConfigurationService`)

A broker that lets the user choose which messages to subscribe exposes them as
`EventViewer.Contract.Models.IMessageConfiguration` (`MessageName`, `MessageType`, `IsEnabled`;
it inherits `INotifyPropertyChanged`). The Contract intentionally provides **no** base
implementation: each module writes its own — typically the views module, whose entity also carries
the persistence data, so the same instance travels from storage to the view and back to the broker
without any mapping.

### 4.6 Type discovery inside the broker assembly

`EventViewer.Contract.Broker.BrokerFactory` resolves each required type by **exact full name** inside
the broker assembly:

- `Library_X.X<Suffix>`

where `X` is the broker key from `[assembly: Broker("X")]`. If that exact type is not found, it falls
back to the first non-abstract, non-interface type in the assembly assignable to the requested
interface.

Your broker assembly must include:

| Suffix | Interface | Resolved by |
| --- | --- | --- |
| `BrokerService` | `IBrokerService` | `BrokerFactory.CreateBroker` |
| `ConnectionInfo` | `IConnectionInfo` | `BrokerFactory.CreateConnectionInfo` |
| `BrokerFeatures` | `IBrokerFeatures` (best if inheriting `BaseBrokerFeatures`) | `BrokerFactory.GetFeatures` |
| `MessageDefinitionsUpdater` | `IMessageDefinitionUpdater` | `BrokerFactory.GetMessageDefinitionUpdater` |

Examples:

- `XBrokerService : IBrokerService`
- `XConnectionInfo : ConnectionInfoBase`
- `XBrokerFeatures : BaseBrokerFeatures`
- `XMessageDefinitionsUpdater : IMessageDefinitionUpdater`

> Note the broker key is repeated in the type name, so a broker keyed `XBroker` ends up with
> `XBrokerBrokerService`. That double `Broker` is expected.

Each of these types is instantiated with `Activator.CreateInstance`, so they all need a **public
parameterless constructor**.

---

## 5) Feature advertisement (`IBrokerFeatures`)

Recommended:

- `XBrokerFeatures : BaseBrokerFeatures`

`BaseBrokerFeatures` infers feature flags by scanning the broker assembly for concrete types implementing feature interfaces:

- `IAutoLIsten` → AutoListen
- `IMessageConfigurationService` → MessagesManualSubscribe
- `ISimulator` → SimulationAllowed
- `IDictionaryDefinitions` → ManualWriterAllowed + MessagesDefinitionAllowed
- `IMessageDefinitionUpdater` → MessagesUpdateAllowed
- `ISimulationMessagesLoader` → DecodeFilesForSimulation
- `IGrouping` → GroupingAllowed
- `IRecording` → MessagesRecordingAllowed
- `IMessageCompare` → MessagesCompare

To advertise a feature to the host, implement the corresponding interface in:

- your `XBrokerService`, or
- any other non-abstract type in the broker assembly.

Rules applied by the host on top of the advertised flags:

- **Simulation wins over AutoListen.** Listening and simulation are mutually exclusive (simulation
  starts only while the application is not listening), so when a broker advertises both `ISimulator`
  and `IAutoLIsten`, the application ignores AutoListen: the Listen button stays visible and listening
  is not started automatically on connection. The flags returned by `IBrokerFeatures` are not changed
  (the *Broker features* popup still shows AutoListen), only the application behaviour.
- Features are also gated by the license: an advertised feature whose license flag is off stays
  disabled.
- Features the broker does not advertise are hidden, not just disabled. Without `IDictionaryDefinitions`
  the Manual Writer navigation button, the copy and *Manual Writer* entries of the message context
  menu (with their Ctrl+C / Ctrl+M shortcuts) and *View Messages definitions* are not shown.

---

## 6) Broker folder layout (deployment)

Broker discovery scans directories under `PathHelper.GetBrokersPath()`, that is
`Documents\EventViewer\Brokers` (`Documents\EventViewer\Brokers_Debug` in Debug builds).

Recommended layout:

    <BrokersRoot>/
      X/
        Library_X.dll
        SomeManagedDependency.dll
        SomeNativeDependency.dll
        X.Common.dll               (if the broker has a views module, see §9)
        EventViewer.Views.X.dll    (if the broker has a views module, see §9)

Requirements:

- the folder contains the main broker DLL (`Library_X.dll`)
- all dependency DLLs declared via `[BrokerDependency]` exist in the same folder
- the views module declared via `[BrokerViewsModule]`, if any, exists in the same folder together
  with the assemblies **it** declares as `[BrokerDependency]`

There are two ways to fill the folder:

- **During development**: give each project a post-build event that copies its output into the broker
  folder. Nothing else copies the files there automatically.
- **On an installed application**: *Configurator → Brokers → Add* (or *Update* for an existing
  broker). The user selects `Library_X.dll` and its files; the application validates the library as
  in §1 (asking for confirmation on a Contract version mismatch) and copies into
  `<BrokersRoot>/X` the library, the DLLs it declares as `[BrokerDependency]` and, when declared, the
  views module together with the DLLs **the module** declares as `[BrokerDependency]`. *Delete* removes
  the broker folder. Files in use cannot be replaced: if the application reports a file in use,
  restart it and update the broker right after start.

The application itself is built into `ModulesAssemblies\<Configuration>\`. Its own third-party
assemblies are grouped under `Assemblies\` and found through the `<probing privatePath>` of
`EventViewer/app.config`; broker DLLs never go there, they are loaded from the brokers folder.

---

## 7) Checklist

- [ ] Target .NET Framework 4.8
- [ ] Reference the `EventViewer.Contract` version shipped with the application (ProjectReference in
      `EventViewer.Master`, exported DLL in the standalone repository, see §2.1)
- [ ] No `$(SolutionDir)` in project files; every referenced NuGet package listed in `packages.config`
- [ ] Output `Library_X.dll`
- [ ] Add `[assembly: Broker("X", "Label")]` in `Properties/AssemblyInfo.cs`
- [ ] Add one or more `[assembly: BrokerDependency(...)]` entries for all required DLLs
      (remember: `version` is mandatory for managed dependencies)
- [ ] Implement `XBrokerService : IBrokerService`, raising `ConnectionDown` / `ConnectionUp` when the
      connection is lost and restored (§4.1)
- [ ] Implement `XConnectionInfo : ConnectionInfoBase` and decorate its fields with `[ConnectionField]`
- [ ] Implement `XBrokerFeatures : IBrokerFeatures` (recommended: inherit `BaseBrokerFeatures`)
- [ ] Implement `XMessageDefinitionsUpdater : IMessageDefinitionUpdater` if the broker can generate
      message definitions (it must expose the `IProgressReporter` events, see §4.4)
- [ ] Use `Logger_Manager` for all logging (no log delegates, no direct `WPF_Core` logging);
      use `showBanner: true` only for events the user must notice (e.g. connection lost)
- [ ] Keep the broker library free of UI references; put the views in a views module (§9) and
      declare it with `[assembly: BrokerViewsModule(...)]`
- [ ] Deploy under a dedicated folder inside `PathHelper.GetBrokersPath()`

---

## 8) Troubleshooting

- Broker not detected:
  - ensure `[assembly: Broker(...)]` exists in the broker DLL
  - ensure the DLL name contains `Library_`
  - ensure dependencies declared via `[BrokerDependency]` exist in the same folder
- Broker detected but does not load:
  - verify dependency `loadOrder`
  - verify managed dependencies are valid .NET assemblies
  - verify every managed `[BrokerDependency]` declares a `version` matching the deployed DLL
    (a mismatch silently skips the broker)
- `TypeLoadException: No <Interface> implementation found in Library_X`:
  - the required type is missing, abstract, or not named `Library_X.X<Suffix>` (see §4.6)
- Broker skipped because of the views module:
  - `EventViewer.Views.X.dll` is missing from the broker folder, or its `AssemblyFileVersion` does
    not match the version declared in `[BrokerViewsModule]`
- Views module loaded but its views never open:
  - the module `ModuleDependencies.InjectDependencies()` does not register the viewmodel, or it
    registers it under a different name than the one the broker asks `ViewHelper` for
  - the module (or one of the assemblies it shares with the broker library) failed to load at
    startup: every assembly the module needs must be declared as `[BrokerDependency]` **on the
    module itself**, otherwise it is not copied next to it in the application folder
- "Broker version mismatch" message at startup (or when installing the broker):
  - the broker library or its views module was compiled against a different `EventViewer.Contract`
    version; rebuild it against the Contract shipped with the application
- Listen button visible and no automatic listening although the broker implements `IAutoLIsten`:
  - expected when the broker also implements `ISimulator` (see §5)
- Footer stays on **Connection lost** after the connection is back:
  - the broker never raises `ConnectionUp`, or raises it from a replaced service (§4.1)
- `SerializationException` "assembly not found" on the first received message:
  - the requested assembly is not loaded at all: declare it as `[BrokerDependency]`, or put it among
    the message definitions of the area. Another version of a loaded assembly is resolved (§4.1).
- Connection popup shows no fields:
  - the `XConnectionInfo` properties are missing the `[ConnectionField]` attribute
- Broker logs do not appear:
  - the broker must call `Logger_Manager`; a broker still using a log delegate writes nowhere
  - the deployed `Library_X.dll` may be an older build: broker DLLs are loaded from
    `PathHelper.GetBrokersPath()`, and nothing copies them there automatically
- Duplicate broker key:
  - only one broker with the same `Broker("X")` key can be registered; duplicates are ignored.

---

## 9) Views module (`EventViewer.Views.X`)

A broker library cannot show a view of its own: it only references `EventViewer.Contract`, while
views need the application layer (MVVM base classes, popups, database). When a broker needs its own
UI, that UI goes into a **views module**, declared with `[assembly: BrokerViewsModule(...)]` (§3.3).

### 9.1 The three projects

| Project | References | Contains |
| --- | --- | --- |
| `Library_X` | `EventViewer.Contract`, `X.Common` | broker logic, no UI |
| `EventViewer.Views.X` | `EventViewer.Contract`, `EventViewer.Library`, `WPF_Core`, `X.Common` | views, viewmodels, DB access, decoders |
| `X.Common` | nothing | definitions shared by the two above |

`X.Common` exists because the broker and its module must agree on the **view names** (used as
dependency injection keys) and on the **popup parameter keys**, and neither can reference the other:
the broker must not depend on the application layer, and the module is loaded dynamically. Those
definitions cannot go into `EventViewer.Contract` either — that project is broker-agnostic, and a
broker-specific name there would force a new Contract release for every new broker. Keep the common
project free of dependencies: it holds constants, not behaviour.

### 9.2 Module requirements

- Output: `EventViewer.Views.X.dll`, target **.NET Framework 4.8**
- `[assembly: WpfCore]` in its `AssemblyInfo.cs`, so the framework discovers its dependency
  registrations
- `[assembly: BrokerDependency(...)]` for every managed assembly it shares with the broker library
  (typically `X.Common`): the application copies them next to the module in the application folder,
  and without them the module cannot be loaded
- a `ModuleDependencies : DependencyInjectionBase` class registering the views:

      public class ModuleDependencies : DependencyInjectionBase
      {
          public override void InjectDependencies()
          {
              AddDependency<IPopupViewModelBase, MyPopupViewModel>(XViewNames.MyPopupView);
          }
      }

- view names **prefixed with the broker key** (`X_MyPopupView`): the views modules of every
  installed broker are registered together, so unprefixed names collide

Views and viewmodels follow the same conventions as the application ones: `UserControl` with an
empty code-behind, viewmodel decorated with `[ViewRef(typeof(MyView))]` and derived from
`PopupViewModelBase` / `ViewModelBase`.

### 9.3 Opening a module view from the broker

The broker asks the application to open the view by name, through the Contract facade
`EventViewer.Contract.Helpers.ViewHelper`:

    Dictionary<string, object> parameters = new Dictionary<string, object>()
    {
        { XPopupCnst.AREA_PARAM, _area }
    };

    return ViewHelper.OpenPopupDialog(XViewNames.MyPopupView, parameters) as MyResultType;

`OpenPopupDialog` shows the view as a modal popup on the UI thread and returns whatever the
viewmodel produced in `GetPopReturnData()`, or `null` when the user cancels. Name and parameter keys
come from `X.Common`, so a rename breaks the build instead of silently breaking the popup at runtime.

### 9.4 Persistence

A views module may store its own data in the application database: it references
`EventViewer.Library`, so it can use the shared `SQLiteHelper.Proxy` and follow the same conventions
as the application DbManagers (runtime migrations, parameterized statements). Keep broker tables
prefixed with the broker key (`X_MyTable`) and create them from the module, not from the
application.
