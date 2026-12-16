# 01 — Architettura e trasporto

## 1. Livelli software

```
┌──────────────────────────────────────────────────────────────────────┐
│ Pagine PWS (InputCoilsMng, OfflineSetup, Stoppages, MainPage, …)     │
│   costruiscono un EvnDefs.Xxx, chiamano ToByteArray() e poi          │
│   Dispatcher.GetInstance().QueueMessage(...) / SendEventMessage(...) │
├──────────────────────────────────────────────────────────────────────┤
│ DCAMW.Dispatcher            (PWS.Common/Dispatcher/DCATcp.cs)        │
│   singleton; connessione; invio; code di attesa risposte            │
│ PWS.Common.DispatcherEvents.DispatcherEvents  (Dispatcher.cs)        │
│   thread listener (polling 1 s); deserializza; sblocca le attese    │
├──────────────────────────────────────────────────────────────────────┤
│ DCAMW.DCATcp (static)       P/Invoke verso DCATcp.dll               │
├──────────────────────────────────────────────────────────────────────┤
│ Bin\DCATcp.dll  v7.5.11 (x86, nativa, closed source)                 │
│   "Danieli Automation Middleware 7 Interface                          │
│    (RabbitMQ with dca.middleware exchange name)"                      │
│   basata su rabbitmq-c (librabbitmq)                                  │
├──────────────────────────────────────────────────────────────────────┤
│ RabbitMQ broker  host:5672   exchange "dca.middleware" (topic)       │
├──────────────────────────────────────────────────────────────────────┤
│ Processi server L2 (Report, Sentry, DST, Roll mgmt, Daemon, …)       │
└──────────────────────────────────────────────────────────────────────┘
```

Note **[CODICE]**:
- Namespace del wrapper: `DCAMW` (non `PWS.Common.Dispatcher`, nonostante la cartella).
- Il file `DCATcp.cs` ha `#define DSP_INTERFACE_VERSION_700`: il campo `MsgInfo.Code` è **stringa** (81 char). Con le versioni ≤ 6.x era `int`. A runtime `ConnectByParams` controlla che la major version della DLL sia coerente (≥7 ⇔ Code stringa), altrimenti lancia `ApplicationException("DCATcp interface version mismatch…")`.
- Se `FileDescription` della DLL contiene `"abbit"` → `isDcaTcpRabbit = true` (modalità RabbitMQ). In questo caso il ProcessId **non** viene troncato a 20 caratteri (vedi §4).
- I progetti sono compilati `PlatformTarget=x86` perché la DLL è a 32 bit (PE machine `0x14c`).

## 2. API esportate da DCATcp.dll

Export trovati nella DLL **[DLL]**; quelli marcati ✔ sono dichiarati e usati dal wrapper C# **[CODICE]**.

| Funzione | Usata | Firma C# (stdcall, CharSet.Ansi) |
|---|---|---|
| `DCATcp_CreateConnection` | ✔ | `int (out int ConnectionId, string Host, int Port, string Domain, int AreaId, int StationCode, string ProcessId, IntPtr NotifyHandle, int NotifyEvent, bool TimeOut)` |
| `DCATcp_DestroyConnection` | ✔ | `int (int ConnectionId)` |
| `DCATcp_DestroyAllConnections` | ✔ | `int ()` |
| `DCATcp_SignInMsgGroup` | ✔ | `int (int ConnectionId, string Group, int WinMsgCode, IntPtr WinHandle, IntPtr EvnHandle)` |
| `DCATcp_SignOutMsgGroup` | ✔ | `int (int ConnectionId, string Group)` |
| `DCATcp_SendMsg` | ✔ | `int (int ConnectionId, ref MsgInfo info, byte[] data, int dataLen)` |
| `DCATcp_ReceiveMsg` | ✔ | `int (int ConnectionId, out IntPtr infoPtr, out IntPtr dataPtr, out int dataLen, bool removeMsg)` |
| `DCATcp_ReceiveMsgByGroup` | dichiarata, non usata | `int (int ConnectionId, out IntPtr infoPtr, out IntPtr dataPtr, out int dataLen, string group, bool removeMsg)` |
| `DCATcp_ConnectionStatus` | ✔ | `IntPtr (int ConnectionId)` → puntatore a `ConnStatus` |
| `DCATcp_InitLogCallback` | dichiarata, non usata | 9 callback `void (int ConnectionId, string info)`: Connection, Disconnection, AliveMsgTimeout, RcvQueueFull, SndQueueFull, RcvThreadException, SndThreadException, MsgReceived, MsgSent |
| `DCATcp_Version` | no | `@0` (nessun parametro) |
| `DCATcp_Ack` | no | `@12` (12 byte di parametri) |
| `DCATcp_Nack` | no | `@16` |
| `DCATcp_ReceiveMsgAck` | no | `@24` |
| `DCATcp_ReceiveMsgByGroupAck` | no | `@28` |
| `DCATcp_ReceiveFirstMsgByGroupAck` | no | `@28` |
| `DCATcp_SetMsgProcessor` | no | `@8` (probabile callback push invece del polling) |

Le varianti `*Ack`/`Nack` indicano che la DLL v7 supporta anche l'ack manuale AMQP; il PWS usa la modalità semplice (`ReceiveMsg` con `RemoveMsg=true`).

### Codici di ritorno **[CODICE]**

| Valore | Costante | Significato |
|---|---|---|
| 0 | `SUCCESS` | OK / connesso |
| 1 | `FAILURE` | errore generico |
| 2 | `EXCEPTION` | eccezione interna alla DLL |
| 3 | `NOT_CONNECTED` | connessione non attiva |
| 4 | `MSG_QUEUE_EMPTY` | nessun messaggio in coda |
| 5 | `INVALID_PARAM` | parametro non valido |

## 3. Struttura `MsgInfo` (header del messaggio)

`[StructLayout(Sequential, Pack = 1, CharSet = Ansi)]` — versione V7 (`Code` stringa). Dimensione totale **200 byte**. Le stringhe `ByValTStr SizeConst=N` sono array ANSI di N byte, NUL-terminati (quindi max N-1 caratteri utili).

| Offset | Size | Campo | Tipo C | Valore inviato dal PWS |
|---:|---:|---|---|---|
| 0 | 21 | `Domain` | `char[21]` | dominio dalla connection string (es. `FPL2_HYCMLGRT`) |
| 21 | 21 | `Group` | `char[21]` | sempre `"EVNCLIENT"` |
| 42 | 81 | `Code` | `char[81]` | codice evento in decimale, es. `"2150"` |
| 123 | 4 | `AreaId` | `int32` | 0 |
| 127 | 4 | `StationCode` | `int32` | 0 |
| 131 | 21 | `SourceId` | `char[21]` | ProcessId del client (vedi §4) |
| 152 | 21 | `PlcId` | `char[21]` | destinatario: `""` = nessuno; se il target contiene `$` → così com'è; altrimenti `"DA$" + target` |
| 173 | 1 | `PlcOp` | `uint8` enum | 0 = `poUndefined` |
| 174 | 4 | `ReplyId` | `int32` | 0 |
| 178 | 1 | `ReplyResult` | `uint8` | 0 |
| 179 | 8 | `TimeStamp` | `double` | `DateTime.Now.ToOADate()` (giorni da 30/12/1899, ora **locale**) |
| 187 | 4 | `Mask` | `int32` | 0 |
| 191 | 1 | `Icon` | `uint8` enum | 0 = `iNone` |
| 192 | 4 | `Sender` | `uint32` | 0 (lo imposta il Dispatcher) |
| 196 | 4 | `Destination` | `uint32` | 0 ("tutti i ricevitori abilitati") |

Enum:
- `PlcOperation : byte { poUndefined=0, poSynchroFetch=1, poFetch=2, poSend=3, poSafeSend=4, poInternal=5 }`
- `MsgIcon : byte { iNone=0, iInfo=1, iWarning=2, iError=3, iConfirmation=4, iCustom=5 }`

In ricezione il PWS legge **solo** `Code` e `SourceId`. Il resto viene ignorato.

### Codici non numerici in ricezione **[CODICE]**
`Code` viene parsato con `int.TryParse`. Se non è numerico:
- `"MSG_DISPATCHER_WATCHDOG"` → 90010 (ignorato dal listener)
- `"MSG_GATEWAY_WATCHDOG"` → 90000 (ignorato: cade nel `default`)
- qualunque altro → il messaggio viene trattato come "coda vuota" e scartato.

## 4. Identità del client (ProcessId / SourceId)

**[CODICE]** `TProcessId = ClientName ?? GetStationId()` dove `GetStationId() = GeneralManager.GetPWSAppName() + "-" + <PID del processo>`.
- Con DLL non-Rabbit viene troncato a 20 caratteri.
- È usato come `ProcessId` in `CreateConnection`, come `SourceId` in ogni messaggio inviato e come **nome di un gruppo sottoscritto** (così il server può rispondere solo a questo client).

## 5. Struttura `ConnStatus` (solo interop)

Restituita da `DCATcp_ConnectionStatus`. Il PWS usa solo `StatusCode` (0 = connesso, 3 = non connesso) e `RcvMsgInQueue` (n° messaggi pronti da leggere).

| Campo | Tipo |
|---|---|
| `Host` | `char[21]` |
| `Port` | `int32` |
| `Domain` | `char[21]` |
| `StatusCode` | `int32` |
| `RcvMsgInQueue` / `SndMsgInQueue` | `int32` |
| `LastSentMsgTime` / `LastReceivedMsgTime` | `double` (OADate) |
| `RcvThreadOn` / `SndThreadOn` / `ConnectionThreadOn` | `bool` (marshalling .NET di default: BOOL 4 byte) |

## 6. Trasporto RabbitMQ — cosa si ricava dalla DLL **[DLL]**

Stringhe presenti nel binario `DCATcp.dll` 7.5.11:

| Stringa | Interpretazione |
|---|---|
| `dca.middleware` | nome dell'exchange |
| `topic` | tipo dell'exchange |
| `%s.%s.%s.%s`, `%s.%s.%s.%s.%s`, `%s.%s.%s.%s%s`, `.*` | formati di **routing key / binding key** a 4–5 segmenti, con wildcard `*` |
| `RMQExclusiveQueue` | coda esclusiva per connessione (nome/flag) |
| `x-expires`, `x-max-length` | argomenti della coda (scadenza e lunghezza massima) |
| `guest` | utente/password di default |
| `product`, `connection_name`, `version`, `copyright`, `information`, `Danieli Automation Middleware`, `2.0 (C)`, `http://www.danieliautomation.com` | client properties AMQP inviate in `Connection.StartOk` |
| `heartbeat`, `heartbeat timeout, connection closed` | heartbeat AMQP attivo (collegato al parametro `TimeOut` di `CreateConnection`) |
| `Connected to host:<%s> port:<%d>`, `Connection restored with host…`, `Closed connection … Consumer data PRESERVED for next connection` | **la DLL si riconnette da sola** e mantiene le sottoscrizioni |
| `Internal receive queue is full. Messages discarded` | la coda interna lato client ha un limite: se non si legge, i messaggi vengono persi |
| `Sent message Code: <%s>,Group <%s>, Domain:<%s>,Area:<%d>,StationCode:<%d> Data Size: %d bytes` | log di invio: i campi chiave del routing sono Code, Group, Domain, Area, StationCode |
| `Received message.Msg delivery Tag: %lu, internal queue length: %d` | consumo con delivery tag AMQP |

**Mapping AMQP** (confermato dall'IL della libreria gestita Danieli `DA.MW.Broker`, che implementa lo stesso protocollo in modalità legacy IMW7; dettagli in [06](06-DA.CI-e-confronto.md) §3–§4):
- **Body AMQP = `MsgInfo` (200 byte) + payload**; nessun header AMQP applicativo.
- **Routing key** = `Domain.AreaId.StationCode.Group.Code`, es. `FPL2_HYCMLGRT.0.0.EVNCLIENT.2150` (vuoto → `*`; nota: il gruppo viene **dopo** area e stazione).
- `SignInMsgGroup(group)` ⇒ binding della coda esclusiva con chiave `Domain.<area>.<station>.<group>.*` — area/stazione esatte (`0.0`) o `*` **[DA VERIFICARE]** leggendo i binding della coda del PWS nella UI di management.
- Exchange `dca.middleware`, `topic`, non durable; vhost `/`; coda con `x-max-length = 5000`, `x-expires = 30000`.

Fino a verifica, l'unica strada certamente compatibile è **usare la stessa DLL** (vedi 05, strategia A).
