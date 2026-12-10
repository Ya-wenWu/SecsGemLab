# Design: Equipment simulator

## Behaviour
- HSMS passive on a configurable port (port 0 = pick a free port; used by tests).
- Answers: `S1F13` -> `S1F14` (COMMACK 0, MDLN/SOFTREV from the definition), `S1F17` -> `S1F18` (ONLACK 0, or 2 if already on-line), `S2F33` -> `S2F34`, `S2F35` -> `S2F36`, `S2F37` -> `S2F38`.
- Keeps a real report/event registry (reuses `ReportRegistry`): it only sends S6F11 for events that were **defined, linked and enabled** by the host, exactly like real equipment.
- `SetStatus(value)` updates SVID 2011 and, if CEID 1000 is enabled, sends `S6F11` with the linked report values and waits for `S6F12`.
- Unsupported primary messages with the W-bit get the abort reply `S{n}F0`. `S9F5` is not sent yet.
- `CloseConnection` needs a way to close the link; only the in-memory link offers one, the TCP simulator does not support it.

## Control surface
```csharp
public interface IEquipmentSimulator : IAsyncDisposable {
    int Port { get; }
    SimulatorState State { get; }                  // Stopped, Listening, Selected, OnLine, Reporting
    Task StartAsync(DriverDefinition definition, CancellationToken ct);
    Task SetVariableAsync(uint variableId, SecsValue value, CancellationToken ct); // raises linked events
    void InjectFault(SimulatorFault fault);        // see below
    event EventHandler<SecsTrace> MessageTraced;
}
```

## Fault injection (`SimulatorFault`)
`DropNextReply(messageId)`, `DelayReplies(TimeSpan)`, `RejectSetup(step, code)`, `SendMalformedS6F11`, `CloseConnection`, `RefuseCommAck(code)`. These make the host driver's error paths testable.

## Scenario script (JSON)
```json
{ "name": "tutorial-all-states",
  "steps": [ { "wait": "host-running" },
             { "setVariable": { "id": 2011, "value": 6 } },
             { "delayMs": 200 },
             { "setVariable": { "id": 2011, "value": 4 } } ] }
```

## Decisions
- **D1 Same transport as the host** (Secs4Net) so tests exercise real HSMS framing and timers.
- **D2 Behaves, not scripts-only.** It enforces define -> link -> enable; a host that skips a step receives no events. This catches real bugs.
- **D3 Deterministic time**: delays go through an injectable `TimeProvider` (built into .NET 8) for fast, stable tests.
- **D4 Loopback by default**; binding to non-loopback requires an explicit setting (see change 06 security).

## Risks
Our simulator can share our own misunderstandings of the standard. Mitigation: SML snapshots reviewed against the SEMI message tables, and an optional manual run against the vendor simulator (Q7).
