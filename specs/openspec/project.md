# Project Conventions

## Tech stack (target)

| Concern | Choice |
|---------|--------|
| Runtime | .NET 8 (LTS) or later; `net8.0` target, no newer API required |
| Backend | ASP.NET Core 8 minimal APIs + SignalR |
| UI | Blazor WebAssembly, Fluent UI Blazor (see Q2 in README) |
| SECS/GEM | Secs4Net 3.0.1 (HSMS, SECS-II) |
| Tests | xUnit, NSubstitute, real loopback TCP for integration tests |
| Quality | `AnalysisMode All`, TreatWarningsAsErrors, Roslynator, `.editorconfig`, CodeQL |
| CI | existing `.github/workflows` (gitleaks, audit, format, build, test + coverage) |

## Requirement language

RFC 2119: **SHALL**, **SHALL NOT**, **SHOULD**, **MAY**. Every requirement has at least one `#### Scenario:` written as WHEN / THEN.

## Documentation language

English only (project owner's instruction).

## Reference scenario

From *SECS/GEM Integration Tutorial 12.0.2*. This is the acceptance scenario for the whole programme.

**Connection:** host is HSMS **active**, equipment is **passive**, address `127.0.0.1:5000`, device ID `0`, link test interval 60 s.

**Equipment interface definition**

| Item | Value |
|------|-------|
| SVID 2011 | name `Status`, type SV, format `U1`, read-only, "current process status" |
| CEID 1000 | name `StatusChanged`, enabled, not an alarm |
| RPTID 2 | linked to CEID 1000, contains SVID 2011 (order matters) |

**Lifecycle seen in the tutorial log**

1. TCP connect, HSMS Select
2. `S1F13` Establish Communications Request -> `S1F14` with `COMMACK 0`
3. `S1F17` Request ON-LINE -> `S1F18` with `ONLACK 0`
4. `S2F33` Define Report (delete all, then define RPTID 2 = [SVID 2011]) -> `S2F34` `DRACK 0`
5. `S2F35` Link Event Report (CEID 1000 -> RPTID 2) -> `S2F36` `LRACK 0`
6. `S2F37` Enable Event Report (CEID 1000) -> `S2F38` `ERACK 0`
7. Equipment sends `S6F11` `L[DATAID, CEID 1000, L[ L[RPTID 2, L[U1 status] ] ] ]`; host replies `S6F12` `ACKC6 0`

**Status to SEMI E10 mapping**

| Status (SVID 2011) | E10 state |
|---|---|
| 1 | Nonscheduled |
| 2 | Unscheduled Down |
| 3 | Scheduled Down |
| 4 | Engineering |
| 5 | Standby |
| 6 | Productive |

The tutorial's simulator has six buttons that each emit CEID 1000 with the matching SVID 2011 value.

**Not in scope of the tutorial (and of this programme's first iteration):** remote commands, recipes, alarms, trace data, the MES entity model itself. The state controller publishes the mapped E10 state; it does not implement an MES.

## Safety and legal notes

- The tutorial is copyrighted by Critical Manufacturing. We implement the **public SEMI/SECS behaviour it illustrates**, not its product, UI or file formats (for example its `SecsGemTutorial.xml` is not reproduced).
- This is a learning lab, not assessed against IEC 62443 or SEMI E187; do not describe it as compliant. Network exposure rules are in change 06.
