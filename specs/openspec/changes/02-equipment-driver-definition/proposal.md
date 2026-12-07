# Change 02: Equipment driver definition

## Why
The tutorial's central idea is a declarative *driver definition*: which variables (SVID), events (CEID) and reports (RPTID) an equipment exposes. Nothing models this today. Host driver, simulator and UI all need one shared source of truth.

## What changes
- Add a domain model for variables, events, reports and communication settings.
- Add a JSON file format with validation, loadable by host, simulator and UI.
- Ship the tutorial definition as `samples/etch-01.driver.json`.

## Impact
- New capability `driver-definition` in `Core`. No wire behaviour yet.
