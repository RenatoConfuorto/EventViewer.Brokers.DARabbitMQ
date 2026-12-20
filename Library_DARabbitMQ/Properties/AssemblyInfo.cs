using EventViewer.Contract.Broker.Attributes;

using System.Reflection;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

// Le informazioni generali relative a un assembly sono controllate dal seguente 
// set di attributi. Modificare i valori di questi attributi per modificare le informazioni
// associate a un assembly.
[assembly: AssemblyTitle("Library_DARabbitMQ")]
[assembly: AssemblyDescription("")]
[assembly: AssemblyConfiguration("")]
[assembly: AssemblyCompany("")]
[assembly: AssemblyProduct("Library_DARabbitMQ")]
[assembly: AssemblyCopyright("Copyright ©  2026")]
[assembly: AssemblyTrademark("")]
[assembly: AssemblyCulture("")]

// Se si imposta ComVisible su false, i tipi in questo assembly non saranno visibili
// ai componenti COM. Se è necessario accedere a un tipo in questo assembly da
// COM, impostare su true l'attributo ComVisible per tale tipo.
[assembly: ComVisible(false)]

// Unit tests reach the transport abstraction and the internal constructor of the broker service
[assembly: InternalsVisibleTo("DARabbitMQ.Tests")]

// Se il progetto viene esposto a COM, il GUID seguente verrà utilizzato come ID della libreria dei tipi
[assembly: Guid("0c857fb5-b7ba-49f4-9023-822da78ec76e")]

// Le informazioni sulla versione di un assembly sono costituite dai seguenti quattro valori:
//
//      Versione principale
//      Versione secondaria
//      Numero di build
//      Revisione
//
[assembly: AssemblyVersion("1.0.0.0")]
[assembly: AssemblyFileVersion("1.0.0.0")]

[assembly: Broker("DARabbitMQ")]  // broker key: must match DARabbitMQCnst.BROKER_NAME
// DARabbitMQ.Common is NOT declared here on purpose: it is declared by the views module, so the application copies it
// into its own folder and loads it from there. Declaring it here too makes BrokerHelper.LoadBrokerDlls load a second
// copy from the broker folder (Assembly.LoadFrom), and the types exchanged with the popups (ImportSession,
// GenerationPlan, ImportPopupMode...) no longer match between the library and the views module. Without the
// declaration the library binds to the single copy of the application folder.

// DA.CI transport client and its NuGet dependencies. The version is the AssemblyFileVersion of the deployed DLL.
[assembly: BrokerDependency("Newtonsoft.Json", true, 2, "12.0.3.23909")]
[assembly: BrokerDependency("NLog", true, 3, "4.7.2.11786")]
[assembly: BrokerDependency("System.Threading.Tasks.Dataflow", true, 4, "4.700.20.21406")]
[assembly: BrokerDependency("RabbitMQ.Client", true, 5, "6.0.0.0")]
[assembly: BrokerDependency("DA.Contract", true, 6, "1.1.2.0")]
[assembly: BrokerDependency("DA.MW.Broker.Common", true, 7, "1.7.2.0")]
[assembly: BrokerDependency("DA.MW.Broker", true, 8, "1.7.2.0")]
[assembly: BrokerDependency("DA.MW.Broker.Rabbit", true, 9, "1.7.2.0")]
// MEF plug-in found by DA.MW.Broker in its DllLookupPath (the broker folder)
[assembly: BrokerDependency("DA.MW.Broker.Rabbit.Helper", true, 10, "1.7.2.0")]

[assembly: BrokerViewsModule("EventViewer.Views.DARabbitMQ", "1.0.0.0")]