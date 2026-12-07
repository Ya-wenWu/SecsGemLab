# OpenSpec: .NET SECS/GEM Host, Simulator and UI

**Status: APPROVED by the owner on 2026-12-07 (all items). Implementation proceeds one change at a time; change 01 is in progress.**

## Purpose

Specify how SecsGemLab will deliver, on .NET 8+:

1. A **host-side SECS/GEM driver** that connects to equipment over HSMS, configures event reporting and receives equipment events.
2. A **status-to-state controller** that maps equipment status values to SEMI E10 states.
3. An **equipment simulator** so everything can be verified without real equipment.
4. A **.NET-ecosystem UI (Blazor)** to operate and observe the above.
5. A **simulation and verification** strategy that runs in CI.

**Real connection first:** the host driver is a real HSMS TCP client running inside the .NET backend. Everything is verified over real TCP; only the target address differs (our simulator on loopback, the vendor simulator, or real equipment).

The reference scenario comes from the supplied document *SECS/GEM Integration Tutorial 12.0.2* (Critical Manufacturing, Nov 2026), summarised in [project.md](project.md#reference-scenario).

## Layout (OpenSpec convention)

```text
specs/openspec/
  README.md            this index, approval checklist, open questions
  project.md           conventions, tech stack, reference scenario
  changes/
    NN-<change-id>/
      proposal.md      why, what changes, impact
      design.md        how, decisions, alternatives, risks
      tasks.md         ordered implementation checklist (for after approval)
      specs/<capability>/spec.md   requirements with scenarios (ADDED/MODIFIED)
```

Each topic is one **change**. After a change is implemented and verified, its spec delta is merged into `specs/openspec/specs/<capability>/spec.md` and the change is archived (standard OpenSpec flow).

## Changes (one topic at a time, in this order)

| # | Change id | Capability | Depends on |
|---|-----------|-----------|-----------|
| 01 | [solution-architecture](changes/01-solution-architecture/proposal.md) | `solution-architecture` | none |
| 02 | [equipment-driver-definition](changes/02-equipment-driver-definition/proposal.md) | `driver-definition` | 01 |
| 03 | [hsms-host-driver](changes/03-hsms-host-driver/proposal.md) | `host-driver` | 01, 02 |
| 04 | [equipment-simulator](changes/04-equipment-simulator/proposal.md) | `equipment-simulator` | 01, 02 |
| 05 | [e10-state-controller](changes/05-e10-state-controller/proposal.md) | `state-controller` | 02, 03 |
| 06 | [backend-api-realtime](changes/06-backend-api-realtime/proposal.md) | `backend-api` | 03, 04, 05 |
| 07 | [blazor-ui](changes/07-blazor-ui/proposal.md) | `operator-ui` | 06 |
| 08 | [simulation-verification](changes/08-simulation-verification/proposal.md) | `simulation-verification` | 03-07 |

Implementation proceeds **one change at a time**: implement, verify in CI, report, then wait for the go-ahead for the next one.

## Approval checklist

Please reply per item (or "approve all"):

- [x] 01 architecture and project layout
- [x] 02 driver definition model and JSON format
- [x] 03 host driver behaviour and message sequence
- [x] 04 simulator behaviour
- [x] 05 E10 mapping rules
- [x] 06 backend API and realtime channel
- [x] 07 UI scope and component library
- [x] 08 verification strategy

## Open questions (my recommendation first)

| # | Question | Recommendation | Why |
|---|----------|---------------|-----|
| Q1 | UI hosting model | **Blazor WebAssembly client + ASP.NET Core 8 backend** | Browsers cannot open raw TCP; HSMS must live on a server. WASM keeps the existing project and GitHub Pages demo mode. |
| Q2 | UI component library | **Microsoft Fluent UI Blazor** (alternative: MudBlazor) | First-party look, accessible, active. Pure .NET, no JS framework. |
| Q3 | Real-time channel | **SignalR** | Native .NET, strongly typed hub clients, automatic reconnect. |
| Q4 | Persistence for definitions | **JSON files on disk** (SQLite deferred) | Simple, reviewable in Git, enough for a lab. |
| Q5 | Mapping outcome for unknown status values | **Reject and raise a warning**, no state change | Safer than the tutorial's apparent default; configurable per mapping. |
| Q6 | Existing Console project | **Keep as a thin CLI runner**; move reusable code into libraries | Avoids duplicating code; tests keep working via moved namespaces. |
| Q7 | Verification target | **Real HSMS/TCP connection is the primary acceptance**: the host driver connects to the tutorial's equipment settings (passive, 127.0.0.1:5000, SVID 2011, CEID 1000, RPTID 2) using the same real protocol flow. Our simulator is a real HSMS endpoint (loopback TCP, not mocked data) used where no physical equipment or vendor tool is reachable (CI, this sandbox). The vendor's Windows Generic Equipment Simulator and real tools are verified by the owner on a machine that can reach them. | Same code path for all targets; only the address changes. |

## Existing gaps this work will touch (found while reading the code)

- `S1F14` reply is currently `L[MDLN, SOFTREV]`; SEMI E5 defines it as `L[COMMACK, L[MDLN, SOFTREV]]`. The tutorial's log shows `COMMACK 0x00`. Change 03 fixes this and updates tests.
- The Blazor `HsmsSimulationService` only fakes message logs and is not connected to HSMS. Change 06/07 replaces it with the real backend (the fake stays as an explicit "demo mode" for GitHub Pages).
- GEM business logic classes exist but are not wired to messages. Changes 03-05 wire only what the reference scenario needs; the rest stays on the roadmap.
