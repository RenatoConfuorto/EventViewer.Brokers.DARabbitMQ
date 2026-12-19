# Broker DARabbitMQ — progettazione delle funzionalità

Stato: **v1 implementata** (2026-12-19; prima bozza 2026-12-15). Questo documento definisce *cosa* deve fare il broker;
l'organizzazione dello sviluppo (ordine dei passi, task) è demandata alla sessione di implementazione. Le decisioni prese
durante l'implementazione sono riportate nelle sezioni interessate e nel §11.

Documenti di riferimento:

- `Material\Docs\Dispatcher\` — analisi del protocollo Danieli (trasporto RabbitMQ, header `MsgInfo`/IMW7, routing key,
  formati binari). In particolare `06-DA.CI-e-confronto.md`. Nel seguito: «analisi Dispatcher».
- `Add New Broker Library_X.md` — contratto dei broker EventViewer.
- Broker DAMS (`EventViewer.Brokers.DAMS`) — riferimento funzionale.

## 1. Scopo

Un broker EventViewer che si connette al RabbitMQ del middleware Danieli (exchange `dca.middleware`), riceve **tutti** i
messaggi del dominio, ne decodifica il payload binario in oggetti tipizzati e li passa all'applicazione, che li mostra,
registra, raggruppa, confronta e ri-simula esattamente come per il DAMS. Permette anche l'invio manuale (Manual Writer).

## 2. Confronto con il DAMS

| Funzionalità | DAMS | DARabbitMQ v1 |
| --- | --- | --- |
| Trasporto | `DAMS_Client` (nativo) | `DA.MW.Broker` (gestito, RabbitMQ.Client), vedi §3 |
| Sottoscrizione messaggi | manuale, per messaggio (popup + tabella DB, max 255) | **nessuna**: un solo binding sul dominio (§4.3) |
| Definizioni messaggi | Excel LanDef → `ComDefs_<area>` | **file `.h` / `.cpp`** dei progetti DA → stesso formato di output (§6) |
| Manual Writer / elenco messaggi | sì (`IDictionaryDefinitions`) | sì |
| Aggiornamento definizioni | `IMessageDefinitionUpdater` | sì, con parser C/C++ |
| Registrazione, Raggruppamento, Compare | sì (`IRecording`, `IGrouping`, `IMessageCompare`) | sì, invariati |
| Simulazione | sì; sorgenti: buffer, registrazioni **e file esterni** | sì; **solo buffer e registrazioni interne** (§7) |
| Caricamento file per simulazione | `ISimulationMessagesLoader` + decoder DamRec/EventLogger | **no** (rimandato) |
| Connessione giù/su | callback del client | eventi di `DA.MW.Broker` (§4.4) |

Feature advertise (`BaseBrokerFeatures`, dedotte dalle interfacce implementate):

| Feature | v1 |
| --- | --- |
| `MessagesManualSubscribe` | **no** (non si implementa `IMessageConfigurationService`) |
| `DecodeFilesForSimulation` | **no** (non si implementa `ISimulationMessagesLoader`) |
| `SimulationAllowed`, `GroupingAllowed`, `MessagesRecordingAllowed`, `MessagesCompare` | sì |
| `ManualWriterAllowed`, `MessagesDefinitionAllowed` | sì (`IDictionaryDefinitions`) |
| `MessagesUpdateAllowed` | sì (`IMessageDefinitionUpdater`) |
| `AutoListen` | no (come DAMS; vedi punto aperto P6) |

## 3. Trasporto

**Scelta proposta: `DA.MW.Broker` (cartella `Material\DA.CI`)**, header legacy IMW7 (`UsePlatformProtocol = false`), come
raccomandato nell'analisi Dispatcher §06-7. Motivi: header e routing key identici a `DCATcp.dll`, push asincrono,
riconnessione automatica osservabile, nessun P/Invoke né vincolo x86. `DCATcp.dll` resta il ripiego (non fa parte del
progetto).

Punti da verificare subito in implementazione (rischi, non decisioni):

1. Gli assembly sono **.NET Standard 2.0**: da .NET Framework 4.8 servono i facade `netstandard.dll` e i pacchetti
   transitivi (`NLog`, `Newtonsoft.Json`, `System.ComponentModel.Composition`, `System.Threading.Tasks.Dataflow`,
   `System.Memory`, `System.Configuration.ConfigurationManager`, `RabbitMQ.Client 6.0.0`). Verificare binding redirect e
   conflitti di versione con quanto già caricato dall'applicazione (es. `Newtonsoft.Json`, `NLog`), che usa il layout
   `Assemblies\NuGet\<famiglia>` + probing (vedi guida broker §6).
2. `DA.MW.Broker.Rabbit.Helper.dll` è un plug-in **MEF**: deve stare nella `DllLookupPath` (cartella del broker) anche se
   nessuno lo referenzia. Va dichiarato nelle dipendenze del broker / copiato in post-build.
3. Il logger accettato è solo `NLog.Logger`: servirà un adattatore verso `Logger_Manager` (o un target NLog che inoltra).
4. Dichiarazione delle dipendenze: `[assembly: BrokerDependency(...)]` per ciascun assembly gestito (guida §3.2).

Esito delle verifiche in implementazione: vedi P12 (§11).

Le DLL di `Material\` **non** vanno referenziate da lì: vanno copiate in `Assemblies\Brokers\DARabbitMQ\` (guida README).

## 4. Connessione e ricezione

### 4.1 `DARabbitMQConnectionInfo`

Campi (`[ConnectionField]`, serializzati in `FromString`/`ToString`):

| Campo | Default | Note |
| --- | --- | --- |
| `Address` (host) | — | da `ConnectionInfoBase` |
| `Port` | `5672` | opzionale; intero semplice (limite della form di connessione dell'applicazione) |
| `Domain` | — | obbligatorio, es. `FPL2_HYCMLGRT` (primo segmento della routing key) |
| `VirtualHost` | `/` | |
| `ExchangeName` | `dca.middleware` | raramente da cambiare |

**Credenziali** (deciso, P8): nessun campo utente/password. Le applicazioni DA usano l'utente di default di RabbitMQ,
quindi le credenziali sono costanti `guest`/`guest` (`DARabbitMQCnst.DEFAULT_USER` / `DEFAULT_PASSWORD`). Da rivalutare
se un impianto userà credenziali diverse.

Formato della stringa di connessione (salvata dall'applicazione): `host[:port];Domain=..;VHost=..;Exchange=..`. Le chiavi
non distinguono maiuscole e sono opzionali (una chiave assente mantiene il default); è accettato anche solo `host` o
`host:port`. Le vecchie chiavi `User=` e `Password=` sono ignorate in lettura.

### 4.2 Identità del client

`ServiceName` = `EventViewer-<PID>` (≤ 20 caratteri, solo ASCII, **niente `.`**: finisce nella routing key/`SourceId`).
`DiscardMyOwnMessages = false`: EventViewer deve vedere anche i messaggi che invia (es. dal Manual Writer). I messaggi
ripubblicati dalla simulazione non richiedono filtri nel broker: li gestisce già l'applicazione, che inoltra i messaggi
ricevuti solo quando è in ascolto (e la simulazione è possibile solo ad ascolto fermo).

### 4.3 Ricezione: un solo binding

EventViewer è un **monitor**, non un client del PWS: deve vedere tutto il traffico del dominio, non solo `EVNSERVER` e i
messaggi diretti a sé. Quindi niente sottoscrizione per messaggio: **una coda esclusiva con binding `<Domain>.#`**
(oppure `<Domain>.*.*.*.*`; la routing key ha sempre 5 segmenti, vedi analisi §06-4.1).

- Coda: esclusiva, `AutoAck = true`, nome unico. Gli argomenti di default della libreria (`x-max-length = 5000`,
  `x-expires = 30000`) sono sostituiti (deciso, P4) da costanti: `x-max-length = 50000`
  (`DARabbitMQCnst.DEFAULT_QUEUE_MAX_LENGTH`) e `x-expires = 30000` ms (`DEFAULT_QUEUE_EXPIRES_MS`), non configurabili
  in v1.
- Callback **seriali e in ordine** (scheduler esclusivo): il callback deve solo decodificare e sollevare `MessageReceived`,
  senza lavoro pesante.
- Ogni messaggio ricevuto: `IMW7MsgHeader` + payload (`msg.Body`, già senza i 200 byte di header).
- Eventuale filtro avanzato (es. ignorare un gruppo o un codice) **non** in v1; se servirà, sarà un filtro lato client o una
  binding key configurabile, non la vecchia popup di sottoscrizione.

### 4.4 Stato connessione

`OnConnectionEstablished` → `ConnectionUp`; `OnConnectionLost` → `ConnectionDown` (il log `Warn` solo se `IsConnected`,
come DAMS). La libreria si riconnette da sola (`AutomaticRecovery`, intervallo 1 s) e **riesegue le operazioni pendenti**.
`Connect` attende la connessione per un **timeout breve** (deciso, P7; valore proposto 5–10 s): se scade, chiude il
client (`client.Dispose()`, così non restano tentativi in background) e restituisce `false`. La riconnessione automatica
vale solo dopo una prima connessione riuscita. `Disconnect`/`Dispose` chiudono il client.

## 5. Dal messaggio AMQP a `MessageBuffer`

| Dato del messaggio | Destinazione |
| --- | --- |
| `Code` (stringa, es. `"2150"`) → tipo C# della definizione | `MessageBuffer.Message` (istanza della struct generata) |
| `"<Code>:<Nome evento>"` (es. `2022:L2L2_FLYING_SETUP_REQ`, vedi §6.4); solo `"<Code>"` se il codice non è tra gli eventi importati | `MessageHeader.MessageName` (stessa convenzione del broker TCP) |
| `Code` se numerico e entro `short` | `MessageHeader.MessageCode` (altrimenti 0) |
| `SourceId` | `MessageHeader.Source` |
| `Group` | `MessageHeader.Host` *(deciso, P3)*; `IpAdd` resta vuoto |
| `Domain`/area/stazione | non mostrati in v1 (restano nel log a livello debug) |
| `DateTime.Now` | `MessageHeader.ReceivedDate` (come DAMS; il `TimeStamp` OADate dell'header è ora locale del mittente, eventuale uso futuro) |

Decodifica del payload: marshalling di una struct generata con il `Pack` dell'area (§6.2), stringhe `ByValTStr` (codepage ANSI di sistema,
tipicamente 1252 come il PWS — analisi `04-Formati-binari.md` §1). Casi particolari:

- **Messaggio non decodificabile → `RawMessage`** (decisione P2). Un messaggio base `RawMessage` (tipo nel
  `Library_DARabbitMQ`, `[Serializable]`, con `Code`, `Group`, `Payload` in hex e il motivo del fallback) è usato quando:
  1. non esiste una definizione per il codice (watchdog, codici di altre aree);
  2. la definizione esiste ma il payload non si deserializza correttamente (es. un messaggio inviato con il codice del
     watchdog ma con la struttura del setup, o lunghezza incompatibile).
  Il traffico resta così sempre visibile. Chi sviluppa può aggiungere in seguito un'opzione nella form di connessione per
  **scartare** questi messaggi invece di consegnarli come `RawMessage` (fuori dalla v1; default = consegnare).
- **Lunghezza payload diversa dalla struct** (deciso in implementazione): qualunque differenza, più corto o più lungo,
  produce un `RawMessage` con motivo `LengthMismatch` e i byte originali; nessun riempimento con zeri né troncamento.
  Mai eccezione che interrompa il callback.
- **Avvisi nel log**: una sola volta per codice e motivo per sessione, per non riempire il log con traffico ripetitivo.
- Le definizioni sono ricercate per `Code`, con l'associazione codice ↔ tipo dell'assembly generato (§6).
- **Ordine dei byte PLC** (deciso, ATT-006/ATT-007). I messaggi L1L2/L2L1 arrivano nell'ordine del PLC: valori a 16 bit
  nativi, valori a 32 bit (`int`, `uint`, `float`, anche negli array) con le due metà da 16 bit scambiate, stringhe
  `char` con i byte scambiati a coppie (un byte finale dispari resta invariato). Per i 64 bit (`long`, `double`) si
  inverte l'ordine delle quattro parole da 16 bit (ipotesi: nessun campione reale). Il flag «Swap» è per evento
  (default attivo per i `#define` `L1L2_` e `L2L1_`); la conversione usa la disposizione del tipo generato (mappa per
  tipo, calcolata una volta) e si applica in ricezione prima della decodifica e in invio dopo la codifica. Un evento
  senza struct con «Swap» attivo arriva come `RawMessage` con i byte originali, non convertiti. L'assembly generato
  elenca i codici convertiti in `SWAP_<area>` (assente negli assembly precedenti: nessuna conversione).
- **Buffer PLC L1L2** (deciso, ATT-007). Il mittente (`TRK_build_buffer`) invia 6 `WORD` di intestazione
  (`ChangeCounter`, `BufferPointer`, `BufferMaxElem`, poi codice servizio, opcode, opdata → `Spare1..3`), N elementi
  della struct e una `WORD` finale (`ChangeCounterBottom`): 12 + N·dimensione + 2 byte a `Pack = 1`. N è il valore di
  `#define <DEFINE>_DIM`, altrimenti 1. Con il flag «Buffer PLC» (default attivo per gli eventi `L1L2_` con struct) il
  tipo generato è questo involucro, con la struct come tipo annidato (`Items`, array di N elementi). Le struct L2L1
  contengono già intestazione e coda: nessun involucro.

## 6. Definizioni messaggi: parser `.h` / `.cpp`

Sostituisce il parser Excel (`COMDEF_Reader`/`StructGen` del DAMS). **Contratto di uscita invariato**, così il resto
dell'applicazione (`MessagesAssemblyHelper`, Manual Writer, lista messaggi, registrazioni) non cambia:

- assembly per area, nome da `PathHelper.GetMessageDefFileName(area)`;
- classe `ComDefs_<area>` con campo statico `MESSAGES_<area>` (`Dictionary<Type,string>`);
- una struct C# per messaggio, `[StructLayout(Sequential, Pack = …)]`, `MarshalAs` per stringhe/array, con
  `[Description]` per i commenti;
- **in più** (novità rispetto al DAMS): l'associazione codice ↔ tipo, perché in DAMS l'identità è il nome, qui è il codice
  (stringa) dell'header. Può stare anch'essa nell'assembly generato; la forma (campo statico, attributo, altro) è libera e
  la sceglie chi implementa, dato che la usa solo il `BrokerService`.

**Codice generato (deciso in implementazione):**

- `ComDefs_<area>` espone anche `CODES_<area>` (codice → tipo, eventi generati), `EVENT_NAMES_<area>` (codice → nome
  evento, tutti gli eventi importati, anche senza struct), la costante `PACK_<area>` e `SWAP_<area>` (codici in ordine
  dei byte PLC, §5). Nessun `AssemblyVersion`.
- Nomi delle proprietà = nomi C invariati; solo la prima lettera diventa maiuscola se è minuscola (`diameter` →
  `Diameter`); un nome che non inizia con una lettera riceve il prefisso `F`. Il campo privato è
  `lowerFirst(proprietà)` (requisito del Contract).
- Array multidimensionali (di `char` e numerici, anche array di struct e con 3 o più dimensioni): un membro per riga,
  `NOME_0`, `NOME_1`, …, come nel DAMS (invece del `ByValArray` appiattito).
- `char` scalare → `char`; array di `bool` → `byte[]`.

### 6.1 Ingresso

File `.h` presi dalla solution dei progetti DA; scegliendo una cartella si leggono solo i file del primo livello (niente
sottocartelle). I campioni del progetto di riferimento sono in `Material\Samples\`:
`EVN_DEFS.h` (eventi L2↔L2, include `COM_DEFS.h`) e `COM_DEFS.h` (costanti, codici L2↔L1). I `.cpp` non servono per
questi campioni.

### 6.2 Cosa c'è nei campioni

| Elemento | Nei campioni | Trattamento |
| --- | --- | --- |
| Codifica | `EVN_DEFS.h` ANSI (1252), `COM_DEFS.h` UTF-8, CRLF | rilevare la codifica per file (UTF-8 valido, altrimenti 1252) |
| Preprocessore | 252 `#define`, solo include guard `#ifndef`, un `#include "COM_DEFS.h"` | include seguito nella cartella; nessuna configurazione di simboli in v1 |
| Costanti | numeri ed espressioni (`NUM_STANDS+2`, `(NUM_STANDS * MAX_NUM_PASSES)`, OR di bit) | valutatore di espressioni intere |
| `#pragma pack` | **assente** | vedi «Allineamento» |
| Struct | 153: quasi tutte `struct X {…};`, 3 `typedef struct {…} X;` | entrambe le forme |
| Campi struct annidate | circa 60, per valore (`struct X nome;` o solo `X nome;`) | tipo annidato |
| Tipi | `int`, `float`, `char`, `WORD`, `DWORD`, `short`, `long` (32 bit), `double`, `enum X`, `typedef char T_…[N]` | |
| Array | anche bidimensionali (`[SpacedSamplesMax][NUM_USED_SHAPE]`) | un membro per riga `NOME_0..` (§6, codice generato) |
| Tipi **non definiti** nei file | `ALPHA`, `SHORTSTRING`, `LONGSTRING` (in `typedef char T_alpha[sizeof(ALPHA)]` e come tipo diretto), `DATEINT` | tabella di tipi esterni (P14) |
| `union`, bitfield, classi, template | assenti | fuori da v1: messaggio scartato con avviso |
| Dimensione massima | `L2L2_CoilReport_T`, circa 78 KB | nessun limite fisso nel codec |

**Allineamento.** Senza `#pragma pack` decide il compilatore (opzione del progetto). Calcolando il layout dei campioni,
solo 13 struct su 153 cambiano tra `pack(1)` e l'allineamento naturale; tra gli eventi, ad esempio
`L2L2_IdentifRequest_T` (102 byte contro 104) e `L2L2_ProductionEvent_T` (42 contro 44). Proposta: `Pack` configurabile
nell'importazione, con default 8 (default MSVC); si conferma leggendo `Struct Member Alignment` nel `.vcxproj` del
progetto di riferimento o misurando un messaggio reale di uno di questi due tipi (P11). Nel progetto di riferimento
(`Server\PCS\Common\Common.vcxproj`) il valore è `1Byte`: per quell'area `Pack = 1`.

**Ricerca del `Pack` dai `.vcxproj`** (opzione di importazione). Se tra i file o le cartelle passati al parser ci sono
dei `.vcxproj`, il parser può ricavarne il `Pack`:

- legge `ItemDefinitionGroup/ClCompile/StructMemberAlignment` (`1Byte`, `2Bytes`, `4Bytes`, `8Bytes`, `16Bytes`) per
  ogni configurazione e piattaforma; se l'elemento manca, quella configurazione usa il default 8;
- se tutti i valori trovati coincidono, lo propone nel campo `Pack`, indicando il file di provenienza;
- se differiscono (tra configurazioni o tra progetti), mostra i valori con la loro provenienza e sceglie l'utente;
- il valore proposto resta modificabile e viene salvato con le impostazioni dell'area; se un aggiornamento trova un
  valore diverso da quello salvato, lo segnala senza sostituirlo.

Limite: il `.vcxproj` vale per il progetto che compila, non per l'header. Valori impostati in file `.props` importati o
in `AdditionalOptions` (`/Zp`) non sono letti in v1. Un `#pragma pack` presente nel sorgente prevale sempre.

### 6.3 Legame codice ↔ struct

È nelle righe `#define` dei codici: il nome della struct è nel commento.

```
#define L2L2_IDENTIF_REQUEST   2470   // PWS/Report -> DataSend   Request ...   L2L2_IdentifRequest_T
```

Regole, in ordine:

1. ultimo identificatore `*_T` nel commento, se la struct esiste (41 eventi di `EVN_DEFS.h`);
2. altrimenti corrispondenza per nome, ignorando maiuscole, `_` e il suffisso `_T` (`L2L2_ROLL_DATA_REQ` →
   `L2L2_RollDataReq_T`): 11 eventi L2L2 e 20 codici L2L1/L1L2. Copre anche il commento errato di
   `L2L2_YSCOEFF_RES` (`L2L2_YSCoeff_T` non esiste, la struct è `L2L2_YSCoeffRes_T`);
3. altrimenti il codice resta senza struct (12 in `EVN_DEFS.h`, 20 in `COM_DEFS.h`): elencato nel report e consegnato
   come `RawMessage`.

Sono codici evento i `#define` numerici con prefisso `L2L2_`, `L2L1_`, `L1L2_` (prefissi configurabili), esclusi i
`*_DIM` e i flag (`L2_ACTIVE`, `L2_NOTACTIVE`). I `#define` commentati si ignorano.

### 6.4 Casi che il generatore deve gestire

- **Stessa struct per più eventi** (`L2L2_ONLINE_SETUP_REQ` e `L2L2_FLYING_SETUP_REQ`, i due `OFFLINE_SETUP_RES`):
  `MESSAGES_<area>` ha il `Type` come chiave, quindi si genera **un tipo C# per evento**, con il nome del `#define` e i
  campi della struct. I nomi restano univoci e il Manual Writer mostra gli eventi, non le struct.
- **Stesso codice per due eventi**: 2121 (`L2L2_OFFLINE_SETUP_FLAT_REQ` e `L2L2_OFFLINE_SETUP_REQ_TM`, struct diverse)
  e 5555 (due trend buffer, senza struct). È un'incongruenza: viene segnalata nella popup di assegnazione eventi (§6.7),
  la stessa in cui si personalizzano gli eventi, e **impedisce di proseguire** con la generazione dell'assembly finché
  l'utente non la risolve.

### 6.5 Flusso di importazione

1. Scelta dei file / della cartella e delle opzioni.
2. Analisi (parser, nessuna scrittura).
3. Se mancano definizioni: popup **«Definizioni mancanti»** (§6.6).
4. Popup **«Assegnazione eventi»** (§6.7), già compilata con le assegnazioni automatiche e con le personalizzazioni
   salvate.
5. Alla conferma: salvataggio delle personalizzazioni, generazione e compilazione dell'assembly, riepilogo finale.

Annullando in qualunque passo, l'assembly esistente dell'area e le personalizzazioni salvate restano invariati.

Il flusso parte da `IMessageDefinitionUpdater` (`Library_DARabbitMQ`), che apre le popup del views module: la Library non
mostra finestre proprie. Dopo la generazione serve **riavviare l'applicazione** perché le nuove definizioni vengano
caricate (l'assembly già caricato non si sostituisce in memoria); il riepilogo finale lo ricorda.

### 6.6 Popup «Definizioni mancanti»

Una riga per ogni elemento non risolto:

| Colonna | Contenuto |
| --- | --- |
| Tipo di mancanza | file incluso, tipo, costante, struct citata nel commento di un `#define` |
| Nome | es. `ALPHA`, `DATEINT`, `L2L2_YSCoeff_T` |
| Usato in | file, riga e struct |
| Effetto | eventi che non possono essere generati |

Azioni:

- **aggiungere file o cartelle** e ripetere l'analisi;
- **definire a mano** il valore di una costante o la forma di un tipo (tipo base + lunghezza, es. `ALPHA` = `char[32]`);
  la definizione viene salvata con le personalizzazioni;
- **continuare comunque**: le struct incomplete non vengono generate e i loro eventi arrivano come `RawMessage`.

La popup non compare se non manca nulla. Un `#define` senza struct non è una «mancanza»: si gestisce in §6.7.

Nella stessa popup compaiono anche (deciso in implementazione):

- ogni **definizione duplicata di una struct** (stesso nome definito più volte): segnalazione non bloccante, vale la
  prima definizione trovata;
- una riga **informativa** quando la struct citata nel commento di un `#define` non esiste ma è stata risolta per nome
  (regola 2 di §6.3).

### 6.7 Popup «Assegnazione eventi»

**Elenco eventi** (una riga per `#define` di codice, più gli eventi creati a mano):

| Colonna | Note |
| --- | --- |
| Importa | se disattivato, l'evento non viene generato |
| Codice | dal `#define`; modificabile solo per gli eventi creati a mano |
| Define | nome del `#define` (vuoto per gli eventi creati a mano) |
| Struct | scelta da elenco, anche «nessuna»; la stessa struct può servire più eventi |
| Nome evento | **sempre modificabile**; default = nome del `#define`, da inserire per gli eventi senza `#define` |
| Origine | commento / nome / manuale / nessuna |
| Stato | nuovo, modificato, invariato, orfano (§6.8), conflitto di codice |
| Swap | ordine dei byte PLC (§5); comandi «Swap all on/off» su tutte le righe, filtri ignorati |
| Buffer PLC | involucro L1L2 (§5), attivo solo con una struct |
| Dimensione | byte calcolati (dell'involucro se «Buffer PLC»), utile per confrontarli con un messaggio reale |

**Struct non assegnate** (elenco separato): per ognuna si può **creare un evento** (inserendo codice e nome, entrambi
obbligatori: senza codice il messaggio non è riconoscibile) oppure **ignorarla** (residui di progetti precedenti). Le
struct usate come campo di altre struct non sono proposte come eventi, ma vengono generate quando servono. Una struct
ignorata ma annidata in un evento importato resta generata come tipo interno.

Servono filtro testuale e filtro per stato/origine (i campioni hanno circa 100 codici e 150 struct).

**Pack.** La popup contiene il selettore del `Pack` dell'area, precompilato con la proposta ricavata dai `.vcxproj`
(§6.2) o con il valore salvato; cambiandolo si ricalcolano le dimensioni.

**Incongruenze.** Sono mostrate nella stessa popup, sulle righe interessate, con la spiegazione; finché ne resta una la
conferma è disabilitata e l'assembly non viene generato:

- due eventi importati con lo stesso codice (es. due struct diverse per lo stesso codice evento);
- due eventi importati con lo stesso nome;
- un evento manuale senza codice o senza nome.

Un codice doppio si risolve disattivando «Importa» su uno degli eventi, correggendo il codice di un evento manuale, oppure
correggendo i sorgenti e ripetendo l'importazione. La stessa struct usata da eventi con codici diversi non è
un'incongruenza.

**Nomi.** Il nome evento è modificabile per tutti gli eventi. In `MESSAGES_<area>` (e quindi in `MessageName`) va il
**nome scelto dall'utente**; se non lo ha modificato, quello del `#define`. Il **nome del tipo C#** resta invece il nome del
`#define`, oppure `<Struct>_<Codice>` per gli eventi manuali: così rinominare un evento non rende illeggibili le
registrazioni `BinaryFormatter`, che identificano il tipo per nome. Un evento con `#define` ma senza struct arriva come
`RawMessage`, mostrato comunque con il suo nome (`<Code>:<Nome evento>`).

### 6.8 Personalizzazioni e aggiornamento delle definizioni

Le scelte manuali sono salvate **per area** nel database (`DARabbitMQDbManager`) e riapplicate a ogni importazione:

- assegnazione struct (anche «nessuna»), nome evento e flag «Importa», «Swap» e «Buffer PLC»;
- eventi creati a mano (struct, codice, nome);
- struct ignorate;
- costanti e tipi definiti a mano (§6.6).

Si salvano solo le **differenze** rispetto all'automatico: ciò che l'utente non ha toccato segue i nuovi sorgenti. La
chiave è il nome del `#define` (il codice può cambiare tra versioni); per gli eventi manuali è il nome del tipo.

In più si conserva un'istantanea dell'ultima importazione (codice, struct automatica, impronta dei campi) per segnalare
nel nuovo giro:

| Caso | Comportamento |
| --- | --- |
| Evento o struct nuovi | assegnazione automatica, stato «nuovo» |
| Codice o campi cambiati | stato «modificato»; le scelte manuali restano |
| Automatico diverso da una scelta manuale | vale la scelta manuale, con avviso |
| `#define` o struct non più presenti (anche rinominati) | stato «orfano»: la personalizzazione è conservata finché l'utente non la riassegna a un altro `#define` o la elimina (comandi nella popup di §6.7) |
| Impronta dei campi cambiata | avviso: le registrazioni precedenti di quell'evento potrebbero non riaprirsi |

Le personalizzazioni restano **solo locali**: nessuna funzione di export/import.

### 6.9 Area

Come nel DAMS, l'«area» di EventViewer sceglie l'assembly di definizioni. Nel mondo DA un `Domain` può avere più sorgenti
e più linee: relazione area ↔ dominio da fissare (punto aperto P1). Proposta: area = nome scelto dall'utente, `Domain` nel
`ConnectionInfo`, nessun legame automatico.

## 7. Simulazione (solo sorgenti interne)

`ISimulator` è un marker: la simulazione è gestita dall'applicazione. Cosa serve dal broker:

- `Send(MessageBuffer)` deve **ripubblicare** il messaggio registrato. Servono: `Code` (da `MessageName`, parte prima di
  `:`), `Group` (da `Host`, P3 deciso), `SourceId` e `PlcId` — questi ultimi non sono conservati da `MessageHeader`. Proposta v1:
  re-invio con `Group` della registrazione (o `EVNSERVER` se vuoto), `SourceId = ServiceName`, `PlcId = ""`.
- **Codice di invio** (deciso in implementazione): prima dalla mappa tipo → codice dell'assembly generato
  (`CODES_<area>`), poi dal prefisso `"<Code>:"` di `MessageName`; se i due sono in conflitto vale la mappa, con un
  avviso nel log.
- Un `RawMessage` viene re-inviato con i suoi byte originali, il suo `Code` e il suo `Group`.
- Serializzazione inversa (struct → byte) con lo stesso layout della ricezione (`Marshal.StructureToPtr`).
- `DiscardMyOwnMessages` resta `false` (§4.2): il ritorno dei messaggi simulati è già gestito dall'applicazione.
- Nessun `ISimulationMessagesLoader`, nessun decoder di file: `LoadMessagesView`, `LoadMessagesViewModel` e `Decoders\`
  vengono rimossi dal views module (vedi §8).

> Attenzione: la simulazione pubblica su un RabbitMQ **reale** di impianto. È una funzione pericolosa; serve una
> conferma esplicita e un indicatore visibile dell'host/dominio di destinazione (comportamento dell'app, ma da ricordare
> nei requisiti: P9).

Registrazioni: l'applicazione le salva con `BinaryFormatter` → i tipi dei messaggi devono essere **risolvibili al
momento della riapertura** (assembly di definizioni generato per area, `[Serializable]` sulle struct, `RawMessage`
`[Serializable]`). Rigenerare le definizioni con struct cambiate può rendere illeggibili registrazioni vecchie: da
documentare.

## 8. Views module (`EventViewer.Views.DARabbitMQ`)

Struttura mantenuta (`ModuleDependencies`, `ViewsMvvm`, `ViewModels`, DbManager, `Entities`, `Helpers`). Proposta:

| Elemento del template | v1 |
| --- | --- |
| `LoadMessagesView` / `LoadMessagesViewModel` / `Decoders\*` | **rimossi** (nessun import di file) |
| `MessagesConfigurationView` / ViewModel / `DARabbitMQMessageConfiguration` | **rimossi o sostituiti** (nessuna sottoscrizione manuale). Nessun filtro per codice in v1 |
| `DARabbitMQDbManager` (+ tabelle) | **mantenuto**: impostazioni di importazione per area (cartella sorgenti, include path, `Pack`), personalizzazioni e istantanea (§6.8) |
| **Nuova popup «Importazione definizioni»** | scelta cartella/file e opzioni, avanzamento, riepilogo finale |
| **Nuova popup «Definizioni mancanti»** | §6.6 |
| **Nuova popup «Assegnazione eventi»** | §6.7 |
| Costanti `DARabbitMQViewNames`, `DARabbitMQPopupCnst` | aggiornate di conseguenza |

Il parser sta in `Library_DARabbitMQ`, le popup e il database nel views module, e i due progetti non si referenziano: il
risultato dell'analisi e le scelte confermate passano come parametri delle popup, con classi definite in
`DARabbitMQ.Common` (una per file). Anche la logica di fusione tra analisi e personalizzazioni sta lì, senza UI, così si
può testare.

Regole del framework da rispettare: ViewModel con `[ViewRef]`, view `UserControl` senza code-behind, nuovi file nel
`.csproj` (legacy), un tipo per file, .NET Framework 4.8 / C# 7.3, popup da `PopupViewModelBase`.

## 9. Struttura del codice prevista

```
Library_DARabbitMQ
  DARabbitMQBrokerService.cs        IBrokerService, IDictionaryDefinitions, ISimulator, IGrouping, IRecording, IMessageCompare
  DARabbitMQConnectionInfo.cs       campi §4.1
  DARabbitMQBrokerFeatures.cs
  DARabbitMQMessageDefinitionsUpdater.cs   IMessageDefinitionUpdater (avvia il parser)
  Transport/                        wrapper su DA.MW.Broker (client, binding, adattatore logger)
  Protocol/                         header IMW7 ↔ MessageHeader, codec payload (struct ↔ byte[]), RawMessage
  Parsing/                          tokenizer, preprocessore, parser dichiarazioni, calcolo layout
  Generation/                       generatore C# di ComDefs_<area>, compilazione
  Import/                           flusso di importazione (apre le popup del views module)
EventViewer.Views.DARabbitMQ        popup importazione, definizioni mancanti, assegnazione eventi; DbManager
DARabbitMQ.Common                   costanti, modello dell'analisi e delle personalizzazioni, logica di fusione
```

## 10. Fuori da v1 (rimandato)

- Import di file esterni per la simulazione.
- Protocollo «platform» V8 (`UsePlatformProtocol`, header AMQP `q3p-*`).
- Sottoscrizioni selettive / filtri per gruppo, codice, area, stazione.
- Ack manuale e persistenza dei messaggi.
- `union` e bitfield nel parser.
- Più domini contemporanei in una sola connessione.

## 11. Punti aperti (da decidere o da verificare)

| # | Punto | Proposta |
| --- | --- | --- |
| P1 | Relazione area EventViewer ↔ `Domain` DA | indipendenti; area scelta dall'utente |
| P2 | ~~Messaggi senza definizione e watchdog~~ **deciso** | `RawMessage` per definizione assente o deserializzazione fallita; opzione futura nella form di connessione per scartarli |
| P3 | Dove conservare `Group` (e altri campi header IMW7) dato che `MessageHeader` non li ha | **Deciso**: `Host` = Group, `IpAdd` vuoto. L'header IMW7 non ha host né IP del mittente (il mittente è solo `SourceId`, che va in `Source`), quindi `Host` non perde dati reali; la colonna mostrerà `EVNSERVER`/`EVNCLIENT`. Estendere `MessageHeader` romperebbe le registrazioni `BinaryFormatter`. Da documentare nell'help del broker |
| P4 | Limite coda `x-max-length`/`x-expires` | **Deciso**: costanti `x-max-length = 50000`, `x-expires = 30000` ms, non configurabili in v1 (§4.3) |
| P5 | `DiscardMyOwnMessages` per Manual Writer e simulazione | **Deciso**: `false`; i messaggi simulati li gestisce l'applicazione |
| P6 | `AutoListen` | no, come DAMS (da rivalutare: la coda si crea alla connessione) |
| P7 | `Connect` con broker irraggiungibile | **Deciso**: timeout breve, poi `false` (§4.4) |
| P8 | Salvataggio password di connessione | **Deciso**: nessun campo utente/password; credenziali costanti `guest`/`guest` (le applicazioni DA usano il default), quindi nessuna password salvata. Da rivalutare (§4.1) |
| P9 | Sicurezza della simulazione su broker reale | conferma + indicazione del target (a carico dell'app) |
| P10 | Fonte del legame codice ↔ struct | **risolto** sui campioni: commento del `#define`, poi nome (§6.3) |
| P11 | Allineamento delle struct (nessun `#pragma pack`) | **Deciso**: `Pack` configurabile durante la creazione delle definizioni e **legato all'area** (può cambiare tra progetti), default 8 |
| P12 | Collisioni di versioni delle dipendenze NuGet con l'app (§3) | **Verificato**: gli assembly `DA.CI` si caricano nell'applicazione. `DA.Contract` fornito è 1.1.2.0 mentre gli assembly `DA.MW` referenziano 1.2.0.0: mantenuto per decisione dell'utente (tutte le DLL dallo stesso progetto), nota conservata. `Newtonsoft.Json` 12.0.3 mantenuto nonostante l'advisory nota GHSA-5crp-9r3c-p9vr, perché `DA.CI` è compilato con quella versione |
| P13 | Prova di interoperabilità: routing key, dimensioni, `Pack` | **Verificato** con RabbitMQ e applicazione Danieli: l'impianto `FPL2_WEACMRT` usa `Pack = 1`; routing key `<Domain>.<area>.<stazione>.<Group>.<Code>` confermata; i messaggi L1 arrivano nell'ordine del PLC (swap, §5) |
| P14 | `ALPHA`, `SHORTSTRING`, `LONGSTRING`, `DATEINT` (header non forniti) | **Deciso**: il parser segnala la mancanza; l'utente seleziona il `.h` con le definizioni o le inserisce a mano (§6.6) |
| P15 | I codici L1↔L2 di `COM_DEFS.h` passano da RabbitMQ? | importarli comunque: se non arrivano non danno fastidio |
| P16 | L'analisi Dispatcher viene da un altro progetto: i codici sono diversi (lì 2150 è l'identificazione, qui è il ricalcolo qualità) | vale per trasporto e header; per codici e struct fanno fede i file `.h` |
| P17 | Export/import delle personalizzazioni | **Deciso**: nessuno, restano solo nel database locale |
