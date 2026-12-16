# 04 — Formati binari dei payload

Questo è il contenuto del parametro `data` di `DCATcp_SendMsg` / `DCATcp_ReceiveMsg`, cioè il corpo applicativo che segue l'header `MsgInfo`.

## 1. Regole generali di serializzazione **[CODICE]**

Le classi legacy in `EvnDefs.cs` usano `BinaryWriter`/`BinaryReader` .NET su `MemoryStream`:

| Tipo C# | Byte | Codifica |
|---|---:|---|
| `int` | 4 | little-endian, complemento a 2 |
| `short` | 2 | little-endian |
| `float` | 4 | IEEE-754 single, little-endian |
| `double` | 8 | IEEE-754 double, little-endian |
| `string` a lunghezza fissa N | N | vedi sotto |

- **Nessun padding/allineamento**: i campi sono contigui (equivalente a `#pragma pack(1)` in C).
- **Nessun prefisso di lunghezza**: le stringhe non usano `BinaryWriter.Write(string)` (che scriverebbe un prefisso 7-bit), ma byte grezzi a lunghezza fissa.
- **Ordine dei campi = ordine delle chiamate in `ToByteArray()`**, che non sempre coincide con l'ordine di dichiarazione (es. `L2L2_PdiRequest`).

### Stringhe — classi legacy (`EvnDefs.cs`)
Scrittura:
```csharp
string s = value.Length >= N ? value.Substring(0, N - 1) : value;   // max N-1 caratteri
byte[] b = Encoding.GetEncoding(CommonDefs.CURRENT_CODE_PAGE).GetBytes(s.PadRight(N, '\0'));
```
→ sempre **NUL-terminata**, riempita di `\0` fino a N byte.

Lettura: legge N byte, decodifica con la stessa codepage, `TrimEnd(' ', '\0')`.

`CURRENT_CODE_PAGE`: 0 nel codice → all'avvio `MainPage` lo sostituisce con la codepage ANSI di sistema (`Encoding.GetEncoding(0).CodePage`, tipicamente **1252**), sovrascrivibile da `App.config` `<ExtendedParameters><add key="codepage" value="1251"/>`. Il nuovo client deve usare **la stessa codepage del server** (default: Windows-1252).

Eccezione: `L2L2_SetEvnCommand.cmdTextParam` usa `EvnDefs.ASCIIStringToByteArray(s, 20)` che tronca a **20** caratteri (non 19) → può non essere NUL-terminata.

Eccezione: `L2PWS_PopupMsg` e `L2L2_RollChangeWarning` leggono con `BinaryReader.ReadChars(n)`, che usa l'encoding di default del reader (**UTF-8**); per testo ASCII è equivalente.

### Stringhe — classi `BaseMessage` (`Communication/`)
- Proprietà pubbliche serializzate **nell'ordine restituito da `GetType().GetProperties()`** (in pratica ordine di dichiarazione).
- `string` con `[MaxSize(N)]` → N byte, encoding **ASCII** (non la codepage!): se `len > N` tronca a N-1, se `len == N` **non** tronca (nessun terminatore), poi pad con `\0`.
- In lettura: `str.Remove(str.IndexOf('\0')).Trim()` → **lancia eccezione se non c'è nessun `\0`** nei N byte.
- `bool` occupa `MaxSize` byte (default 1); tipi valore: `Marshal.SizeOf(type) * MaxSize`; proprietà di tipo `IMessage` annidate: serializzate in linea.
- `FromByteArray` lancia `InvalidDataException` se la lunghezza ricevuta ≠ dimensione attesa.

Costanti: `ALPHA_LENGTH = 32`, `SHORTSTRING_LENGTH = 80`, `LONGSTRING_LENGTH = 256`.

Nelle tabelle seguenti: `char[N]` = stringa fissa come sopra; offset in byte decimali.

## 2. Richieste PWS → L2

### `L2L2_IdentifRequest` — 2150 — 70 byte
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `coilNo` | int32 | |
| 4 | 32 | `coilId` | char[32] | |
| 36 | 2 | `saddleNo` | **int16** | |
| 38 | 32 | `parentFunction` | char[32] | il PWS mette `Utils.GetStationName()` |

### `L2L2_PdiRequest` — 2301 — 324 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `coilNo` | int32 |
| 4 | 32 | `sCoilId` | char[32] |
| 36 | 32 | `sParentFunction` | char[32] |
| 68 | 256 | `sRemark` | char[256] |

(attenzione: `sParentFunction` è scritto **prima** di `sRemark`)

### `L2L2_MasterDataRequest` — 2305 — 64 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 32 | `sMasterKey` | char[32] |
| 32 | 32 | `sParentFunction` | char[32] |

(`StructSize` dichiara 68, ma i byte scritti sono 64)

### `L2L2_OfflineSetupReq` (`BaseMessage`, ASCII) — 2903 — 144 byte
| Off | Size | Campo | Tipo | Valore dal PWS |
|---:|---:|---|---|---|
| 0 | 4 | `nPwsCounter` | int32 | contatore richieste (`GetPwsCounter()`) — ritorna nella risposta |
| 4 | 32 | `sSourceId` | char[32] | nome stazione |
| 36 | 4 | `nPieceNo` | int32 | coil no |
| 40 | 32 | `sPieceId` | char[32] | coil id |
| 72 | 32 | `sAreaId` | char[32] | `GLOBAL_AREA` |
| 104 | 32 | `sCenterId` | char[32] | `GLOBAL_CENTER` |
| 136 | 4 | `nSetupMode` | int32 | |
| 140 | 4 | `nControlMode` | int32 | |

### `L2L2_ProdCoilChange` — 2013 — 44 byte
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `opCode` | int32 | default 1; il PWS invia 2 = update record |
| 4 | 4 | `outCoilCnt` | int32 | |
| 8 | 32 | `coilId` | char[32] | |
| 40 | 4 | `statusChange` | int32 | |

### `L2L2_CoilRelease` — 2460 — 40 byte
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `nOutCoilCnt` | int32 | |
| 4 | 32 | `sOutCoilId` | char[32] | |
| 36 | 4 | `nReleaseFlag` | int32 | 0 = invia a PCT; 1 = rilascia e invia a PCT (il PWS usa 1) |

### `L2L2_PrintCoilLabel` — 2500 — 84 byte
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `nCoilCnt` | int32 | slice/coil counter |
| 4 | 32 | `sCoilId` | char[32] | |
| 36 | 4 | `nMasterCoilCnt` | int32 | |
| 40 | 4 | `nLineNum` | int32 | n° stampante / formato etichetta |
| 44 | 32 | `sOperator` | char[32] | utente loggato |
| 76 | 4 | `nLabelType` | int32 | |
| 80 | 4 | `nLabelNum` | int32 | n° copie |

### `L2L2_ScheduleRequest` — 2001 — 72 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `requestCode` | int32 |
| 4 | 4 | `coilCnt` | int32 |
| 8 | 32 | `coilId` | char[32] |
| 40 | 32 | `scheduleId` | char[32] |

### `L2L2_CoilDeleted` — 2009 — 132 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 32 | `scheduleId` | char[32] |
| 32 | 4 | `coilNo` | int32 |
| 36 | 32 | `coilId` | char[32] |
| 68 | 32 | `reasonCode` | char[32] |
| 100 | 32 | `pwsUser` | char[32] |

### `L2L2_ScheduleChange` — 2010 — 72 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `opCode` | int32 |
| 4 | 4 | `coilNo` | int32 |
| 8 | 32 | `coilId` | char[32] |
| 40 | 32 | `scheduleId` | char[32] |

### `L2L2_InCoilChange` — 2012 — 44 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `nOpCode` | int32 |
| 4 | 4 | `nCoilNo` | int32 |
| 8 | 32 | `sCoilId` | char[32] |
| 40 | 4 | `sStatusChange` | int32 (nonostante il prefisso `s`) |

### `L2_OfflineLineStatusRequest` — 2016 — 0 byte
Body vuoto.

### `L2L2_TransportRequest` — 2531 — 140 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `opCode` | int32 |
| 4 | 4 | `coilNo` | int32 |
| 8 | 32 | `coilId` | char[32] |
| 40 | 32 | `source` | char[32] |
| 72 | 32 | `destination` | char[32] |
| 104 | 32 | `reason` | char[32] |
| 136 | 4 | `transportType` | int32 (orientamento, tipo cesta) |

### `L2L2_StpDelayChange` — 8015 — 8 byte (inviato e ricevuto)
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `stpCounter` | int32 | contatore fermata |
| 4 | 4 | `stpType` | int32 | 1 = inizio, 2 = fine, 3 = fermata breve cancellata, 4 = riattivata l'ultima |

### `L2L2_UpdShift` — 8197 — 4 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `evnCounter` | int32 |

### `L2L2_PurgeRequest` — 8160 — 68 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 32 | `purgeId` | char[32] |
| 32 | 32 | `controlId` | char[32] |
| 64 | 4 | `action` | int32 |

### `L2L2_SetEvnCommand` — codici 12 / 17 — 28 byte
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `cmdCode` | int32 | uguale al codice evento (12 = set log level, 17 = daemon notice) |
| 4 | 4 | `cmdIntParam` | int32 | es. livello di log |
| 8 | 20 | `cmdTextParam` | char[20] | es. `"DAE_RELOAD_PROCESS"`; troncata a 20, può mancare il terminatore |

### Codice 8123 — report Q3I
Body = byte della stringa SQL nella codepage corrente, **lunghezza = numero di caratteri**, nessun terminatore. Target `DA$SENTRYQ3IREPORT`.

## 3. Messaggi L2 → PWS

### `L2L2_IdentifData` — 2152 — 4 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `coilNo` | int32 |

### `L2L2_OfflineSetupData` — 2904 — 8 byte
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `pwsCounter` | int32 | eco di `nPwsCounter` della richiesta (correlazione possibile) |
| 4 | 4 | `resultCode` | int32 | 0 = errore, 1 = successo |

### `L2L2_ProdCoilData` — 2014 — 4 byte (non gestito dal listener)
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `outCoilCnt` | int32 |

### `L2L2_SampleToPWS` — 2502 — 40 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `nInCoilNo` | int32 |
| 4 | 32 | `sInCoilId` | char[32] |
| 36 | 4 | `nSamplePos` | int32 |

### `L2PWS_PopupMsg` — 8999 — 628 byte
| Off | Size | Campo | Tipo | Note |
|---:|---:|---|---|---|
| 0 | 4 | `level` | int32 | 1 info, 2 warning, 3 errore |
| 4 | 4 | `timeout` | int32 | secondi di visualizzazione |
| 8 | 50 | `areaId` | char[50] | vuoto = tutte le aree |
| 58 | 50 | `stationId` | char[50] | vuoto = tutte le stazioni |
| 108 | 250 | `msgText` | char[250] | chiave di traduzione con `{0}`…`{4}` |
| 358 | 5 × 54 | `msgParams[5]` | `MsgParameter` | |

`MsgParameter` — 54 byte (blocco fisso; il valore occupa la parte iniziale dei 50 byte):
| Off | Size | Campo | Note |
|---:|---:|---|---|
| 0 | 4 | `dataType` | int32: `-4` double, `-3` float, `-2` int32, `-1` int16, `0` non usato, `1..50` = stringa di `dataType` caratteri |
| 4 | 50 | valore | double (8 B) / float (4 B) / int32 (4 B) / int16 (2 B) / char[dataType]; il resto è riempitivo |

### `L2L2_RollChangeAck` — 2311 — 12 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `StandNo` | int32 |
| 4 | 4 | `StandType` | int32 |
| 8 | 4 | `ResultCode` | int32 |

### `L2L2_RollChangeReport` — 2313 — 4 byte
| Off | Size | Campo | Tipo |
|---:|---:|---|---|
| 0 | 4 | `StandNo` | int32 |

## 4. Altre strutture definite (non usate attivamente)

| Classe | Codice | Byte | Layout |
|---|---:|---:|---|
| `L2L2_RollChange` | 2310 | 8 | `StandNo` i32, `StandType` i32 |
| `L2L2_RollChangeWarning` | 2312 | 288 | 8 × char[32] (`sLev2RollId1..4`, `sLev1RollId1..4`) + 8 × float (`nLev2Diameter1..4`, `nLev1Diameter1..4`) |
| `L2L2_RollDataReq` | — | 36 | `sRollId` char[32], `nType` i32 (10 = work roll, 30 = backup roll) |
| `L2L2_InspectionResult` | 2030 | 4 | `nOutCoilCnt` i32 |
| `L2L2_QcsReset` | 8501 | 0 | vuoto |
| `L2L2_SampleStruct` | — | 8 | `fOffset` float, `fValue` float |
| `ChemCompData` (`BaseMessage`) | — | 224 | 56 × float (% elementi chimici, ordine di dichiarazione nel file) |
| `AnalysisData` (`BaseMessage`) | — | 368 | `AlloyCode` char[32], `AlloyId` char[32], `AlloyDescription` char[80], `ChemComp` 224 B |
| `L2L2_PlantOverview` | (2614) | — | **inaffidabile**: `ToByteArray` omette `rollChangeControl` e scrive `rollChange/trimmerMode/trimmerWidth` in ordine diverso da `FromByteArray` |

## 5. Esempio esadecimale

`L2L2_IdentifRequest { coilNo = 1234, coilId = "C001", saddleNo = 3, parentFunction = "PWS01" }` → 70 byte:

```
00: D2 04 00 00                                      coilNo = 1234
04: 43 30 30 31 00 00 … 00   (32 B)                  "C001"
24: 03 00                                            saddleNo = 3
26: 50 57 53 30 31 00 … 00   (32 B)                  "PWS01"
```
(offset in esadecimale: 0x24 = 36, 0x26 = 38)
