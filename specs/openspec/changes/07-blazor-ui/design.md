# Design: Blazor UI

## Pages
| Page | Content |
|---|---|
| Dashboard | driver state badge, communication state, current E10 state with colour, time in state, last event, counters |
| Message log | live S/F table (time, direction, S, F, W, system bytes), SML detail pane, filter by stream/function/direction, pause, clear, export JSON |
| Events | received events with decoded variables (e.g. CEID 1000, Status = 4) |
| E10 timeline | history strip and per-state duration bars (OEE inputs) |
| Definition editor | edit variables/events/reports, inline validation issues, import/export JSON |
| Simulator | start/stop, six status buttons (Nonscheduled ... Productive, as in the tutorial), fault injection panel (only when enabled), scenario runner |
| Settings | server URL, API key (kept in memory, not persisted), demo mode switch |

## Structure
- `IBackendClient` (REST) and `ILiveFeed` (SignalR) abstractions; implementations `HttpBackendClient`/`SignalRLiveFeed` and `DemoBackend` for Pages.
- State in a scoped `AppState` service raising change notifications; components stay thin.
- E10 colours follow the tutorial (green Productive, yellow Standby, blue Engineering, salmon ScheduledDown, red UnscheduledDown, grey Nonscheduled) and always carry a text label (not colour alone).

## Quality requirements
Accessible (keyboard, labels, contrast), responsive down to 360 px, no unhandled exceptions shown to users (error boundary), reconnect banner when SignalR drops, virtualised log list for performance.

## Decisions
- **D1 Fluent UI Blazor** over MudBlazor/Radzen: Microsoft first-party design language, accessibility focus. Q2 lets the owner switch.
- **D2 Bootstrap removed** from the app to avoid two design systems.
- **D3 bUnit** for component tests; Playwright smoke test against a running server in CI (optional job).
- **D4 No JavaScript framework code**; JS interop only where Blazor needs it (download file).

## Risks
Large logs: virtualisation and the server-side bounded buffer. API key in browser memory: acceptable for a lab, documented.
