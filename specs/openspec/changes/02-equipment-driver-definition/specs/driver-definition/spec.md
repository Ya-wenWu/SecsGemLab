# Capability: driver-definition

## ADDED Requirements

### Requirement: Declarative equipment interface
The system SHALL represent an equipment interface as a driver definition containing communication settings, variables, events and reports.

#### Scenario: Tutorial definition loads
- WHEN `samples/etch-01.driver.json` is loaded
- THEN the result SHALL contain variable 2011 (`Status`, kind Status, format U1, read-only), event 1000 (`StatusChanged`, enabled) and report 2 containing [2011]

### Requirement: Ordered reports
A report SHALL preserve the order of its variable IDs through serialization and use.

#### Scenario: Order round trip
- GIVEN a report with variable IDs [5, 3, 9]
- WHEN it is serialized and deserialized
- THEN the IDs SHALL be [5, 3, 9]

### Requirement: Validation
The system SHALL validate a definition and report every violation with a JSON path and a stable code.

#### Scenario: Unknown variable in a report
- WHEN a report references variable 9999 that is not defined
- THEN validation SHALL fail with an issue at `events[i].reports[j].variableIds[k]` and code `UNKNOWN_VARIABLE`

#### Scenario: Duplicate IDs
- WHEN two variables share ID 2011
- THEN validation SHALL fail with code `DUPLICATE_VARIABLE_ID`

#### Scenario: Read-only status variable
- WHEN a variable of kind Status has `writable: true`
- THEN validation SHALL fail with code `STATUS_NOT_WRITABLE`

### Requirement: Safe loading
Loading SHALL reject files larger than 1 MiB and SHALL NOT resolve external references.

#### Scenario: Oversized file
- WHEN a 2 MiB JSON file is loaded
- THEN loading SHALL fail with code `FILE_TOO_LARGE` before parsing
