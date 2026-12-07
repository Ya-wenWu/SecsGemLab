# Design: verification-and-clean-room

## Scenarios
| ID | Scenario | Expected |
|----|----------|----------|
| V-01 | Connect both clients to the simulator | connected, snapshot updates |
| V-02 | Send valid script | verdict Ok, ID echoed |
| V-03 | Send script with errors | Rejected with line numbers, nothing executed |
| V-04 | Not in script mode | `NotInScriptMode` |
| V-05 | Queue tags complete | pushed message surfaced |
| V-06 | StopAndClearBuffer with motion disabled | refused locally |
| V-07 | Write read-only item | code 05 mapped |
| V-08 | Corrupt checksum / split packets | CPERR 02 / still decoded |
| V-09 | Silent robot | timeout, connection usable |
| V-10 | Disconnect and reconnect | motion toggle reset |

## Real robot (owner, manual)
Run V-01, V-02, V-05 with motion disabled first; enable motion only for a trivial, safe, supervised script. Record the verification report.

## Clean-room check
Before release: run a similarity scan (token-level) of the repository against the public Techman repositories and review any match above a set threshold; check that identifiers, comments, docs and sample data do not match; list the manual sections used as the only protocol source.

## CI
Unit + integration tests with the existing workflows; verification report as an artifact.
