# Host + Equipment Lab

## Goal

Build a two-role SECS/GEM learning and integration environment in which the same repository can run either side of an HSMS connection:

- **Host (active)**: initiates the TCP connection, selects the HSMS session, sends primary SECS messages, and consumes equipment-originated primary messages.
- **Equipment (passive)**: listens for the active connection, participates in HSMS selection, responds to supported host requests, and can also originate primary messages.

The roles are complementary runtime configurations, not two different protocol implementations.

## Current verified baseline

The repository already contains a Secs4Net-based HSMS implementation in `src/SecsGemLab.Console`:

- `HsmsConnection` is used by both active and passive `SecsGemOptions` configurations.
- `tests/SecsGemLab.Tests/HsmsConnectionTests.cs` starts an active Host and passive Equipment on a loopback TCP port and waits for both connections to reach `ConnectionState.Selected`.
- `HostSession` sends S1F13 and parses the S1F14 reply.
- `EquipmentResponder` consumes primary messages and replies to S1F13.
- Existing GEM domain logic and unit tests cover communication/control state, alarms, equipment constants, reports, recipes, trace, spooling, and job/material state models.

The WebAssembly dashboard is **not connected to that HSMS implementation**. Its `HsmsSimulationService` changes local state and creates illustrative message-log entries. It is a UI simulation only.

The Console `Program.cs` is still a template and does not yet expose Host/Equipment runtime modes.

## Runtime architecture

```text
                 SecsGemLab
                     |
          +----------+----------+
          |                     |
      Host mode            Equipment mode
      Active HSMS          Passive HSMS
          |                     |
          +------ TCP / HSMS ---+
                     |
               Secs4Net
                     |
          SECS message dispatch
                     |
             GEM application
                     |
       Equipment domain services
```

Keep protocol transport, SECS message handling, GEM state/business logic, and UI concerns separate. Do not duplicate HSMS framing or session state already provided by Secs4Net.

## Delivery plan

### Phase 1 — Bidirectional transport proof

- [x] Verify Host active + Equipment passive reach HSMS Selected over loopback TCP.
- [x] Verify Host sends S1F13 and receives the Equipment's S1F14 response.
- [x] Verify Equipment-originated primary messages can be delivered to the Host (new integration test).
- [ ] Verify both roles can send and receive concurrently under a bounded test timeout.
- [ ] Add explicit assertions for cancellation and clean shutdown.

### Phase 2 — Console role runner

Replace the template Console entry point with explicit configuration for:
- `host`: active mode, remote Equipment IP/port, Device ID.
- `equipment`: passive mode, bind IP/port, Device ID, MDLN, SOFTREV.

Requirements:
- Validate configuration before opening sockets.
- Print role, endpoint, Device ID, HSMS state, and message direction.
- Support Ctrl+C cancellation and deterministic disposal.
- Never silently label TCP-connected as SECS/GEM communicating; expose HSMS Selected and GEM communication state separately.
- Keep secrets and production network details out of committed sample configuration.

### Phase 3 — Message handling

- Add a dispatcher/handler registration pattern around `SecsGem.GetPrimaryMessageAsync`.
- Implement and test a small first vertical slice: S1F1/S1F2 and S1F13/S1F14.
- Validate message stream/function, W-bit expectations, item shape, and Device ID.
- Keep S1F14 layout aligned with the applicable SEMI E5 revision and document any deliberate lab-only simplification.
- Add S2F41/S2F42 only after command validation, online/remote state checks, and audit logging exist.

### Phase 4 — Web dashboard integration

The current dashboard is a browser-side WebAssembly app. It cannot safely own a raw TCP HSMS connection to factory equipment.

Introduce a server-side ASP.NET Core service/API as the boundary:
- Browser dashboard -> authenticated application API -> HSMS service -> Equipment.
- Keep the WebAssembly dashboard as a presentation client.
- Expose connection state, message history, alarms, and approved commands through the API.
- Do not expose arbitrary raw SECS message sending to unauthenticated clients.
- The in-browser simulation remains available as a clearly labeled demo mode.

### Phase 5 — Reliability and security

- Exercise T3/T5/T6/T7/T8 behavior against real connection lifecycles.
- Add reconnect policy, bounded message queues, backpressure, and concurrency tests.
- Add message-size and nesting-depth limits, connection allow-list/limits, structured audit logs, and threat model.
- Evaluate TLS support against the actual Secs4Net transport extension points before claiming mutual TLS support.
- Run CI and integration tests on every change.

## Acceptance criteria

A release candidate for the lab must demonstrate:

1. Host mode connects to Equipment mode using a configurable endpoint.
2. HSMS reaches Selected before SECS message exchange is enabled.
3. S1F13/S1F14 completes and equipment identity is displayed.
4. Both roles can originate primary messages and consume incoming primary messages.
5. Cancellation closes both sides without orphaned tasks or sockets.
6. Unit and loopback integration tests pass in CI.
7. The dashboard clearly distinguishes simulated mode from a real server-backed HSMS session.

## Scope and safety

This is a learning and interoperability lab, not a certified GEM implementation or a production-ready equipment controller. Test against loopback or an explicitly authorized simulator first. Do not connect experimental code to production equipment or issue remote-control commands without site authorization, a reviewed command allow-list, and a tested recovery procedure.
