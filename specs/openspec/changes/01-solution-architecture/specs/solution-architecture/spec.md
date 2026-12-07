# Capability: solution-architecture

## ADDED Requirements

### Requirement: Layered projects
The solution SHALL separate pure domain logic, HSMS integration, simulator, server, UI and DTO contracts into distinct projects with the dependency direction defined in design.md.

#### Scenario: Domain has no I/O dependencies
- WHEN `SecsGemLab.Core` is built
- THEN it SHALL reference no Secs4Net, ASP.NET Core or Blazor package

#### Scenario: UI has no TCP dependency
- WHEN `SecsGemLab.Web` is built
- THEN it SHALL NOT reference `SecsGemLab.Hsms` or Secs4Net

### Requirement: .NET 8 baseline
All projects SHALL target `net8.0` and SHALL NOT require a newer runtime.

#### Scenario: Build on the pinned SDK
- WHEN CI runs `dotnet build -warnaserror` with a .NET 8 SDK
- THEN the build SHALL succeed with zero warnings

### Requirement: Behaviour-preserving restructure
Moving existing code SHALL NOT change observable behaviour.

#### Scenario: Existing tests
- WHEN the pre-existing unit and HSMS connection tests run after the move
- THEN all of them SHALL pass without assertion changes (namespace changes only)

### Requirement: Demo mode
The UI SHALL be able to run without a server using an in-browser demo backend, clearly labelled as simulated.

#### Scenario: GitHub Pages
- WHEN the Pages build is opened
- THEN the UI SHALL show a "Demo mode: no real HSMS connection" banner and work against the demo backend
