# Change 06: ROS 2 bridge via a self-written rosbridge client

## Why
ROS 2 users may want robot data on ROS topics. A hard ROS dependency would make the core hard to build and run on Windows, and writing native DDS is out of proportion to the goal. The owner chose to write the integration ourselves in .NET (decision A).

## What changes
- A separate project `CobotLink.RosBridge`: a small rosbridge client written from scratch on `ClientWebSocket` and `System.Text.Json`. No ROS packages and no third-party ROS libraries.
- It publishes robot state and accepts commands through a `rosbridge_server` process running on the ROS side.
- Core projects stay free of ROS.
