# Design: Driver definition

## Model (Core)
- `VariableDefinition { Id (uint), Name, Description, Kind (Status|Data|Constant), Format (U1,U2,U4,I4,F8,A,Bool,...), Readable, Writable }`
- `EventDefinition { Id (uint), Name, Description, Enabled, IsAlarm, Reports: ReportDefinition[] }`
- `ReportSpec { Id (uint), VariableIds: uint[] }` (named `ReportSpec` because `Gem.ReportDefinition` already exists for S2F33) - order is significant and preserved
- `CommunicationSettings { Mode (Active|Passive), Address, Port, DeviceId, LinkTestIntervalSeconds, Timeouts T3/T5/T6/T7/T8 }`
- `DriverDefinition { Name, Version, Communication, Variables, Events }`

## JSON format (sample)
```json
{
  "name": "Etch-01",
  "version": "1.0.0",
  "communication": { "mode": "Active", "address": "127.0.0.1", "port": 5000, "deviceId": 0, "linkTestIntervalSeconds": 60 },
  "variables": [ { "id": 2011, "name": "Status", "kind": "Status", "format": "U1", "readable": true, "writable": false,
                   "description": "Current process status" } ],
  "events": [ { "id": 1000, "name": "StatusChanged", "enabled": true, "isAlarm": false,
                "reports": [ { "id": 2, "variableIds": [2011] } ] } ]
}
```

## Decisions
- **D1 JSON, not XML.** Reviewable in Git, native `System.Text.Json`; the vendor's XML format is not reproduced.
- **D2 Validation is a pure function** returning errors with JSON paths so the UI can show them inline.
- **D3 Report order is preserved** because S6F11 values are positional; a mismatch silently corrupts data.
- **D4 Immutable records**; edits create a new instance (simplifies UI state and tests).

## Validation rules
Unique IDs per kind; every `variableIds` entry exists; report IDs unique across all events (one report linked to two events is out of scope); port 1-65535; `writable` only for Constant/Data kinds; format is a supported SECS-II format; timeouts positive.

## Risks
Real equipment may reuse a RPTID across events; deferred and documented as a limitation.
