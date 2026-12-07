# Conventions
- .NET 8 (`net8.0`), same analyzer posture as SecsGemLab (`AnalysisMode All`, TreatWarningsAsErrors), xUnit, CI via the existing workflows.
- English documents. RFC 2119 keywords. Every requirement has WHEN/THEN scenarios.
- Projects (planned): `CobotLink.Protocol` (codec, no I/O), `CobotLink.Client` (TCP clients), `CobotLink.Simulator`, `CobotLink.Server` (ASP.NET Core 8 + SignalR), `CobotLink.Web` (Blazor WASM), `CobotLink.Tests`.
- Dependency rule: `Protocol` depends on nothing; `Client` -> `Protocol`; `Simulator` -> `Protocol`; `Server` -> `Client`, `Simulator`; `Web` -> shared DTOs only.
- Safety: this software can move a robot. Motion and priority commands are opt-in, rate-limited and logged; default configuration is read-only.
