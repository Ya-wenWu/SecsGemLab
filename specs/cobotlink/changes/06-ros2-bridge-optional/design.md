# Design: ros2-bridge-optional

## Options
| Option | How | Pros | Cons |
|---|---|---|---|
| A rosbridge (WebSocket, JSON) | .NET talks to `rosbridge_server` | no native deps, works from Windows, simple | extra process, JSON overhead |
| B .NET ROS 2 bindings | community libraries (for example Rcl.NET) | native DDS, idiomatic async | need ROS 2 install, version coupling, maintenance status must be re-checked |
| C none | skip ROS | simplest | no ROS interop |

## Recommendation
Start with **A** (smallest dependency surface); revisit **B** only if rosbridge latency or features are a problem. Verify the binding status of B (supported ROS 2 distribution and .NET version) before any commitment, because the search result listing it was not read in detail.

## Constraints
Message and topic names are designed from scratch (not copied from the Techman driver). The adapter is a separate project; core has no ROS reference.
