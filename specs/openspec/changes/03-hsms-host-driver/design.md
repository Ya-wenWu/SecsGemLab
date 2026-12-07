# Design: HSMS host driver

## Lifecycle
```text
Disconnected -> Connecting -> Selected -> CommunicationsEstablished (S1F13/14)
   -> OnLine (S1F17/18) -> ConfiguringReports (S2F33, S2F35, S2F37) -> Running
```
Any failure or timer expiry returns to `Disconnected` and schedules a reconnect (1 s, 2 s, 4 s ... capped at 30 s, with jitter).

## Setup sequence (from the reference scenario)
1. `S2F33` with an empty report list (delete all), then `S2F33` defining each report: `L[DATAID, L[ L[RPTID, L[VID...]] ]]`; expect `DRACK 0`
2. `S2F35` link: `L[DATAID, L[ L[CEID, L[RPTID...]] ]]`; expect `LRACK 0`
3. `S2F37` enable: `L[CEED(bool), L[CEID...]]`; expect `ERACK 0`
A non-zero ack aborts setup and raises `SetupFailed(step, code)`; the connection stays up so the UI can show the reason.

## Receiving events
`S6F11`: `L[DATAID, CEID, L[ L[RPTID, L[V...]] ]]`. The driver looks up CEID/RPTID in the definition, maps values to variable IDs by position, and validates count and format. It replies `S6F12` `ACKC6 0` only after the event was handed to subscribers. For an unknown CEID/RPTID or malformed body it replies non-zero `ACKC6` and logs; it never crashes. The reply must occur within T3.

## Public API
```csharp
public interface IHostDriver : IAsyncDisposable {
    DriverState State { get; }
    event EventHandler<DriverStateChanged> StateChanged;
    event EventHandler<EquipmentEventReceived> EventReceived;   // CEID, timestamp, IReadOnlyDictionary<uint, SecsValue>
    event EventHandler<SecsTrace> MessageTraced;                // feeds the UI message log
    Task StartAsync(DriverDefinition definition, CancellationToken cancellationToken);
    Task StopAsync(CancellationToken cancellationToken);
}
```

## Decisions
- **D1 Secs4Net stays the transport**; no hand-rolled HSMS.
- **D2 Timers per E37** (T3, T5, T6, T7, T8) from the existing `HsmsTimeouts`.
- **D3 S1F14 fixed to E5**: `L[COMMACK(B), L[MDLN, SOFTREV]]`; host accepts COMMACK 0 only.
- **D4 Fail-closed parsing**: any shape mismatch is an error, never a guess.
- **D5 Tracing**: every sent/received message becomes a `SecsTrace` (direction, S/F, W-bit, system bytes, SML text).

## Risks
Real equipment may use different ack semantics. All codes surface in `SetupFailed`; compatibility is checked manually (Q7).
