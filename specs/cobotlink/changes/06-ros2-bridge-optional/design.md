# Design: self-written rosbridge client

## Protocol use
rosbridge speaks JSON over WebSocket. Operations needed: `advertise`, `publish`, `subscribe`, `unsubscribe`, `call_service`, `service_response`. Each message is a JSON object with an `op` field plus operation-specific fields. The exact field names and the server's behaviour for ROS 2 are **verified from the rosbridge protocol documentation before implementation** (not yet read in detail).

## API
`RosBridgeClient.ConnectAsync(uri)`, `AdvertiseAsync(topic, type)`, `PublishAsync(topic, payload)`, `SubscribeAsync(topic, type) -> IAsyncEnumerable<JsonElement>`, `CallServiceAsync(name, args)`, state event for connect/disconnect, automatic reconnect that re-advertises and re-subscribes.

## Adapter
`RobotStatePublisher` maps the CobotLink snapshot to our own topics; `CommandSubscriber` maps incoming messages to Listen Node calls, subject to the same safety gate (`AllowMotion` off by default; commands from ROS never bypass it).

## Decisions
D1 Hand-written client: small, readable, good for teaching. D2 Topic and message names are our own design (list kept in the spec delta once chosen). D3 Bounded send queue; slow ROS side drops oldest state updates, never queues commands unbounded. D4 Messages are size-limited (1 MiB). D5 The adapter is optional at runtime; if rosbridge is unreachable, the robot clients keep working.

## Risks
rosbridge is a separate ROS package the user must install. JSON overhead limits very high rates (state is rate-limited to 10-20 Hz toward ROS). Verify the server's ROS 2 behaviour before coding.
