# Change 05: server-and-blazor-ui

## Why
A .NET UI is wanted. Browsers cannot open TCP, so the server connects to the robot and the Blazor UI talks to the server.

## What changes
- ASP.NET Core 8 server hosting both clients (target: simulator or real robot by address), REST + SignalR.
- Blazor WebAssembly UI: connection page, live state, script console, tag monitor, message log.
