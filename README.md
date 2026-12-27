# EventViewer.Brokers.DARabbitMQ

EventViewer broker for the Danieli Automation middleware over RabbitMQ (**DARabbitMQ**).

| Project | Role |
| --- | --- |
| `Library_DARabbitMQ` | The broker library: `DARabbitMQBrokerService`, `DARabbitMQConnectionInfo`, `DARabbitMQBrokerFeatures`, `DARabbitMQMessageDefinitionsUpdater`, transport, payload codec, `.h` parser and definitions generator. No user interface. |
| `EventViewer.Views.DARabbitMQ` | The views module: import definitions, missing definitions and event assignment popups, database access. |
| `DARabbitMQ.Common` | Constants and types shared by the two projects above (import model, customizations, merge logic). |
| `DARabbitMQ.Tests` | Unit tests (xUnit). |

Functional design: `Docs/Progettazione-Funzionalita.md` (Italian). Broker contract: `Add New Broker Library_X.md`
(`X` is `DARabbitMQ` here).

## Build and deployment

The projects reference `EventViewer.Contract` and `EventViewer.Library` through
`EventViewer.Contract.props` and `EventViewer.Library.props`: the DLLs in `Assemblies\EventViewer\`
when the repository is built alone, the projects of `EventViewer.App` when it is built inside
`EventViewer.Master`.

## DARabbitMQ broker

### Build and tests

```
msbuild EventViewer.Brokers.DARabbitMQ.sln -restore -p:Configuration=Debug
vstest.console.exe DARabbitMQ.Tests\bin\Debug\DARabbitMQ.Tests.dll
```

`-restore` is needed: the broker projects use `packages.config` and the test project uses `PackageReference`. Close
the running `EventViewer*.exe` instances before building.

### Deployment

A **Debug** build copies the output of every project, with the dependencies below, into
`Documents\EventViewer\Brokers_Debug\DARabbitMQ\`, the folder the application scans for brokers. Release builds deploy
nothing. Dependencies (declared with `[assembly: BrokerDependency]` in `Library_DARabbitMQ\Properties\AssemblyInfo.cs`):

- `DA.CI` client DLLs, from `Assemblies\Brokers\DARabbitMQ\`: `DA.Contract`, `DA.MW.Broker.Common`, `DA.MW.Broker`,
  `DA.MW.Broker.Rabbit`, `RabbitMQ.Client`;
- `DA.MW.Broker.Rabbit.Helper`: a MEF plug-in, loaded from the broker folder although nothing references it;
- NuGet: `NLog`, `Newtonsoft.Json`, `System.Threading.Tasks.Dataflow`.

### Connection string

`host[:port];Domain=<domain>;VHost=<vhost>;Exchange=<exchange>`. `Domain` is required (first segment of the routing
keys); the port defaults to 5672, the virtual host to `/`, the exchange to `dca.middleware`. The legacy keys `User=` and
`Password=` are ignored: the credentials are the constants `guest`/`guest` (DA applications use the RabbitMQ default;
to be revisited).

### Byte order and PLC envelope

Events flagged "Swap" (default for `L1L2_` / `L2L1_`) are converted from PLC byte order (32-bit halves swapped, char
pairs swapped); `L1L2_` events flagged "Buffer PLC" are wrapped in the `TRK_build_buffer` envelope (6 header WORDs,
N items, a trailing WORD).

### Known notes

- `DA.Contract` 1.1.2.0 is shipped while the `DA.MW` assemblies reference 1.2.0.0: kept on purpose (all DLLs come from
  the same project).
- `Newtonsoft.Json` 12.0.3 has a known advisory (GHSA-5crp-9r3c-p9vr); kept because `DA.CI` is built against it.
- The host application resolves `System.Memory` / `System.Runtime.CompilerServices.Unsafe` by version fallback.
- `EventViewer.exe.config` in `EventViewer.Master` contains stale binding redirects (reported, not changed here).

### Limitations

- 64-bit values (`long`, `double`) are swapped assuming reversed 16-bit words: no real sample yet.
- Senders are not consistent per field: e.g. `POSITION_CODE` of 1540 is sent in native order inside a swapped message.
- `BufferPointer` of the PLC envelope is 1-based.
- `ByValTStr` strings keep at most N-1 characters; sent strings are padded to the field length.
- After regenerating the definitions the application must be restarted to load them.
- Nested arrays in the Manual Writer are handled by the broker's own copy of the message.
