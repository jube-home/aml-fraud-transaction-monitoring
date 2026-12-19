---
layout: default
title: Integration and API
nav_order: 9
parent: FAQ
---

# Integration and API

## Invoking models

**Q: How do I send a transaction?**

A: POST JSON to the model's invoke endpoint (`/api/Invoke/EntityAnalysisModel/{guid}`) with an `X-API-KEY` header.

**Q: Should the UI and API endpoints be separated?**

A: Yes. Use separate subdomains and external routing, since UI and API are the same binary with different environment
settings. Restrict the API subdomain to known IPs, or only to `api/invoke`, at the load balancer, and leave
`EnablePublicInvokeController` off on UI-only nodes so invoke traffic is refused there.

**Q: Can I process asynchronously?**

A: Yes, two ways. Appending `/Async` validates and extracts the payload, queues the rest (the queue is capped by
`MaximumModelInvokeAsyncQueue`, default 10,000, returning 429 above it) and returns a callback token immediately; a
`GET .../Callback/{guid}` collects the result exactly once, returning 408 on timeout, and callback events are published
cluster-wide so any node can answer. Alternatively, a model can enable Implicit Async: a normal synchronous call waits
up to the model's timeout (default 5 seconds) and, if processing isn't done, returns a response marked
`ImplicitAsyncTimedOut` while the work completes in the background, the task never being dropped and its eventual
completion or failure being tracked. Synchronous integration with a strict timeout remains the most common pattern.
See [Asynchronous Model Invocation](../Concepts/API/HTTPAsynchronousModelInvocation/index.html).

**Q: Is idempotency enforced on the transaction key?**

A: Not on the transaction key, but on the request body of a request that sends the standard `Idempotency-Key` header.
With `InvokeIdempotency` set to True, which is the default, such a request whose body is byte for byte the same as one
already received by the model is not processed again: within five minutes it is answered with the original response, and
after that with 409, for as long as the transaction is held in the cache. A request that carries the same transaction ID
in a different body is a different request and is processed. A request without the header is processed every time, as in
version 1. The same key with a different body is refused with 422, and every response that should be retried carries
`Retry-After`. At activation level, with `ActivationRuleIdempotency` set to True (it is False by default) TTL counter
updates, case creation and notifications each fire only once per transaction, which now includes a retry of a request
that failed part way. Reprocessing is not covered by this setting and does not need it: a replayed transaction never
increments a counter, creates a case or sends a notification.
See [Invoke Idempotency](../Concepts/API/InvokeIdempotency/index.html).

## Messaging

**Q: Should I use AMQP/RabbitMQ?**

A: It remains supported in both directions, being inbound consumption from the `jubeInbound` queue (with the model GUID
as a header) and outbound publication of the response payload to the `jubeOutbound` exchange, plus notification and
activation feeds, but it appears in few implementations, and plain HTTP is the primary integration path. Where AMQP
earns its keep is outbound: publishing the response payload to an exchange for downstream pipelines.
See [AMQP](../Concepts/API/AMQP/index.html).

## Performance

**Q: What is the latency and throughput?**

A: Typically 1.5 to 5 ms per transaction, and about 1,400 to 2,000 transactions per second on modest hardware. The
biggest linear performance cost per invocation is abstraction-rule search keys, each one being a cache query per
transaction, which is another reason the [Rule Taxonomy](../RuleTaxonomy/index.html) urges a minimal cache footprint and
TTL counters for the bulk of state.

**Q: Can I do batch or back-processing?**

A: Possible but not recommended in production. [Reprocessing](../Configuration/Reprocessing/index.html) replays archive
records through the pipeline. It rewrites the archive record of each transaction it matches, with the old version
preserved in ArchiveVersion, and does not create cases, send notifications or webhooks, or increment TTL counters. It
calls no HTTP Adaptation endpoint and publishes nothing to AMQP, which means the rewritten record loses its HTTP
Adaptation value for the time being. It also clears the tags held inside the archived transaction, and replaces the
recorded elevation and the TTL Counter and Abstraction Rule values with ones worked out today. There is no undo action.
Tread lightly in production, and
read [what a replay changes and what it does not](../Configuration/Reprocessing/index.html) and
the [checklist to work through before starting](../Configuration/Reprocessing/index.html#before-you-start) first.

## API surface

**Q: Is there Swagger/API documentation?**

A: Yes, via `/swagger`, for a caller that has authenticated. Newer APIs are also decorated with the descriptions that
the AI agent tooling consumes. The user interface is itself a fascia of the same API.

**Q: Does the Activation Watcher work behind a load balancer?**

A: Yes, it is fully stateless. The feed is Server-Sent Events: the engine publishes each activation to a per-tenant
pub/sub channel of the cache, every node subscribes to the fan-out and pushes to its own connected clients, so no server
affinity is needed and least-connections or round-robin balancing both work. A heartbeat
(`WatcherStreamHeartbeatIntervalSeconds`, 15 by default) keeps intermediaries from closing idle streams, and replay is
served from the database when persistence is enabled. The map no longer needs an allowance in the CSP, as it is drawn
from a map of the world bundled with the application rather than from tiles fetched elsewhere.
See [Activation Watcher](../Configuration/Models/ActivationWatcher/index.html).

**Q: Does my integration have to use MessagePack because the user interface does?**

A: No. A caller that does not ask for MessagePack in its `Accept` header receives JSON whatever
`WireSerialisationMode` is set to, and a JSON request body is always read by name. Errors are always JSON.
See [Wire Format](../Concepts/API/WireFormat/index.html).

**Q: Why is a MessagePack request refused with 415 or 412?**

A: A MessagePack body is accepted only while `WireSerialisationMode` is `MessagePack`, and is otherwise refused with 415.
It is refused with 412 when the `X-Wire-Schema` header names a schema the server does not hold, as can happen while
nodes are on different builds; fetch the schema again and re-encode the body. Nothing has been written in either case.
A packed body without that header is read by position and not checked, so JSON is the safer choice for your own code.

**Q: Which responses can be cached and revalidated?**

A: `GET /api/WireSchema`, `/api/FormModel`, `/api/GridModel/All` and `/api/VisualisationDashboard/All` carry an `ETag`
with `Cache-Control: private, no-cache`, and a request whose `If-None-Match` names the current tag is answered `304`
with no body. The server still authenticates the caller and works out what it may see before it compares the tag.
