# Design: Solution architecture

## Projects

```text
src/
  SecsGemLab.Core        domain: driver definition, E10 states, mapping, GEM state machines (no I/O)
  SecsGemLab.Contracts   DTOs and SignalR hub interfaces only (no dependencies)
  SecsGemLab.Hsms        Secs4Net adapter: HostDriver, EquipmentEndpoint, message builders/parsers
  SecsGemLab.Simulator   scripted equipment (uses Hsms), scenario engine
  SecsGemLab.Server      ASP.NET Core 8: minimal API, SignalR hub, hosts driver + simulator
  SecsGemLab.Web         Blazor WASM client (Fluent UI Blazor)
  SecsGemLab.Console     CLI runner: `host`, `equipment`, `scenario` commands
tests/
  SecsGemLab.Tests              unit tests (existing + new)
  SecsGemLab.IntegrationTests   real TCP host<->simulator, API, SignalR
```

## Dependency rules
`Core` depends on nothing. `Hsms` -> `Core`. `Simulator` -> `Core`, `Hsms`. `Server` -> `Core`, `Hsms`, `Simulator`, `Contracts`. `Web` -> `Contracts` only (WASM cannot use TCP). `Console` -> `Core`, `Hsms`, `Simulator`.

## Decisions
- **D1 Browser cannot do TCP.** Blazor WASM runs in the browser sandbox; HSMS is raw TCP. All SECS traffic therefore lives in `Server`.
- **D2 Move, do not rewrite.** Namespaces change from `SecsGemLab.Gem`/`SecsGemLab.Handshake` to `SecsGemLab.Core.*`/`SecsGemLab.Hsms.*`; `InternalsVisibleTo` keeps tests working.
- **D3 Analyzer posture unchanged.** Same `Directory.Build.props`. Existing types stay `internal` and are shared with sibling assemblies through `InternalsVisibleTo`; types become `public` only when a later change defines a real cross-assembly API (for example `IHostDriver`). This avoids a large public-API analyzer surface (CA1002, CA1062, ...) in a pure restructure.
- **D4 GitHub Pages stays as demo mode.** The WASM app runs with a `DemoBackend` implementing the same client interface (today's fake), so Pages works without a server.

## Alternatives considered
- *Blazor Web App with interactive server rendering*: simpler (no API/SignalR) but drops the static Pages demo and ties UI sessions to server circuits. Rejected for Q1 unless the owner prefers it.
- *Single project*: fastest, but blocks reuse and testing. Rejected.

## Risks
- Namespace move touches many files: one mechanical commit, run all tests.
