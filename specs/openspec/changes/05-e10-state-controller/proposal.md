# Change 05: E10 state controller

## Why
The tutorial's purpose is to turn an equipment status value into a SEMI E10 state (for OEE). That is the value-adding logic on top of the driver.

## What changes
- A pure, configurable mapping from status value to E10 state.
- A controller that subscribes to driver events and maintains the current E10 state with history and durations.
- Configurable via JSON next to the driver definition.

## Impact
- New capability `state-controller` in `Core` (logic) and `Server` (wiring in change 06).
