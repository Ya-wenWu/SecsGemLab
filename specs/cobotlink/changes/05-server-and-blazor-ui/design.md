# Design: server-and-blazor-ui

## Pages
Connection (address, ports, enable-motion toggle with confirmation), Live state (joints, tool pose, errors, I/O), Script console (send script, see verdict and warnings), Tag monitor (1-15), Message log (raw packets, filter, pause, export).

## Decisions
D1 Same architecture as SecsGemLab (server owns TCP; SignalR for live data). D2 Server binds to loopback by default; remote use needs an API key. D3 Motion toggle is off at start and resets on disconnect. D4 The UI always shows the target address and whether it is a simulator or an external target. D5 No JavaScript framework code. D6 UI library: Fluent UI Blazor (open question shared with SecsGemLab).
