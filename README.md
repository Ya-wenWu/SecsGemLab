# SecsGemLab

A .NET learning lab for SECS/GEM and HSMS concepts, with a console-based protocol experiment and a separate browser UI prototype.

> **Project maturity:** This is an educational project in active development. The browser UI currently uses an in-memory simulation service; it is not connected to a live HSMS transport or production equipment.

## What this project explores

- **SECS/GEM fundamentals** — message structure, streams/functions, equipment communication concepts.
- **HSMS** — communication establishment concepts, beginning with the S1F13/S1F14 handshake.
- **C# / .NET implementation** — .NET 8, nullable reference types, testable protocol-oriented components.
- **Web UI prototyping** — a Blazor WebAssembly interface for visualizing equipment status and message flow.
- **Engineering practices** — xUnit tests, CI, CodeQL, security review, and written requirements/design/task specifications.

## Current implementation boundaries

| Area | Current state |
|---|---|
| Console protocol experiment | Uses Secs4Net; early implementation and experiments |
| S1F13/S1F14 | Initial communication-establishment work; see code and tests for exact coverage |
| Blazor WebAssembly UI | UI prototype backed by an in-memory HsmsSimulationService |
| Live equipment connection | Not implemented / not claimed |
| Production readiness | Not production-ready |

The UI's Connect/Disconnect and message actions simulate state transitions locally. They do not open a TCP/HSMS connection, communicate with real equipment, or prove conformance to the SEMI standards.

## Technology stack

| Component | Technology |
|---|---|
| Language | C# 12 |
| Runtime | .NET 8 |
| SECS/HSMS library | [Secs4Net](https://github.com/anonymous19840113/Secs4Net) 3.0.1 |
| Web UI | Blazor WebAssembly |
| Testing | xUnit, NSubstitute |
| CI / code analysis | GitHub Actions, CodeQL |
| License | MIT |

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)

## Build and test

From the repository root:

```bash
dotnet restore
dotnet build
dotnet test
```

Run the console experiment:

```bash
dotnet run --project src/SecsGemLab.Console
```

Run the Blazor WebAssembly UI prototype:

```bash
dotnet run --project src/SecsGemLab.Web
```

The UI is a local simulation and should be treated as a visualization prototype.

## Repository structure

```text
SecsGemLab/
├── src/
│   ├── SecsGemLab.Core/         # Domain logic, no I/O (GEM state machines, algorithms)
│   ├── SecsGemLab.Hsms/         # Secs4Net integration (handshake, S9 messages)
│   ├── SecsGemLab.Simulator/    # Equipment simulator (planned, OpenSpec change 04)
│   ├── SecsGemLab.Contracts/    # DTOs shared by server and UI (planned)
│   ├── SecsGemLab.Server/       # ASP.NET Core 8 host: API + SignalR (placeholder, change 06)
│   ├── SecsGemLab.Web/          # Blazor WebAssembly UI
│   └── SecsGemLab.Console/      # Thin CLI runner
├── tests/
│   ├── SecsGemLab.Tests/            # xUnit unit tests
│   └── SecsGemLab.IntegrationTests/ # End-to-end tests (grows with change 08)
├── specs/
│   ├── openspec/                # Approved OpenSpec changes 01-08 (.NET host, simulator, UI)
│   ├── first-test/
│   └── secsgem-roadmap/         # Requirements, design, implementation tasks
├── .github/workflows/           # CI, CodeQL, Pages, release, AI review
├── summary-secsgem.md            # SECS/GEM learning notes
├── summary-iec62443.md           # Industrial security learning notes
├── summary-isa95.md              # ISA-95 learning notes
└── summary-oee.md                # OEE learning notes
```

## Development roadmap

The roadmap is tracked as implementation tasks rather than presented as completed functionality.

1. **Protocol foundation** — clarify communication state transitions, message headers, timers, and S9 error handling.
2. **Data collection** — status variables, equipment constants, reports, collection events, trace, and limit monitoring.
3. **Equipment operation** — remote commands, recipes, alarms, clock services, terminal services, and spooling.
4. **Material and job management** — explore E87 carrier, E40 process job, and E94 control job concepts.
5. **Industrial security** — message size/depth limits, source allow-list, audit records, authorization rules, transport security, and SBOM.

See the detailed, status-marked checklist:
- [Requirements](specs/secsgem-roadmap/requirements.md)
- [Design](specs/secsgem-roadmap/design.md)
- [Tasks and implementation status](specs/secsgem-roadmap/tasks.md)

A business-logic component marked as implemented does not necessarily mean its corresponding SECS message encoding, parsing, handler, or end-to-end behavior is complete. The task checklist calls out those boundaries explicitly.

## Learning references in this repository

- [SECS/GEM notes](summary-secsgem.md)
- [IEC 62443 notes](summary-iec62443.md)
- [ISA-95 notes](summary-isa95.md)
- [OEE notes](summary-oee.md)

## Contributing

Issues and constructive feedback are welcome. Please distinguish protocol-standard requirements from assumptions or simulation behavior when proposing changes.

## License

MIT
