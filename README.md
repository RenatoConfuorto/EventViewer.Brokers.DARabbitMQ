# EventViewer.Brokers.Template

Template repository for a new **EventViewer broker**. It contains a complete, compiling broker with
the same structure as the existing ones, with every transport-specific part left as a `TODO`:

| Project | Role |
| --- | --- |
| `Library_Template` | The broker library: `TemplateBrokerService` (connection, subscriptions, features), `TemplateConnectionInfo`, `TemplateBrokerFeatures`, `TemplateMessageDefinitionsUpdater`. It has no user interface. |
| `EventViewer.Views.Template` | The **views module**: messages configuration popup, load-messages (simulation) popup, decoders, and the database access that stores the configuration. |
| `Template.Common` | Constants shared by the two projects above (broker key, view names, popup parameter keys). |

Read `Add New Broker Library_X.md` (in this folder) first: it describes the broker contract, the deployment
layout and the checklist. `X` there is `Template` here. It is a copy of the guide in the `EventViewer.App`
repository: that one is the reference, refresh the copy when it changes.

## Using the template

1. On GitHub choose **Use this template** and name the new repository `EventViewer.Brokers.<Name>`.
2. Run the script from the root of the new repository (PowerShell):

       .\New-Broker.ps1 -Name Foo

   `Foo` is the broker key. The script replaces `Template` with it in the content of the files and in the
   names of files and folders (`Library_Template` -> `Library_Foo`, `Template.Common` -> `Foo.Common`,
   `TemplateBrokerService` -> `FooBrokerService`, the `TEMPLATE_` table prefix, the `Brokers_Debug\Template`
   deployment folder, `TemplateCnst.BROKER_NAME` and `[assembly: Broker("...")]`), gives the projects and the
   solution new GUIDs (the GUIDs of this template must not be reused: two brokers could not live in the
   same solution, `EventViewer.Master`), replaces this README and deletes itself. It does not run git.
3. Build, then review and commit the result.
4. Implement the `TODO`s (search the solution for `TODO`):
   - `TemplateBrokerService`: create/connect/dispose the client, subscribe/unsubscribe, `Send`, and call
     `OnTransportMessageReceived`, `OnConnectionUp` and `OnConnectionDown` from the client callbacks;
   - `TemplateMessageDefinitionsUpdater`: generate the definitions assembly of an area
     (`ComDefs_<area>` class with a static `MESSAGES_<area>` dictionary). Delete the class if the broker has
     no definitions to generate, together with `IDictionaryDefinitions`/`IMessageConfigurationService` and
     the messages configuration view if the broker has no configurable subscriptions;
   - `TemplateDecoder` (and the file filter in `LoadMessagesViewModel`): the formats of the files to
     replay in the simulation;
   - `TemplateConnectionInfo`: the connection fields (`[ConnectionField]`);
   - `TemplateCnst.MAX_SUBSCRIBES` / `RESERVED_SUBSCRIBES`;
   - the client libraries: put them in `Assemblies\Brokers\<Name>\`, reference them in
     `Library_<Name>.csproj` and declare each managed one with `[assembly: BrokerDependency(...)]`.
5. Remove the interfaces of the features the broker does not offer (`ISimulator`, `IGrouping`,
   `IRecording`, `IMessageCompare`, `ISimulationMessagesLoader`, …): the application hides what a broker
   does not advertise. A broker with no user interface at all can drop `EventViewer.Views.Template` and the
   `[assembly: BrokerViewsModule(...)]` attribute.

## References to EventViewer

The projects reference `EventViewer.Contract` (all of them) and `EventViewer.Library` (the views
module only) through `EventViewer.Contract.props` and `EventViewer.Library.props`:

- standalone (this repository): the DLLs in `Assemblies\EventViewer\`, copied from a Release build of
  `EventViewer.App`. They are never copied next to the broker (`Private=False`);
- inside `EventViewer.Master` (added as a submodule next to `EventViewer.App`): `ProjectReference`,
  selected by the `EventViewerMasterRoot` property of the Master `Directory.Build.props`.

When the Contract or the Library change, update the DLLs (`Tools\Export-Dependencies.ps1` in
`EventViewer.Master` does it for the repositories it knows) and commit them. `Assemblies\WPF_Core` holds the
WPF_Core DLLs the views module needs; keep them identical to the ones of `EventViewer.App`.

## Build and deployment

Open `EventViewer.Brokers.Template.sln` (renamed) and build. A **Debug** build copies the output of every
project into `Documents\EventViewer\Brokers_Debug\<Name>\`, the folder the application scans for brokers
(`BrokerDeployDir` in the `.csproj` files). Release builds deploy nothing.

- Do not use `$(SolutionDir)` in project files: the solution is not the same inside `EventViewer.Master`.
- List in `packages.config` every NuGet package a project references (the template has none).
- Keep .NET Framework 4.8 and C# 7.3.
- Add new files to the `.csproj` (legacy project format: `Compile` / `Page` with `DependentUpon`).
