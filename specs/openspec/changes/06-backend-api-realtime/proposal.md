# Change 06: Backend API and realtime channel

## Why
The browser cannot speak HSMS. A .NET 8 server must host the driver, simulator and controller, and expose them to the UI with commands (REST) and live updates (SignalR).

## What changes
- `SecsGemLab.Server` (ASP.NET Core 8) hosting the host driver, optional embedded simulator and the E10 controller as background services.
- Minimal API for definitions, driver control, simulator control and queries.
- SignalR hub streaming state changes, message traces and E10 changes.

## Impact
- New capability `backend-api`. Adds the first network-exposed surface of the project, so security defaults matter.
