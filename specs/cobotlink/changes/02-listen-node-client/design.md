# Design: listen-node-client

## API
`ListenNodeClient.ConnectAsync(host, port=5890)`, `IsInScriptModeAsync()`, `SendScriptAsync(id, script) -> ScriptResult(Ok|OkWithWarnings(lines)|Rejected(lines))`, `GetQueueTagStatusAsync(tag 1..15)`, `StopAndClearBufferAsync(0|1|2)`, `ScriptExitAsync(0|1)`, events `StatusReceived`, `UserDataReceived(90..99)`.

## Rules (from the manual)
- Script ID is alphanumeric; the robot echoes it, so replies are matched by ID. A non-alphanumeric ID is rejected locally (the robot would answer CPERR 04).
- Not in script mode: robot answers CPERR F1; client surfaces `NotInScriptMode`.
- Priority commands take literal arguments only and one per packet; client enforces this.
- Replies time out (default 5 s); a timeout fails that request only.

## Safety decisions
D1 `AllowMotion=false` by default; motion-bearing scripts and priority commands throw `MotionDisabled` unless enabled. D2 every sent script is logged (ID and length, not content by default). D3 no automatic retry of motion scripts.
