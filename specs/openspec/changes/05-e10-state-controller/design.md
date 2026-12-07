# Design: E10 state controller

## E10 states (six, as in the tutorial)
`Nonscheduled`, `UnscheduledDown`, `ScheduledDown`, `Engineering`, `Standby`, `Productive`.

## Mapping config
```json
{ "event": 1000, "variable": 2011,
  "map": { "1": "Nonscheduled", "2": "UnscheduledDown", "3": "ScheduledDown",
           "4": "Engineering",  "5": "Standby",         "6": "Productive" },
  "onUnknown": "Reject" }
```
`onUnknown`: `Reject` (default, Q5) keeps the current state and emits a warning; `Ignore` drops silently; `Fallback:<state>` sets a named state.

## Controller
`E10StateController.Apply(EquipmentEventReceived)` returns `StateChangeResult` (`Changed`, `Unchanged`, `Rejected`) and appends to a history of `(state, since, rawValue, source event timestamp)`. Duration per state is derived from history using `TimeProvider`. Idempotent: the same state twice is `Unchanged` (no duplicate history entry).

## Decisions
- **D1 Pure core, no MES.** The controller publishes state; it does not call an MES. An `IStateSink` interface lets a later change push to an MES (tutorial's "Adjust State" step).
- **D2 Unknown values rejected** by default (differs from the tutorial's apparent default; see Q5).
- **D3 Source timestamps**: use the event time received, not wall clock at processing, so replays give identical durations.
- **D4 Bounded history** (default 1000 entries, ring buffer).

## Risks
E10 names are a vocabulary, not a protocol; sites often add sub-states. The mapping is data, so extending it needs no code change.
