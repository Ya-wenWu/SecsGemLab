# Design: Backend API and realtime

## REST (all under `/api/v1`, JSON)
| Method | Path | Purpose |
|---|---|---|
| GET | `/definitions` | list definitions |
| GET/PUT | `/definitions/{name}` | read / validate+save (returns validation issues) |
| POST | `/driver/start` `/driver/stop` | start/stop host driver with a definition name |
| GET | `/driver` | state, last setup result, counters |
| POST | `/simulator/start` `/simulator/stop` | embedded simulator lifecycle |
| POST | `/simulator/variables/{id}` | body `{ "value": 4 }`, raises linked events |
| POST | `/simulator/faults` | arm a fault (disabled unless `Simulator:AllowFaults=true`) |
| GET | `/e10` | current state, history, durations |
| GET | `/health` | liveness + driver state |

Errors use RFC 7807 problem details.

## SignalR hub `/hubs/live`
Server-to-client: `DriverStateChanged`, `MessageTraced`, `EquipmentEventReceived`, `E10StateChanged`, `Warning`. Strongly typed (`ILiveClient` in `Contracts`). New clients first receive a snapshot (state, last 200 traces, current E10) then deltas. Trace buffer is a bounded ring (default 1000).

## Security defaults (aligned with the IEC 62443 notes; not a compliance claim)
- Kestrel binds **loopback only** by default; non-loopback requires `Server:AllowRemote=true` and an API key.
- Simulator/HSMS port binds to loopback unless configured.
- CORS: only the configured UI origin.
- Input limits: request body 64 KiB, definition 1 MiB, rate limit on mutating routes.
- Every mutating call is logged with caller and result (no payload dumps).
- No secrets in the repo; API key via environment variable.

## Decisions
- **D1 Background services** (`IHostedService`) own the driver/simulator; REST only sends commands. Keeps lifetimes and shutdown correct.
- **D2 DTOs in `Contracts`**, shared with the UI; domain types never cross the wire.
- **D3 One driver instance** in this iteration (one equipment). Multi-equipment is a documented extension (registry keyed by name).
- **D4 OpenAPI** via `Microsoft.AspNetCore.OpenApi`/Swagger UI in Development only.

## Alternatives
gRPC (rejected: poorer browser story), raw WebSockets (rejected: SignalR gives reconnect and typed hubs).

## Risks
Exposing fault injection and simulator control on a network is dangerous; hence the explicit flags above.
