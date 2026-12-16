# 03 — Catalogo dei messaggi

Codici da `PWS/PWS.Common/Dispatcher/EvnDefs.cs` **[CODICE]**. Direzione: `PWS→L2` = inviato dal client, `L2→PWS` = ricevuto. Il layout binario di ogni struttura è nel file [04-Formati-binari.md](04-Formati-binari.md).

## 1. Messaggi effettivamente usati

### Richieste con risposta attesa (`QueueMessage(req, ans, …)`)

| Richiesta | Risposta attesa | Struttura richiesta | Struttura risposta | Gestita dal listener? | Consumatore |
|---|---|---|---|---|---|
| 2150 `L2L2_IDENTIF_REQUEST` (PWS→Report: invia dati identificazione a L1) | 2152 `L2L2_IDENTIF_ACK` | `L2L2_IdentifRequest` (70 B) | `L2L2_IdentifData` (4 B) | ✔ | `ProductionFunctions/InputCoilsMng.cs` |
| 2301 `L2L2_PDI_REQUEST` (PWS→Sentry: richiesta PDI a L3) | 2302 `L2L2_PDI_ACK` | `L2L2_PdiRequest` (324 B) | — | ✘ (timeout) | `InputCoilsMng.cs` |
| 2305 `L2L2_MASTER_DATA_REQUEST` (PWS→Sentry: richiesta master data a L3) | 2302 `L2L2_PDI_ACK` ("ACK TO BE DONE") | `L2L2_MasterDataRequest` (64 B) | — | ✘ (timeout) | `ProcessFunctions/SystemConfig.cs`, `TechnologicalData/MaterialGrades.cs` |
| 2903 `L2L2_DST_OFFLINE_REQ` = `L2L2_SETUP_OFFLINE_REQ` (PWS→DST) | 2904 `L2L2_DST_OFFLINE_ANS` | `Communication.EvnDefs.L2L2_OfflineSetupReq` (144 B, `BaseMessage`) | `L2L2_OfflineSetupData` (8 B) | ✔ | `ProcessFunctions/OfflineSetup.cs` |
| 2013 `L2L2_PRODCOIL_CHANGE` (report coil prodotto) | 2014 `L2L2_PRODCOIL_ACK` | `L2L2_ProdCoilChange` (44 B) | (`L2L2_ProdCoilData`, 4 B) | ✘ (timeout) | `ProductionFunctions/ProducedCoilsMng.cs` |
| 2460 `L2L2_COIL_RELEASE` (rilascio coil → task report) | 2461 `L2L2_COIL_RELEASE_ACK` | `L2L2_CoilRelease` (40 B) | — | ✘ (timeout) | `ProducedCoilsMng.cs` |
| 2500 `L2L2_PRINT_LABEL` (stampa etichetta coil) | 2501 `L2L2_PRINT_LABEL_ACK` | `L2L2_PrintCoilLabel` (84 B) | — | ✘ (timeout) | `ProducedCoilsMng.cs`, `PackagesMng.cs` |

### Messaggi fire-and-forget (`QueueMessage(req, -1, …)` o `SendEventMessage`)

| Codice | Nome | Struttura | Target (`PlcId`) | Consumatore |
|---:|---|---|---|---|
| 2001 | `L2L2_SCHEDULE_REQUEST` (PWS→Sentry) | `L2L2_ScheduleRequest` (72 B) | — | `ScheduleMng.cs` |
| 2009 | `L2L2_SCHEDULE_DELETE` | `L2L2_CoilDeleted` (132 B) | — | `ScheduleMng.cs`, `InputCoilsMng.cs` |
| 2010 | `L2L2_SCHEDULE_CHANGE` | `L2L2_ScheduleChange` (72 B) | — | `InputCoilsMng.cs` |
| 2012 | `L2L2_INCOIL_CHANGE` | `L2L2_InCoilChange` (44 B) | — | `InputCoilsMng.cs` |
| 2016 | `L2L2_EXIT_SADDLES_CHANGE` (PWS→SentryWMS) | `L2_OfflineLineStatusRequest` (**0 B**, body vuoto) | — | `Forms/TransportRequestEdit.cs` |
| 2531 | `L2L2_WMS_TRANSPORT_REQUEST` (PWS→Sentry) | `L2L2_TransportRequest` (140 B) | — | `Forms/TransportRequestEdit.cs`, `Forms/PackageEdit.cs` |
| 8015 | `L2L2_DELAY_CHANGE` (nuova fermata) | `L2L2_StpDelayChange` (8 B) | — | `PlantStoppage/Stoppages.cs` |
| 8160 | `L2L2_PURGE_REQUEST` | `L2L2_PurgeRequest` (68 B) | — | `ServerConfigurator/DBTablePurge.cs` |
| 8197 | `L2L2_UPDATE_SHIFT` (PWS→task fermate: aggiorna turno al prossimo check) | `L2L2_UpdShift` (4 B) | — | `PlantManagement/Shift.cs` |
| 12 | `L2L2_SET_LOG_LEVEL` | `L2L2_SetEvnCommand` (28 B) con `cmdCode=12`, `cmdIntParam=<livello>` | `DA$<processId>` | `ServerConfigurator/ProcessStartup.cs` (`SendEventMessage`) |
| 17 | (comando daemon "app notice") | `L2L2_SetEvnCommand` con `cmdCode=17`, `cmdTextParam="DAE_RELOAD_PROCESS"` | `$DAEMON` | `ProcessStartup.cs` (`SendEventMessage`) |
| 8123 | (report statement Q3I, codice letterale) | stringa SQL grezza, lunghezza = lunghezza testo, nessun terminatore, codepage corrente | `DA$SENTRYQ3IREPORT` | `PWS.Common/Misc/Utils.cs` `CheckForQ3IUpdate()` |

### Messaggi non sollecitati dal server (L2→PWS)

| Codice | Nome | Struttura | Sottoscritto? | Effetto nel PWS |
|---:|---|---|---|---|
| 8999 | `L2PWS_POPUP_MSG` | `L2PWS_PopupMsg` (628 B) | ✔ `EnlistMessage` in `MainPage` | popup all'operatore (vedi sotto) |
| 8015 | `L2L2_DELAY_CHANGE` | `L2L2_StpDelayChange` | ✘ (`EnlistMessage` commentato) | avrebbe aperto l'edit fermata a fine fermata |
| 2502 | `L2L2_SAMPLE_TO_PWS` (Report→PWS, campione non schedulato) | `L2L2_SampleToPWS` (40 B) | ✘ | deserializzato ma nessun consumatore |
| 2313 | `L2L2_ROLL_CHANGE_REPORT` | `L2L2_RollChangeReport` (4 B) | ✘ | nessuno |
| `MSG_DISPATCHER_WATCHDOG` (→90010) | watchdog | — | implicito | ignorato |
| `MSG_GATEWAY_WATCHDOG` (→90000) | watchdog | — | implicito | ignorato |

#### Gestione popup 8999 (`MainPage.PopupMsgEvent`)
- Mostrato solo se `AreaId` è vuoto o uguale a `GLOBAL_AREA`/`GLOBAL_CENTER` (dall'area di login, es. `PL$MILLING` → area `PL`, centro `MILLING`) e la stazione combacia (vedi bug in 02 §7.7).
- Durata: `Timeout` secondi se 1..29, altrimenti 10 s.
- Testo: `string.Format(Translate(MsgText), MsgParams)` → `MsgText` è una chiave di traduzione con segnaposto `{0}..{4}`.
- `Level`: 1 = info (verde), 2 = warning (giallo), 3 = errore (rosso), altro = info.
- Dopo la chiusura riarma con `EngageWaitMessage(8999)`.

## 2. Codici definiti ma non usati dal PWS attuale

| Codice | Nome | Note |
|---:|---|---|
| 2002 | `L2L2_SCHEDULE_ACK` | "not used" |
| 2030 | `L2L2_INSPECTION_RESULT_LEV3` | struttura `L2L2_InspectionResult` (4 B) |
| 2133 / 2135 | `L2L2_MODEL_SETUP_OFFLINE_REQ` / `_OFFLINE` | strutture commentate |
| 2310 | `L2L2_ROLL_CHANGE` | `L2L2_RollChange` (8 B); risposta 2311 `L2L2_RollChangeAck` gestita dal listener |
| 2312 | `L2L2_ROLL_CHANGE_WARNING` | `L2L2_RollChangeWarning` (288 B) |
| 2315 / 2316 | `L2L2_ROLL_CHANGE_INFO` / `_LEV3` | — |
| 2503 / 2504 | `L2L2_PRINT_SAMPLE_LABEL` / `_ACK` | — |
| 3090 / 3091 | `L2L2_PLANT_DATA_CHANGED` / `_ACK` | — |
| 8501 | `L2L2_QCS_RESET` | `L2L2_QcsReset` (0 B) |
| 2614 | `L2L2_PLANT_OVERVIEW` (commentato) | `L2L2_PlantOverview` — classe presente ma `ToByteArray`/`FromByteArray` non coerenti, non usarla come riferimento |

Struttura ausiliaria non associata a un codice: `L2L2_RollDataReq` (36 B).

## 3. Messaggi "nuova generazione" (`BaseMessage`)

In `PWS.Common/Communication/EvnDefs/`:
- `L2L2_OfflineSetupReq` — usato (2903).
- `AnalysisData` (`AlloyCode[32]`, `AlloyId[32]`, `AlloyDescription[80]`, `ChemComp: ChemCompData`) e `ChemCompData` (sequenza di `float` per elemento chimico) — nessun codice evento associato nel Dispatcher; probabilmente usati altrove/futuri. `BaseMessage` prevede l'attributo `[Message(n)]` per associare il numero di messaggio, ma nessuna classe lo usa.
