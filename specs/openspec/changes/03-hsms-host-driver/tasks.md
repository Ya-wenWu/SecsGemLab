# Tasks: HSMS host driver
- [ ] 3.1 Message builders/parsers: S1F13/14 (with COMMACK), S1F17/18, S2F33/34, S2F35/36, S2F37/38, S6F11/12, with unit tests and SML snapshots
- [ ] 3.2 `HostDriver` state machine and setup sequence
- [ ] 3.3 S6F11 handling with definition-driven parsing and strict validation
- [ ] 3.4 Reconnect with exponential backoff and jitter; `StopAsync` cancels cleanly
- [ ] 3.5 `MessageTraced` / `StateChanged` / `EventReceived` events
- [ ] 3.6 Update existing handshake tests for COMMACK
- [ ] 3.7 Integration test against the simulator from change 04
