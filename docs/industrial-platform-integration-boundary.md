# Industrial Connectivity Platform Integration Boundary

> Status: Proposed architecture decision, not implemented functionality.
> Scope: Define how SecsGemLab relates to the future `industrial-connectivity-platform` repository.

## 1. Decision

Keep `SecsGemLab` as an independent SECS/GEM protocol research and conformance-oriented laboratory. Build the broader OT/IT application as a separate repository named `industrial-connectivity-platform`.

Do not turn this repository into the whole industrial platform, and do not copy the current Blazor simulation UI into the platform as if it were a live equipment client.

The platform will initially use a Modular Monolith. It will consume protocol capabilities through an adapter boundary. Microservices, Kafka, Redis, MQTT, and Kubernetes are not prerequisites for the first vertical slice.

## 2. What SecsGemLab currently provides

Based on the current source and roadmap:

- A .NET 8 solution containing a console experiment, a Blazor WebAssembly UI prototype, and xUnit tests.
- Secs4Net 3.0.1 is referenced by the console experiment and tests.
- Initial S1F13/S1F14 handshake work exists.
- GEM business-rule components include communication and control state machines, HSMS timeout definitions, equipment-constant storage, report registry, trace, limit-monitoring, recipe, alarm, spooling, and job/material-related state models at varying levels of completion.
- The task checklist distinguishes implemented/tested business logic from SECS message builders, parsers, handlers, and end-to-end transport behavior that are not yet wired.
- The Blazor UI uses an in-memory simulation service. Its Connect/Disconnect actions do not establish a live HSMS connection.

These are useful foundations, but they do not establish production equipment connectivity or complete SEMI conformance.

## 3. Reuse boundary

| Existing SecsGemLab capability | Platform use | Required work before integration |
|---|---|---|
| Secs4Net integration experiments | Protocol adapter implementation reference | Verify actual API behavior and supported transport lifecycle |
| S1F13/S1F14 handshake | Initial communication-establishment flow | Complete message handling and integration tests |
| CommunicationStateMachine | GEM communication state logic | Review visibility, public contract, transition invariants |
| ControlStateMachine | GEM control state logic | Review and expose a stable application-facing contract |
| HsmsTimeouts | HSMS configuration model | Validate timer behavior against E37 and test real transport behavior |
| EquipmentConstantStore | Equipment constant capability | Add protocol message wiring and persistence policy |
| ReportRegistry | Event/report configuration | Wire S2F33/35/37 and S6F11/F12 flows |
| Blazor in-memory simulation | UI design reference only | Do not treat as a protocol simulator |

Do not reference the SecsGemLab console executable project from the platform. Extract only stable, tested protocol abstractions or create a dedicated adapter implementation in the platform.

Initially, the platform may reference Secs4Net directly inside `Protocol.SecsGem`. Keep Secs4Net types out of Equipment Domain and application-facing contracts.

## 4. Target platform repository

Proposed repository: `Ya-wenWu/industrial-connectivity-platform`

Target structure:

```text
industrial-connectivity-platform/
├── IndustrialConnectivityPlatform.sln
├── global.json
├── Directory.Build.props
├── Directory.Packages.props
├── src/
│   ├── Hosts/
│   │   └── Industrial.Host/
│   ├── BuildingBlocks/
│   │   ├── BuildingBlocks.Abstractions/
│   │   └── BuildingBlocks.Domain/
│   ├── Modules/
│   │   ├── Equipment/
│   │   │   ├── Equipment.Domain/
│   │   │   ├── Equipment.Application/
│   │   │   └── Equipment.Infrastructure/
│   │   └── Connectivity/
│   │       ├── Connectivity.Domain/
│   │       ├── Connectivity.Application/
│   │       └── Connectivity.Infrastructure/
│   ├── Adapters/
│   │   └── Protocol.SecsGem/
│   └── Presentation/
│       └── Industrial.Api/
├── simulator/
│   └── Equipment.Simulator/
├── tests/
│   ├── UnitTests/
│   ├── IntegrationTests/
│   └── ArchitectureTests/
└── docs/
    ├── architecture/
    ├── adr/
    └── protocols/
```

The target framework is .NET 10 LTS. Pin the installed SDK in `global.json` and centralize NuGet versions in `Directory.Packages.props`. Select package versions only after verifying compatibility with .NET 10; do not assume that the current Secs4Net version or existing project package versions are automatically compatible.

## 5. Dependency rules

- Domain projects have no dependency on EF Core, ASP.NET Core, Secs4Net, or transport implementations.
- Application projects depend on their own Domain and application-facing abstractions.
- Infrastructure projects implement persistence and other external-service interfaces.
- `Protocol.SecsGem` implements connectivity/protocol ports; Secs4Net remains behind this adapter.
- `Industrial.Api` exposes application use cases and does not reference Infrastructure directly.
- `Industrial.Host` is the composition root and wires modules, adapters, hosted services, and persistence.
- Equipment Simulator is a separate process and communicates over the protocol boundary; it must not call host internals directly.
- Cross-module communication uses explicit application contracts or integration events, never another module's DbContext.

## 6. First vertical slice

The first demonstrable flow is deliberately narrow:

1. Register an equipment record and an HSMS endpoint.
2. Start the Industrial Host.
3. Start an independent equipment simulator.
4. Establish an HSMS session and complete the agreed communication-establishment flow.
5. Receive one supported equipment event/message.
6. Normalize it into a platform-owned event contract.
7. Persist the event and connection-session history in PostgreSQL.
8. Query equipment, connection status, and event history through REST endpoints.
9. Stop the simulator and verify disconnect detection.
10. Restart it and verify the documented reconnect policy.

Do not claim this vertical slice is complete until the integration tests prove the end-to-end behavior.

## 7. Initial data ownership

The platform owns these first persistence concepts:

- Equipment: identity and business-facing equipment metadata.
- EquipmentEndpoint: protocol, host, port, connection mode, enabled flag.
- ConnectionSession: session start/end, state transitions, termination reason.
- EquipmentEvent: equipment identity, event code, event occurrence time, receive time, normalized payload, source.

Keep three state dimensions separate:

- TCP/HSMS transport state.
- GEM communication/control state.
- Business-facing equipment operational state.

A connected HSMS session does not imply GEM Online Remote or production Running.

## 8. First implementation sequence

1. Create the new platform repository and establish .NET 10 SDK/package governance.
2. Add architecture tests and module dependency rules.
3. Implement Equipment and Connectivity contracts and domain models.
4. Add PostgreSQL persistence and migrations.
5. Implement an independent HSMS equipment simulator.
6. Implement the Secs4Net adapter behind platform-owned interfaces.
7. Implement connection lifecycle, cancellation, timeouts, and bounded reconnect behavior.
8. Normalize and persist the first supported equipment event.
9. Expose REST queries for equipment, sessions, and events.
10. Add integration tests for normal flow, disconnect, reconnect, malformed input, and shutdown.

## 9. Explicit non-goals for the first milestone

- Microservices or distributed deployment.
- Kafka, Redis, MQTT, gRPC, and SignalR.
- GEM300 and E87/E90/E94.
- Production-ready IEC 62443 certification claims.
- Claims of complete SEMI conformance.
- Treating the current Blazor in-memory UI as a live equipment simulator.

## 10. Engineering acceptance criteria

- The host and simulator run as separate processes.
- No Secs4Net types leak into Equipment Domain or API contracts.
- Connection and equipment operational states are distinct.
- All long-running operations accept and honor CancellationToken.
- Connection/session transitions have unit tests.
- The end-to-end connection and event path has integration tests.
- Reconnect behavior is bounded, observable, and tested.
- README and demo instructions state exactly what is simulated and what is implemented.
