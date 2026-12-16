# 02 — Comportamento a runtime di `Dispatcher` e `DispatcherEvents`

Tutto in questo file è **[CODICE]** (`PWS.Common/Dispatcher/DCATcp.cs` e `Dispatcher.cs`), salvo dove indicato.

## 1. Ciclo di vita

### Avvio (dopo il login — `MainPage.mainContainer_AfterPerformLogin`)
1. `mainContainer.CommunicationSystem = Dispatcher.GetInstance();`
   - Il costruttore crea il singleton, crea `DispatcherEvents` e **avvia un thread** `Events.ListenToMessages` (non background: `new Thread(...).Start()`).
2. `Dispatcher.GetInstance().EnlistMessage(EvnDefs.L2PWS_POPUP_MSG, PopupMsgEvent);` — si mette in ascolto dei popup dal server.
3. `Dispatcher.GetInstance().ConnectByString(string.Empty);`
   - stringa vuota → `GeneralManager.GetCommunicationConnectionString()` (da `Configuration.xml`: `localhost:5672:FPL2_HYCMLGRT`).
   - Parsing: `host:port:domain` (split sui primi due `:`).
4. Se `Dispatcher.ConnectSts() <= 0` → messaggio a video "PWS not connected to Dispatcher".
5. `mainContainer.HookConnectionDelegates()` — il framework DA aggancia i delegate `connectionUp/connectionDown` tramite `ICommunication.SetConnectionStatusDelegates` (usati per la "luce" L2 sulla status bar).

### `ConnectByParams(host, port, domain, clientName = null)`
1. `TProcessId = clientName ?? "<PWSAppName>-<PID>"`.
2. Legge la versione di `DCATcp.dll` (`FileVersionInfo`), imposta `isDcaTcpRabbit`, verifica coerenza V7 (vedi 01 §1). DLL mancante → `Exception("Dispatcher dll missing")`.
3. `DCATcp.CreateConnection(out connectionId, host, port, domain, AreaId: 0, StationCode: 0, ProcessId: TProcessId, NotifyHandle: IntPtr.Zero, NotifyEvent: 0, TimeOut: !Debugger.IsAttached)`.
   - `TimeOut=false` sotto debugger, per non far scadere l'heartbeat durante i breakpoint.
4. Se OK: `ConnectionStatus(connectionId).StatusCode` → `ConnSts` (1 connesso / 0 non connesso / -1 errore), `activityCnt = 0` se connesso.
5. **Sottoscrizioni**:
   ```
   SignInMsgGroup(connectionId, "EVNSERVER", 0, IntPtr.Zero, IntPtr.Zero);   // broadcast dal server
   SignInMsgGroup(connectionId, TProcessId,  0, IntPtr.Zero, IntPtr.Zero);   // messaggi diretti a questo client
   ```
   (commentati nel codice: `EVNSTS`, `DSPWDG`).

### Arresto
- Logout: `UnhookConnectionDelegates()` + `Dispatcher.DisconnectAll()` (`DCATcp.DestroyAllConnections()`), `ConnSts = -1`.
- Chiusura applicazione: `Dispatcher.DisconnectAll()` + `Environment.Exit(1)` (che termina anche il thread listener, altrimenti non background).
- `Disconnect()` (istanza): `SignOutMsgGroup` dei due gruppi, `DestroyConnection`, `connectionId = 0`, `Dispose()` (`IsDisposed = true` → il listener esce), azzera il singleton. Non chiamato dai consumatori attuali.

### Stato connessione `ConnSts` (statico)
| Valore | Significato |
|---|---|
| -1 | non connesso alla DLL / in disconnessione / errore |
| 0 | DLL ok, broker/dispatcher non raggiungibile |
| 1 | connesso |

`MainPage` mostra la luce L2 arancione "(Active)" quando `ConnectSts() == -1`.

## 2. Invio — `SendEventMessage(int code, byte[] data, string targetId = "")`

```csharp
MsgInfo m = new MsgInfo {
    Domain      = currentParams[2],          // dominio
    Group       = "EVNCLIENT",
    Code        = code.ToString(),           // V7: stringa
    AreaId      = 0, StationCode = 0,
    SourceId    = TProcessId,
    PlcId       = targetId.Contains("$") ? targetId
                : targetId != ""         ? "DA$" + targetId
                : "",
    PlcOp       = poUndefined, ReplyId = 0, ReplyResult = 0,
    TimeStamp   = DateTime.Now.ToOADate(),
    Mask = 0, Icon = iNone, Sender = 0, Destination = 0
};
int rc = DCATcp.SendMsg(connectionId, m, data, data.Length);
CheckCommunicationSys(rc);   // aggiorna stato up/down
return rc;
```

Il **destinatario logico** si esprime con `PlcId`. Esempi reali:
- nessun target (caso normale): il server instrada in base al codice evento;
- `SendEventMessage(12, …, sProcId)` → `PlcId = "DA$<sProcId>"` (comando a un processo specifico);
- `SendEventMessage(17, …, "$DAEMON")` → `PlcId = "$DAEMON"`;
- `SendEventMessage(8123, …, "SENTRYQ3IREPORT")` → `PlcId = "DA$SENTRYQ3IREPORT"`.

## 3. Ricezione — thread `DispatcherEvents.ListenToMessages`

```
Sleep(10 000)                         // attende la fine dello startup del PWS
do {
    Sleep(Dispatcher.LISTENER_DELAY)  // 1000 ms
    if (!Dispatcher.CheckCommunicationSys(out n)) continue;   // n = ConnStatus.RcvMsgInQueue
    for i in 0..n-1:
        if (ReceiveEventMessage(out code, out data) != MSG_QUEUE_EMPTY)
            try   { switch(code) { … deserializza + sblocca … } }
            catch { salva l'eccezione, logga i byte come UTF-8, sblocca semaforo[code] }
} while (!Dispatcher.GetInstance().IsDisposed)
```

`ReceiveEventMessage` chiama `DCATcp.ReceiveMsg(connectionId, …, RemoveMsg: true)`, converte `Code` in int (vedi 01 §3) e restituisce anche `SourceId`.

### Tabella di dispatch dei messaggi ricevuti

| Codice | Classe deserializzata | Semaforo sbloccato | Tipo |
|---:|---|---|---|
| 90010 | — | — | watchdog dispatcher, ignorato |
| 8999 `L2PWS_POPUP_MSG` | `L2PWS_PopupMsg` | `8999 + 10000` | evento asincrono |
| 2152 `L2L2_IDENTIF_ACK` | `L2L2_IdentifData` | `2152` | risposta |
| 2904 `L2L2_DST_OFFLINE_ANS` | `L2L2_OfflineSetupData` | `2904` | risposta |
| 2311 `L2L2_ROLL_CHANGE_ACK` | `L2L2_RollChangeAck` | `2311` | risposta |
| 2313 `L2L2_ROLL_CHANGE_REPORT` | `L2L2_RollChangeReport` | `2313` (⚠ non +10000, ma il risultato è letto da `Get_Async_Result`) | incoerente, nessun consumatore |
| 2502 `L2L2_SAMPLE_TO_PWS` | `L2L2_SampleToPWS` | `2502 + 10000` | evento asincrono |
| 8015 `L2L2_DELAY_CHANGE` | `L2L2_StpDelayChange` | `8015 + 10000` | evento asincrono |
| altri | — | — | **scartati in silenzio** |

L'oggetto deserializzato viene salvato in **un unico campo** per tipo (es. `L2_IdentifData`): conta solo l'ultimo ricevuto.

## 4. Richiesta/risposta — `QueueMessage`

```csharp
bool QueueMessage(int reqCode, int ansCode, byte[] data,
                  ProgressChangedEventHandler progress,      // ignorato (vedi bug)
                  RunWorkerCompletedEventHandler completed);
bool QueueMessage(int reqCode, int ansCode, byte[] data, int timeoutMs,
                  ProgressChangedEventHandler progress, RunWorkerCompletedEventHandler completed);
```

Meccanismo (strutture statiche indicizzate per **codice risposta**):
`semaphores[ans]` (AutoResetEvent), `Timeout[ans]`, `isTimeout[ans]`, `inProgress[ans]`, `isReqActive[ans]`.

1. Crea/resetta le voci per `ansCode`.
2. Avvia un `BackgroundWorker` con `BW_DoWork(reqCode, ansCode, data)`:
   1. se `reqCode > 0` → `SendEventMessage(reqCode, data)`;
   2. `isTimeout[ans] = true`;
   3. `semaphores[ans].WaitOne(Timeout[ans])` (default `ANSWER_TIMEOUT = 30000` ms);
   4. se `isTimeout[ans]` è ancora true → `e.Cancel = true`, `isReqActive[ans] = false`;
   5. altrimenti `e.Result = Events.Get_BW_Result(ans)` (l'oggetto deserializzato) — se nel listener c'era stata un'eccezione di deserializzazione viene rilanciata → `e.Error`.
3. Il listener, ricevuto il codice `ans`, chiama `CheckEvnInSemaphore(ans)`: `isTimeout[ans] = false; semaphores[ans].Set()`.
4. Il consumatore riceve `RunWorkerCompleted` sul thread UI con: `e.Error` / `e.Cancelled` (timeout) / `e.Result`.

`Get_BW_Result` restituisce oggetti solo per: 2152 → `L2L2_IdentifData`, 2904 → `L2L2_OfflineSetupData`, 2311 → `L2L2_RollChangeAck`. Per gli altri `Result = null`.

**Fire-and-forget**: i consumatori passano `ansCode = -1`. Il messaggio viene inviato, poi il worker attende 30 s su `semaphores[-1]` e termina come *Cancelled*. Innocuo ma spreca un thread per 30 s.

Variante senza BackgroundWorker: `DoWorkWithoutBW(req, ans, data, Action<bool cancel, object result, Exception err>)` — stessa logica, sincrona sul thread chiamante; `Get_No_BW_Result` restituisce sempre `null` (tutti i case commentati). Non usata.

## 5. Eventi non sollecitati — `EnlistMessage` / `EngageWaitMessage` / `DismissMessage`

Per i messaggi che il server invia spontaneamente (popup, cambio fermata, campione).

- `AsyncEvnCode(code) = code + 10000` → chiave del semaforo dedicato (per non collidere con le attese sincrone sullo stesso codice).
- `EnlistMessage(code, completed)`: crea `semaphores[code+10000]` e **un** `BackgroundWorker` per codice (`asyncEvents[code]`), con `Async_DoWork` che fa `WaitOne()` **senza timeout**; al risveglio `e.Result = Events.Get_Async_Result(code)`. Poi chiama `EngageWaitMessage`.
- `EngageWaitMessage(code)`: riavvia il worker se non è già in esecuzione. **Il consumatore deve richiamarlo dopo ogni evento** (è one-shot). Esempio: `MainPage.PopupMsgEvent` e `popupTimer_Tick` richiamano `EngageWaitMessage(L2PWS_POPUP_MSG)`.
- `DismissMessage(code)`: `CancelAsync` del worker, rimozione e `Set()` dei semafori per sbloccarlo.

Conseguenze: tra un evento e il riarmo i messaggi successivi sovrascrivono il campo condiviso; l'`AutoResetEvent` resta segnalato, quindi al riarmo si riceve subito **l'ultimo** messaggio (gli intermedi sono persi).

Uso attuale: solo `L2PWS_POPUP_MSG` è effettivamente sottoscritto (in `Stoppages.cs` l'`EnlistMessage(L2L2_DELAY_CHANGE, …)` è commentato; `L2L2_SAMPLE_TO_PWS` non ha `EnlistMessage`).

## 6. Rilevazione up/down e riconnessione — `CheckCommunicationSys`

Chiamata dal listener ogni secondo e dopo ogni send/receive.
- Se offline mode (`GeneralManager.GetOfflineMode()`) o `ConnSts == -1` → non fa nulla.
- Legge `ConnectionStatus`: `StatusCode` e `RcvMsgInQueue`.
- `StatusCode ∈ {SUCCESS, MSG_QUEUE_EMPTY}` → connesso: al primo giro (`activityCnt == 0`) invoca `connectionUp()` (se c'erano stati fallimenti o è il primo tentativo) e logga; `activityCnt++`, `ConnSts = 1`.
- Altrimenti, se prima era attivo (`activityCnt > 0`) → `TotConnFailures++`, `ConnSts = 0`, `connectionDown()`, log "lost connection"; tenta `ConnectByString(...)` **solo se `connectionId == 0`** (cioè quasi mai): in pratica la **riconnessione è demandata alla DLL**, che la gestisce da sé ("Connection restored…", sottoscrizioni preservate).

## 7. Bug e stranezze da NON replicare (o da conoscere)

1. **Nessuna correlazione vera**: le risposte si abbinano solo per codice evento. Due richieste concorrenti con lo stesso codice risposta (es. due Identify) si pestano i piedi; una risposta arrivata in ritardo dopo un timeout può "rispondere" alla richiesta successiva. `ReplyId` di `MsgInfo` esiste ma non è usato.
2. **Race sul timeout**: `isTimeout[ans] = true` viene impostato *dopo* l'invio. Se la risposta arriva prima di quella riga, il flag viene riportato a true e la richiesta risulta in timeout pur avendo la risposta (il semaforo è già segnalato, quindi il timeout scatta subito).
3. **Risposte mai gestite**: 2014 `PRODCOIL_ACK`, 2302 `PDI_ACK`, 2461 `COIL_RELEASE_ACK`, 2501 `PRINT_LABEL_ACK` non sono nello `switch` del listener → quelle richieste finiscono **sempre in timeout dopo 30 s** (i consumatori hanno callback vuote, quindi nessuno se ne accorge).
4. L'overload `QueueMessage(req, ans, data, progress, completed)` ignora `progress` e passa `null` (e usa sempre 30 s).
5. Dizionari statici (`Dictionary`) acceduti da più thread senza lock.
6. Il listener parte con 10 s di ritardo fisso e fa polling a 1 s: latenza fino a ~1 s su ogni risposta.
7. `MainPage.PopupMsgEvent`: il filtro sulla stazione confronta `AreaId` con l'hostname invece di `StationId` (copy/paste).
8. `CheckEvnInSemaphore` ha un controllo inutile `semaphores.Count > 0`.
9. `L2L2_ROLL_CHANGE_REPORT` sblocca il semaforo sincrono ma il risultato è esposto da `Get_Async_Result`.
