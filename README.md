# EventViewer.Brokers.DARabbitMQ

EventViewer broker for **DARabbitMQ**.

| Project | Role |
| --- | --- |
| `Library_DARabbitMQ` | The broker library: `DARabbitMQBrokerService`, `DARabbitMQConnectionInfo`, `DARabbitMQBrokerFeatures`, `DARabbitMQMessageDefinitionsUpdater`. No user interface. |
| `EventViewer.Views.DARabbitMQ` | The views module: messages configuration popup, load-messages popup, decoders, database access. |
| `DARabbitMQ.Common` | Constants shared by the two projects above. |

Implementation guide: `Add New Broker Library_X.md` (`X` is `DARabbitMQ` here). Search the solution for
`TODO` to find what is left to implement.

## Build and deployment

Open `EventViewer.Brokers.DARabbitMQ.sln` and build. A **Debug** build copies the output of every project into
`Documents\EventViewer\Brokers_Debug\DARabbitMQ\`, the folder the application scans for brokers. Release builds
deploy nothing.

The projects reference `EventViewer.Contract` and `EventViewer.Library` through
`EventViewer.Contract.props` and `EventViewer.Library.props`: the DLLs in `Assemblies\EventViewer\`
when the repository is built alone, the projects of `EventViewer.App` when it is built inside
`EventViewer.Master`.