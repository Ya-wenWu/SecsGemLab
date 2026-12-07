# Design: Simulation and verification

## Test pyramid
1. **Unit** (fast): builders/parsers, validator, mapping, state machines, SML snapshots.
2. **Integration** (real TCP, in-process): host driver <-> simulator on port 0; API with `WebApplicationFactory`; SignalR client.
3. **Scenario/E2E**: JSON scenarios run through the Console `scenario run` command or the API, asserting on observed traces and E10 history.
4. **UI**: bUnit component tests; optional Playwright smoke against a running server.

## Scenario catalogue (initial)
| ID | Scenario | Expected |
|----|----------|----------|
| SC-01 | Happy path: connect, establish, online, configure, set status 6 | Running; E10 Productive; S6F12 ACKC6 0 sent |
| SC-02 | All six statuses in order | E10 sequence matches the tutorial table |
| SC-03 | Event before enable | no S6F11 observed; no E10 change |
| SC-04 | COMMACK refusal | SetupFailed(EstablishCommunications); retry with backoff |
| SC-05 | Dropped S1F14 | T3 timeout, reconnect, success on retry |
| SC-06 | Rejected S2F33 | SetupFailed(DefineReport); S2F35 not sent |
| SC-07 | Connection closed mid-run | auto-reconnect, setup repeated, events resume |
| SC-08 | Malformed S6F11 | non-zero ACKC6; driver keeps running; E10 unchanged |
| SC-09 | Unknown status 9 | Rejected + warning; state unchanged |
| SC-10 | Late UI client | snapshot then deltas |

## Verification report
Each scenario writes a record: id, steps, observed trace (SML), assertions, pass/fail, duration. CI uploads `verification-report.json` and a Markdown summary as artifacts and posts the table in the job summary.

## Determinism
`TimeProvider` everywhere; ports from the OS; no sleeps (await conditions with timeout); each test owns its simulator. Retry-on-flaky is **not** allowed.

## Coverage and gates
Unit+integration coverage reported in CI (target >= 80% on Core/Hsms, informational first). Scenario suite must be 100% green to merge.

## Target matrix (same scenarios, different address)
| Target | Where it runs | Who verifies |
|---|---|---|
| Our simulator (real HSMS over loopback TCP) | CI and this sandbox | automatic |
| Vendor Generic Equipment Simulator (passive, 127.0.0.1:5000) | owner's Windows machine, backend run locally | owner, using the `scenario run --address` command and the verification report |
| Real equipment | owner's network | owner |

The backend must run on a machine that can reach the target. The verification report records the target address and compares the trace with the tutorial log (S1F13/14, S1F17/18, S2F33/34, S2F35/36, S2F37/38, S6F11/12).

## Decisions
- **D1 Scenarios are data** (JSON), reusable by tests, CLI and the UI simulator page.
- **D2 Assertions on wire messages**, not only on internal state, so protocol regressions are caught.
- **D4 Target-agnostic scenarios**: a scenario never contains an address; the runner takes `--address host:port`.
- **D3 CI stays within existing workflow structure** (extra job in `ci.yml`).
