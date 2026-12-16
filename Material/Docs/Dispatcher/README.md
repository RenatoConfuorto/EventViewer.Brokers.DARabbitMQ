# Comunicazione PWS ↔ Dispatcher — documentazione di riferimento

Questa cartella descrive **come il client WinForm PWS (Process WorkStation) comunica con il server Level 2 ("Dispatcher" / Danieli Automation Middleware)**, ricostruito dal codice sorgente della solution. Serve come specifica per sviluppare un client equivalente.

## TL;DR

- Il PWS **non apre socket direttamente**: usa la DLL nativa `Bin\DCATcp.dll` (P/Invoke, `stdcall`, ANSI, **solo x86 32-bit**).
- La DLL distribuita è la **v7.5.11 "Danieli Automation Middleware 7 Interface (RabbitMQ with dca.middleware exchange name)"**: sotto il cofano è un client **AMQP 0-9-1 / RabbitMQ** (basato su `rabbitmq-c`), exchange `dca.middleware` di tipo `topic`, porta 5672, credenziali di default `guest`.
- Il "messaggio" applicativo è: **header `MsgInfo`** (dominio, gruppo, codice evento come stringa, sorgente, destinatario, timestamp, …) + **payload binario** (struct C packed, little-endian, stringhe a lunghezza fissa NUL-padded).
- Stringa di connessione: `host:port:domain` → nel deploy attuale `localhost:5672:FPL2_HYCMLGRT` (`Bin\Config\Configuration.xml`, nodo `General/Communication/@ConnectionString`).
- Il client **invia** sul gruppo `EVNCLIENT` e **si sottoscrive** ai gruppi `EVNSERVER` (broadcast) e `<ProcessId>` (messaggi diretti a lui).
- Richiesta/risposta: **nessun correlation id**. La risposta si riconosce **solo dal codice evento** atteso (es. 2150 → 2152). Timeout 30 s.
- Ricezione: un thread fa **polling ogni 1 s** della coda interna della DLL.

## Indice

| File | Contenuto |
|---|---|
| [01-Architettura-e-trasporto.md](01-Architettura-e-trasporto.md) | Livelli software, API esportate da `DCATcp.dll`, struttura `MsgInfo` byte per byte, codici di ritorno, cosa si sa (e cosa no) del trasporto RabbitMQ |
| [02-Dispatcher-runtime.md](02-Dispatcher-runtime.md) | Classe `DCAMW.Dispatcher` e `DispatcherEvents`: connessione, sottoscrizioni, invio, ricezione, listener, correlazione richiesta/risposta, eventi asincroni, riconnessione, bug noti |
| [03-Catalogo-messaggi.md](03-Catalogo-messaggi.md) | Tutti i codici evento, direzione, coppia richiesta/risposta, struttura dati, chi li usa nel PWS |
| [04-Formati-binari.md](04-Formati-binari.md) | Regole di serializzazione e layout con offset di ogni payload |
| [05-Guida-implementazione.md](05-Guida-implementazione.md) | Come costruire il nuovo client (2 strategie), pseudo-codice, checklist, punti aperti da verificare sul campo |
| [06-DA.CI-e-confronto.md](06-DA.CI-e-confronto.md) | Libreria gestita `DA.MW.Broker` (cartella `DA.CI`): header IMW7 byte per byte, routing/binding key, confronto con `DCATcp.dll`, raccomandazione, esempio d'uso (**leggere prima del 05**) |

> **Raccomandazione corrente** (file 06): usare `DA.MW.Broker` (DA.CI, set di assembly ora completo) in modalità header legacy `IMW7` come trasporto. L'header IMW7 è identico byte per byte a `MsgInfo` V7 e la routing key è `Domain.AreaId.StationCode.Group.Code`. Ripiego: `DCATcp.dll` via P/Invoke. In entrambi i casi il protocollo applicativo (file 02–04) non cambia.

## File sorgente analizzati

| File | Ruolo |
|---|---|
| `PWS/PWS.Common/Dispatcher/DCATcp.cs` | Wrapper P/Invoke `DCAMW.DCATcp` + classe `DCAMW.Dispatcher` (singleton, connessione, invio/ricezione, code di attesa) |
| `PWS/PWS.Common/Dispatcher/Dispatcher.cs` | `PWS.Common.DispatcherEvents.DispatcherEvents`: thread listener, dispatch dei messaggi ricevuti |
| `PWS/PWS.Common/Dispatcher/EvnDefs.cs` | Codici evento + classi messaggio "manuali" (`ToByteArray`/`FromByteArray`) |
| `PWS/PWS.Common/Dispatcher/IMsg.cs` | Interfaccia messaggi legacy |
| `PWS/PWS.Common/Communication/*.cs` | `BaseMessage` (serializzazione via reflection + `[MaxSize]`), messaggi nuovi (`L2L2_OfflineSetupReq`, `AnalysisData`, `ChemCompData`) |
| `PWS/PWS.Common/Extensions/BinaryExt.cs` | Helper di serializzazione usati da `BaseMessage` |
| `PWS/PWS.Common/ComDefs/ComDefs.cs` | `ALPHA_LENGTH=32`, `SHORTSTRING_LENGTH=80`, `LONGSTRING_LENGTH=256`, `CURRENT_CODE_PAGE` |
| `PWS/PWS.Main/MainPage.cs` | Avvio/arresto connessione, popup dal server, codepage |
| Consumatori | `ProductionFunctions/*`, `ProcessFunctions/OfflineSetup.cs`, `PlantStoppage/Stoppages.cs`, `PlantManagement/Shift.cs`, `ServerConfigurator/*`, `TechnologicalData/MaterialGrades.cs`, `PWS.Common/Misc/Utils.cs` |
| `Bin/DCATcp.dll` | DLL nativa (analizzata solo tramite stringhe ed export: nessun sorgente disponibile) |

## Legenda affidabilità

- **[CODICE]** ricavato direttamente dal sorgente C#: affidabile.
- **[DLL]** ricavato da stringhe/export della DLL nativa: affidabile come esistenza, interpretazione plausibile.
- **[DA VERIFICARE]** ipotesi: va confermata osservando il traffico reale (vedi 05, §"Verifica sul campo").
