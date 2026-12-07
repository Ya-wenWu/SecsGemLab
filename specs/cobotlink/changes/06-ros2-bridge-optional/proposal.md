# Change 06: ros2-bridge-optional

## Why
The original project is a ROS 2 driver. ROS 2 users may still want robot data on ROS topics, but a hard ROS dependency would make the core hard to build and run on Windows.

## What changes
- Decision change: define an optional adapter that publishes CobotLink state to ROS 2 and accepts commands, without making ROS a dependency of the core.
- **No implementation until the owner picks an option.**
