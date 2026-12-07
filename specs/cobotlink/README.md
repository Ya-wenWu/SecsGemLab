# OpenSpec: CobotLink, a .NET client for Techman TM robots

**Status: PROPOSED. Awaiting approval. No source code will be written until the owner approves these documents.**

## Purpose
A clean-room .NET 8 implementation of the network interfaces a Techman TM robot (TMflow) exposes, so that .NET applications can read robot state, send scripts and control execution without ROS. The idea comes from the most-starred public Techman repository (a ROS 2 driver); this project re-implements the *behaviour* from the vendor's official protocol manual, not that repository.

## Clean-room rules (owner requirement)
1. **No code, comments, README text, file names, identifiers or author names are taken from the Techman ROS repositories.** Those repositories were not opened beyond their public front pages (summary only); no source file was read.
2. Protocol facts come only from the vendor's official reference manual ("TM Expression Editor and Listen Node Reference Manual", Omron/Techman, ports, packet shapes, error codes). Facts are restated in our own words; no manual text is copied.
3. All identifiers, tests and documents are written from scratch in this project. The product and protocol names (TM, TMflow, TMSCT, TMSVR, TMSTA, CPERR) are used only to say what we interoperate with.
4. A reviewer can check this with a similarity scan of the final tree against the public repositories before release (task in change 07).

## Layout
```text
specs/cobotlink/
  README.md  project.md
  changes/NN-<id>/{proposal.md, design.md, tasks.md, specs/<capability>/spec.md}
```
Code will later live under `CobotLink/` in this repository (owner's choice: a sub-directory for now; it can be split into its own repository).

## Changes (one at a time, in order)
| # | Change | Capability |
|---|--------|-----------|
| 01 | [packet-codec](changes/01-packet-codec/proposal.md) | `packet-codec` |
| 02 | [listen-node-client](changes/02-listen-node-client/proposal.md) | `listen-node-client` |
| 03 | [ethernet-slave-client](changes/03-ethernet-slave-client/proposal.md) | `ethernet-slave-client` |
| 04 | [robot-simulator](changes/04-robot-simulator/proposal.md) | `robot-simulator` |
| 05 | [server-and-blazor-ui](changes/05-server-and-blazor-ui/proposal.md) | `operator-ui` |
| 06 | [ros2-bridge-optional](changes/06-ros2-bridge-optional/proposal.md) (self-written rosbridge client) | `ros2-bridge` |
| 07 | [verification-and-clean-room](changes/07-verification-and-clean-room/proposal.md) | `verification` |

## Approval checklist
- [ ] 01 packet codec  - [ ] 02 listen node client  - [ ] 03 ethernet slave client  - [ ] 04 simulator
- [ ] 05 server and Blazor UI  - [ ] 06 ROS 2 bridge (decided: self-written rosbridge client)  - [ ] 07 verification

## Open questions (recommendation first)
| # | Question | Recommendation |
|---|----------|---------------|
| Q1 | ROS 2 | **Do not depend on ROS in the core.** Core is pure .NET over TCP. ROS 2 is an optional adapter (change 06), decided later. |
| Q2 | ROS 2 adapter technology | **Decided by the owner: write our own rosbridge client in .NET** (WebSocket + JSON, no ROS libraries). Native DDS and third-party bindings are out of scope. |
| Q3 | Verification without a robot | **Simulator speaks the same TCP protocol** (change 04); real robot tests are run by the owner on their network. |
| Q4 | UI | **Blazor + ASP.NET Core 8 server**, same pattern as SecsGemLab (browser cannot open TCP). |
| Q5 | Safety | Motion commands are disabled by default and need an explicit enable; see change 02. |
| Q6 | Location | `CobotLink/` sub-directory of this repository for now. |

## Teaching use
The project is for teaching. Each change ships with a short walkthrough under `CobotLink/docs/`; code comments explain *why* (protocol reasons), not line-by-line narration.

## Facts verified (from the official manual, restated)
- Listen Node (script execution) TCP port **5890**; Ethernet Slave (data table) TCP port **5891**.
- Packet: `$HEADER,LENGTH,DATA,*CS` + CR LF. LENGTH = UTF-8 byte count of DATA (decimal, `0x` hex or `0b` binary). CS = XOR of all bytes strictly between `$` and `*`, two uppercase hex digits. **Checked against three manual examples:** `TMSCT,4,1,OK,` -> `5C`, `TMSCT,9,0,Listen1,` -> `4C`, `CPERR,2,01,` -> `49`.
- Not yet verified (to be read from the manual before change 01-03 are implemented): exact TMSVR binary layout, item names of the data table, and the full TMSTA subcommand list beyond 00/01/90-99.
