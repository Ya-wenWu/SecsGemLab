# Change 01: Solution architecture

## Why
The repo has a Console project holding all logic and a Blazor WASM project that only fakes HSMS traffic. To host a real driver, a simulator and a UI, the code needs clear layers, and the browser needs a server to reach TCP.

## What changes
- Introduce class libraries for domain, host driver and simulator; an ASP.NET Core 8 server; keep Blazor WASM as the UI; keep Console as a CLI runner.
- Move existing reusable code (`Gem/*`, `Handshake/*`) into the libraries (move, not rewrite).
- No behaviour change in this change; only structure, namespaces and project references.

## Impact
- Affected capability: `solution-architecture` (new).
- Existing 147 tests must keep passing after the move.
- CI workflows continue to work (solution-level commands).
