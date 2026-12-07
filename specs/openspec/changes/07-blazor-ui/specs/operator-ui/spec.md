# Capability: operator-ui

## ADDED Requirements

### Requirement: Live dashboard
The UI SHALL show driver state, current E10 state with time in state, and the last equipment event, updated in real time.

#### Scenario: Status change
- WHEN the simulator emits status 4
- THEN within 1 s the dashboard SHALL show "Engineering" with a text label and the blue indicator

### Requirement: Message log
The UI SHALL show every traced SECS message with S, F, direction, W-bit, time and SML detail, with filtering, pause and JSON export.

#### Scenario: Filter by stream
- WHEN the user filters to stream 6
- THEN only S6Fx messages SHALL be listed

#### Scenario: Paused view
- WHEN the user pauses the log
- THEN new messages SHALL NOT scroll the view and SHALL be shown on resume

### Requirement: Simulator controls
The UI SHALL provide one button per tutorial status (1-6) that sets SVID 2011 via the API, and SHALL show fault injection only when the server allows it.

#### Scenario: Productive button
- WHEN the user presses "Productive"
- THEN the API SHALL receive value 6 and the E10 state SHALL become Productive

#### Scenario: Faults hidden
- GIVEN the server reports faults disabled
- THEN the fault panel SHALL NOT be rendered

### Requirement: Definition editor
The UI SHALL let users edit a driver definition and show validation issues at the offending field before saving.

#### Scenario: Unknown variable
- WHEN a report references an undefined variable
- THEN the field SHALL be marked with the `UNKNOWN_VARIABLE` message and Save SHALL be disabled

### Requirement: Resilience and accessibility
The UI SHALL show a reconnect banner when the live feed drops, recover automatically, never show raw exceptions, and meet WCAG 2.1 AA contrast and keyboard operation for core flows.

#### Scenario: Server restarts
- WHEN the SignalR connection is lost and later restored
- THEN the banner SHALL appear then disappear and the view SHALL refresh from a new snapshot

### Requirement: Real connection by default
When a backend is configured the UI SHALL show the real driver, message and E10 data and SHALL display the target address it is connected to.

#### Scenario: Connected
- WHEN the backend driver is Running against 127.0.0.1:5000
- THEN the dashboard SHALL show that address and live data from the real connection

### Requirement: Demo mode (secondary)
Only when no backend is configured (static GitHub Pages) the UI SHALL run against the demo backend and label every view as simulated.

#### Scenario: Pages build
- WHEN opened on GitHub Pages
- THEN the banner "Demo mode: no real HSMS connection" SHALL be visible on every page
