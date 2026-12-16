# 05 — Guida per implementare un client equivalente

> Aggiornamento: esiste una terza opzione, la libreria gestita Danieli `DA.MW.Broker` (cartella `DA.CI`, ora completa), analizzata in [06-DA.CI-e-confronto.md](06-DA.CI-e-confronto.md), con esempio d'uso verificato in 06 §8. È l'opzione raccomandata e sostituisce la strategia B qui sotto (client AMQP scritto da zero). Le sezioni §2, §3, §5, §6 e §7 restano valide; del §5 bastano i punti 1–4 (lettura dei binding) e il confronto del traffico.

## 1. Scegliere la strategia

| | **A. Riusare `DCATcp.dll` (P/Invoke)** | **B. Client AMQP nativo (es. RabbitMQ.Client)** |
|---|---|---|
| Compatibilità col server | garantita (stesso codice del PWS) | da verificare: il mapping MsgInfo ↔ AMQP non è documentato |
| Piattaforma | **solo Windows x86** (processo 32-bit) | qualsiasi (.NET 6+/x64, Linux, container) |
| Riconnessione/heartbeat | gestiti dalla DLL | da implementare |
| Lavoro | basso | medio-alto + reverse engineering del formato |
| Rischio | aggiornamenti della DLL lato Danieli | modifiche del formato lato middleware |

**Raccomandazione**: partire con **A** per avere subito un client funzionante, ma isolare il trasporto dietro un'interfaccia (`IDispatcherTransport`) così da poter sostituire la DLL con **B** dopo aver verificato il formato (§5).

## 2. Architettura consigliata (indipendente dal trasporto)

```
IDispatcherTransport        Connect / Subscribe(group) / Send(MsgHeader, byte[]) / evento Received(MsgHeader, byte[])
   ├─ DcaTcpTransport       P/Invoke DCATcp.dll (+ thread di polling, come il PWS)
   └─ AmqpTransport         RabbitMQ.Client (dopo verifica del formato)
DispatcherClient            correlazione richiesta/risposta, sottoscrizioni a eventi, timeout, stato
Message codec               un encoder/decoder per struttura (04-Formati-binari.md)
```

Miglioramenti rispetto al PWS (compatibili col server, perché il protocollo non cambia):
- `Task<T> RequestAsync(reqCode, payload, ansCode, timeout, CancellationToken)` invece dei `BackgroundWorker`.
- Più richieste pendenti con lo stesso `ansCode` → coda FIFO di `TaskCompletionSource`; se il payload della risposta contiene una chiave di correlazione (es. `pwsCounter` in 2904, `coilNo` in 2152) usarla per abbinare.
- Eventi non sollecitati via `event`/`IObservable` sempre attivi (niente riarmo one-shot, nessun messaggio perso).
- Dizionari concorrenti (`ConcurrentDictionary`), niente stato statico globale.
- Ricezione push (`DCATcp_SetMsgProcessor`, se se ne ricava la firma, oppure consumer AMQP) invece del polling a 1 s.
- Messaggi con codice sconosciuto: loggarli invece di scartarli in silenzio.
- Gestire anche le risposte che il PWS ignora (2014, 2302, 2461, 2501) se servono.

## 3. Strategia A — P/Invoke di `DCATcp.dll`

Requisiti: progetto `x86`, `DCATcp.dll` (v7.x, variante RabbitMQ) accanto all'eseguibile o in un percorso noto (il PWS supporta `Dispatcher.FolderPath`).

```csharp
using System;
using System.Runtime.InteropServices;

static class Native
{
    public const int SUCCESS = 0, FAILURE = 1, EXCEPTION = 2, NOT_CONNECTED = 3,
                     MSG_QUEUE_EMPTY = 4, INVALID_PARAM = 5;

    [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Ansi)]
    public struct MsgInfo            // 200 byte
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string Domain;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string Group;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 81)] public string Code;
        public int AreaId;
        public int StationCode;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string SourceId;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string PlcId;
        public byte PlcOp;
        public int ReplyId;
        public byte ReplyResult;
        public double TimeStamp;     // OADate, ora locale
        public int Mask;
        public byte Icon;
        public uint Sender;
        public uint Destination;
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Ansi)]
    public struct ConnStatus
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string Host;
        public int Port;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 21)] public string Domain;
        public int StatusCode, RcvMsgInQueue, SndMsgInQueue;
        public double LastSentMsgTime, LastReceivedMsgTime;
        public bool RcvThreadOn, SndThreadOn, ConnectionThreadOn;   // come nel PWS (BOOL 4 byte)
    }

    const string Dll = "DCATcp.dll";
    const CallingConvention CC = CallingConvention.StdCall;

    [DllImport(Dll, EntryPoint = "DCATcp_CreateConnection", CallingConvention = CC, CharSet = CharSet.Ansi)]
    public static extern int CreateConnection(out int connId, string host, int port, string domain,
        int areaId, int stationCode, string processId, IntPtr notifyHandle, int notifyEvent, bool timeOut);

    [DllImport(Dll, EntryPoint = "DCATcp_DestroyConnection", CallingConvention = CC)]
    public static extern int DestroyConnection(int connId);

    [DllImport(Dll, EntryPoint = "DCATcp_DestroyAllConnections", CallingConvention = CC)]
    public static extern int DestroyAllConnections();

    [DllImport(Dll, EntryPoint = "DCATcp_SignInMsgGroup", CallingConvention = CC, CharSet = CharSet.Ansi)]
    public static extern int SignInMsgGroup(int connId, string group, int winMsgCode, IntPtr winHandle, IntPtr evnHandle);

    [DllImport(Dll, EntryPoint = "DCATcp_SignOutMsgGroup", CallingConvention = CC, CharSet = CharSet.Ansi)]
    public static extern int SignOutMsgGroup(int connId, string group);

    [DllImport(Dll, EntryPoint = "DCATcp_SendMsg", CallingConvention = CC, CharSet = CharSet.Ansi)]
    public static extern int SendMsg(int connId, [In] ref MsgInfo info, [In] byte[] data, int dataLen);

    [DllImport(Dll, EntryPoint = "DCATcp_ReceiveMsg", CallingConvention = CC, CharSet = CharSet.Ansi)]
    public static extern int ReceiveMsg(int connId, out IntPtr infoPtr, out IntPtr dataPtr, out int dataLen, bool removeMsg);

    [DllImport(Dll, EntryPoint = "DCATcp_ConnectionStatus", CallingConvention = CC)]
    public static extern IntPtr ConnectionStatus(int connId);
}
```

Lettura di un messaggio (la memoria appartiene alla DLL: copiare subito, non liberare):
```csharp
int rc = Native.ReceiveMsg(connId, out var pInfo, out var pData, out int len, true);
if (rc == Native.SUCCESS) {
    var info = Marshal.PtrToStructure<Native.MsgInfo>(pInfo);
    var data = new byte[len];
    if (len > 0) Marshal.Copy(pData, data, 0, len);
}
```

Sequenza minima:
```
CreateConnection(out id, host, 5672, domain, 0, 0, processId, IntPtr.Zero, 0, timeOut: true)
ConnectionStatus(id).StatusCode == 0 ?            → connesso
SignInMsgGroup(id, "EVNSERVER", 0, 0, 0)
SignInMsgGroup(id, processId,   0, 0, 0)
loop: n = ConnectionStatus(id).RcvMsgInQueue; per n volte ReceiveMsg(...)
invio: SendMsg(id, ref header{Group="EVNCLIENT", Code="2150", SourceId=processId, …}, payload, payload.Length)
chiusura: SignOutMsgGroup × 2, DestroyConnection(id)  (oppure DestroyAllConnections)
```

Note:
- `processId`: max 20 caratteri se si vuole stare sicuri (campo `char[21]` in `SourceId`). Usare un nome univoco per istanza (il PWS usa `<AppName>-<PID>`), perché è anche il gruppo su cui arrivano le risposte dirette.
- Tutte le chiamate alla DLL dallo stesso thread o serializzate con un lock (il PWS chiama da thread diversi senza lock, ma conviene non imitarlo).
- `timeOut: false` solo in debug.

## 4. Strategia B — client AMQP diretto

Parametri noti **[DLL]**: broker = host della connection string, porta 5672, utente/password `guest`/`guest` (default; verificare se il sito li ha cambiati), exchange `dca.middleware` tipo `topic`, coda esclusiva per client con argomenti `x-expires` e `x-max-length`, client properties `product`/`connection_name`/`version`/`copyright`/`information`.

Ora noto dall'IL di DA.MW.Broker (file 06 §3–§4):
1. **routing key** = `Domain.AreaId.StationCode.Group.Code` (es. `FPL2_HYCMLGRT.0.0.EVNCLIENT.2150`);
2. **binding key** per `SignInMsgGroup` = `Domain.*.*.<group>.*` (area/stazione esatte da confermare sui binding del PWS);
3. campi di `MsgInfo` **nel body**: 200 byte + payload, nessun header AMQP applicativo, nessun `reply_to`/`correlation_id`;
4. vhost `/`, exchange `topic` non durable.

Resta da osservare solo il formato dei messaggi watchdog (`MSG_DISPATCHER_WATCHDOG`, `MSG_GATEWAY_WATCHDOG`).

## 5. Verifica sul campo (da fare per prima cosa se si sceglie B)

Su un ambiente di test con il PWS originale funzionante:

1. Abilitare il plugin di management di RabbitMQ (se non lo è): `rabbitmq-plugins enable rabbitmq_management`, UI su `http://<host>:15672`.
2. In *Exchanges* verificare che esista `dca.middleware` (type `topic`) e annotare il vhost.
3. Creare una coda `debug.sniff` e un binding da `dca.middleware` con routing key `#` (copia di tutto il traffico).
4. In *Connections* / *Queues* osservare la connessione del PWS: nome, client properties, coda esclusiva, argomenti, e i suoi **binding** (rivelano il formato delle binding key per `EVNSERVER` e `<ProcessId>`).
5. Dal PWS generare messaggi noti, ad es.:
   - *Plant Management → Shift* → invia 8197 `L2L2_UPDATE_SHIFT` (payload 4 byte),
   - *Input Coils → Identify* → invia 2150 (70 byte) e attende 2152.
6. In `debug.sniff` → *Get messages* (Ack mode: *Nack requeue false* o *Automatic ack*), encoding *base64*: annotare **routing key, properties, headers e body**. Confrontare la lunghezza del body: `4` / `70` (solo payload) oppure `204` / `270` (MsgInfo + payload).
7. Ripetere per un messaggio dal server (es. watchdog o la risposta 2152).
8. In alternativa: Wireshark con dissector AMQP sulla porta 5672 (su loopback serve Npcap).
9. Aggiornare [01-Architettura-e-trasporto.md](01-Architettura-e-trasporto.md) §6 con i risultati, eliminando le voci [DA VERIFICARE].

## 6. Checklist di compatibilità

- [ ] Connection string `host:port:domain` (stessa sorgente o equivalente di `Configuration.xml`).
- [ ] Gruppo di invio `EVNCLIENT`; sottoscrizioni `EVNSERVER` + `<ProcessId>`.
- [ ] `Code` come stringa decimale; mappare `MSG_DISPATCHER_WATCHDOG`/`MSG_GATEWAY_WATCHDOG`; ignorare/loggare codici non numerici.
- [ ] `SourceId` = ProcessId univoco ≤ 20 caratteri.
- [ ] `PlcId`: `""`, oppure `DA$<target>`, oppure target con `$` invariato (es. `$DAEMON`).
- [ ] `TimeStamp` = OADate ora locale.
- [ ] Payload little-endian, packed, stringhe fisse NUL-padded con codepage Windows-1252 (o quella configurata) per le classi legacy e ASCII per quelle `BaseMessage`.
- [ ] Rispettare l'ordine dei campi di [04-Formati-binari.md](04-Formati-binari.md) (in particolare `L2L2_PdiRequest`, `L2L2_IdentifRequest.saddleNo` int16).
- [ ] Timeout risposta 30 s (configurabile).
- [ ] Gestione disconnessione: stato up/down, nessuna perdita di sottoscrizioni dopo riconnessione.
- [ ] Popup 8999: filtro area/stazione, livello, timeout, parametri tipizzati.

## 7. Test consigliati

- Unit test dei codec: per ogni struttura, `encode` → lunghezza attesa e offset dei campi (usare le tabelle del file 04; ad es. l'esempio esadecimale di `L2L2_IdentifRequest`).
- Round-trip `decode(encode(x)) == x`, troncamento a N-1 caratteri, stringhe vuote, caratteri non ASCII (è-à con 1252).
- Test d'integrazione contro un broker di test: invio 8197 e verifica nella coda `debug.sniff`; ciclo 2150 → 2152 con un finto server che risponde.
- Simulazione di disconnessione del broker durante una richiesta pendente.
