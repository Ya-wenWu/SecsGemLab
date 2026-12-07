# Change 07: Blazor UI

## Why
Operators and developers need to see connection state, the SECS message log, equipment events and the E10 state, and to drive the simulator, all with a .NET-ecosystem UI.

## What changes
- Replace the template pages (Counter, Weather) and the fake `HsmsSimulationService` with pages backed by the real API/SignalR (and a demo backend for GitHub Pages).
- Use Microsoft Fluent UI Blazor components (Q2).

## Impact
- New capability `operator-ui`. Pages deployment shows demo mode.
