---
layout: default
title: Invoke Idempotency
nav_order: 5
parent: API and Ingestion
grand_parent: Concepts
---

# Invoke Idempotency

A client, or a load balancer in front of the cluster, will sometimes send the same request twice. The usual cause is a
timeout: the first request was received and is being processed, or has been processed, but the response did not make it
back, so the request is sent again and may well land on a different node. Without protection the transaction is
processed twice, which means it is stored twice, counted twice in every aggregation that follows, and may raise two
cases.

Invoke Idempotency makes it safe to send a request again. A request sent with an `Idempotency-Key` header whose body is
byte for byte identical to one the model has already received under a key is not processed a second time. A request
without the header is processed every time it is sent, as in version 1, so a client that relies on posting the same body
more than once keeps working. It is on by default, and is controlled by the `InvokeIdempotency` Environment Variable.

## What counts as the same request

The body of a request that carries an `Idempotency-Key` header, exactly as it was received. A request without the header
is not checked. The engine takes the SHA-256 of the raw bytes before anything else touches them, including a Request
event method in an Inline Script that rewrites the body. Two requests are the same if, and only if, those bytes are the
same and they are sent to the same model in the same tenant.

Nothing is normalised. A body that carries the same values with different white space, or with its properties in a
different order, is a different request and is processed. A request with the same transaction identifier but a changed
amount is likewise a different request. A client that needs a retry to be recognised must resend the bytes it sent the
first time, which is what a load balancer and any standard retry policy already do.

The synchronous and the `/Async` forms of the endpoint share one record: the same body sent once to each is the same
transaction.

## What a duplicate is answered with

| Situation                                                          | Status | Response                                                                                                                    |
|--------------------------------------------------------------------|--------|-----------------------------------------------------------------------------------------------------------------------------|
| The original has finished, within the last five minutes            | 200    | The original response, with `"IdempotentReplayed": true` added to it                                                        |
| The original has finished, longer ago than that                    | 409    | `Duplicate request, the original has already been processed.`                                                               |
| The original is still being processed                              | 409    | `Duplicate request, the original is still being processed.` with the header `Retry-After: 1`                                |
| The duplicate is sent to `/Async`                                  | 200    | The callback token of the original, with `"IdempotentReplayed": true` added to it, so that there is one callback to collect |
| The cache could not be reached to make the check                   | 503    | `The request could not be checked for duplication, try again.` with the header `Retry-After: 1`                             |
| The `Idempotency-Key` header was used before with a different body | 422    | `The Idempotency-Key has already been used with a different request body.`                                                  |
| The `Idempotency-Key` header is malformed                          | 400    | `The Idempotency-Key header is not valid.`                                                                                  |

A response that is given again is the response that was given the first time, and so carries the
`EntityAnalysisModelInstanceEntryGuid` of the original request. The one difference is the `IdempotentReplayed` property,
which is added as the last property of the response, and is how a client tells a response that has been given again from
one that has just been made. Where the model answers in XML it is an `IdempotentReplayed` element. A response of any
other media type, which only a Response event method in an Inline Script can produce, is given again exactly as it was
and is not marked.

The five minutes is the `InvokeIdempotencyResponseRetentionSeconds` Environment Variable. It exists for the retry after
a lost response: the caller is still waiting for a decision, and is given the one that was made. Setting it to zero
keeps no responses, and every duplicate of a finished request is then answered with 409.

When the cache cannot be reached the request is refused, not processed. Processing it would mean processing it
unprotected, and a cache that cannot record one small entry cannot serve the rest of the invocation either.

## The Idempotency-Key header

The header is what asks for the check. A client that wants a retry to be recognised sends it, following the IETF draft
for the `Idempotency-Key` HTTP header field, and it is honoured as the draft describes:

```http
POST /api/invoke/EntityAnalysisModel/90c425fd-101a-420b-91d1-cb7a24a969cc
Idempotency-Key: "8e03978e-40d5-43e8-bc93-6894a57f9324"
```

The key is bound to the body it first arrives with, the body being the fingerprint of the request in the terms of the
draft. Sending the same key with the same body is a retry, and is answered as any other duplicate is. Sending the same
key with a different body is a mistake in the client, and is refused with 422 without being processed. A request still
in progress is answered with 409, as the draft requires.

Once a request carries a key, the body is what identifies it: the same body sent under a second key is still a
duplicate. The key is scoped to the model and the tenant, is remembered for as long as the request it is bound to, and
is released with it if that request is rejected before processing. A key bound by a request that failed stays bound to
that body, so that the retry is recognised.

The value is a string of 1 to 255 printable ASCII characters, with or without the double quotes of a structured field,
and without a double quote or backslash inside it, and without a comma unless it is quoted. A UUID is the usual choice.
A header that does not meet this, or that is sent more than once (which is what a comma outside quotes means in a
header), is refused with 400. The header is not required, and with `InvokeIdempotency` set to False it has no effect.

## Retry-After

Every response that asks for the same request to be sent again says when, in the standard `Retry-After` header, so that
a load balancer or a retry policy can act on it without reading the body:

| Status | When                                                                             |
|--------|----------------------------------------------------------------------------------|
| 409    | The original is still being processed                                            |
| 429    | The `/Async` queue is full                                                       |
| 503    | The engine is not yet ready, or the cache could not be reached to make the check |

A 409 for a request that has already been processed, and a 422, carry no `Retry-After`: sending the request again will
not change the answer. No other header is added to a response, and whether a response has been given again is stated in
its body.

## Requests that are not remembered

A request that is rejected before any processing has taken place leaves nothing behind, and may be sent again. This is
the case for a body that cannot be parsed, a reference date in the future and, for `/Async`, a queue that is full.

## Retrying a request that failed

If processing fails part way, or the node stops before it has finished, the request is not lost to its duplicate. The
next identical request takes it over and is processed under the `EntityAnalysisModelInstanceEntryGuid` of the first
attempt. For a request that failed this happens straight away. For one that was abandoned it happens once the request
has been in flight for longer than `InvokeIdempotencyInFlightLeaseSeconds`, which is 60 by default and should be longer
than the slowest invocation. Only one retry can take a request over; any other arriving at the same moment is told that
it is in progress.

Because the retry carries the original identifier, what the first attempt wrote to the cache is overwritten and not
added to. With `ActivationRuleIdempotency` set to True, the TTL Counter increments, Case Creation and Notification that
the first attempt had already performed are not performed again. The two settings are intended to be used together.

## How long a request is remembered

For as long as the transaction is held in the cache. The record is removed by the same background task, in the same
cycle and against the same threshold, as the payload of the transaction, which is the latest reference date of the model
less its cache retention. A request that matched no Gateway Rule, and so stored no payload, is remembered for the same
length of time.

A transaction that arrives with a reference date already older than that threshold would otherwise be forgotten within
moments. `InvokeIdempotencyMinimumRetentionSeconds`, an hour by default, is the shortest time any request is remembered.

The structures are described in the [Resp Schema](../../Cache/CacheSchema/index.html).

## Other routes into the engine

Requests taken from AMQP and from the inbound queue carry no `Idempotency-Key`, and are processed each time they are
delivered, as in version 1.

Reprocessing and simulation replay transactions on purpose, and are not checked. A replayed transaction has no request
body, claims no entry here, and takes no part in the idempotency of live requests, as described
in [Reprocessing](../../../Configuration/Reprocessing/index.html).

## The stage

Idempotency is a stage of the invocation in its own right, between Parse and CheckIntegrityAndUpsert. Its time is
recorded in the stage performance counters and the response time pipeline, and it raises a StageEvent for Inline
Scripts, although it cannot be skipped. The outcome of each check is counted by the
`jube.engine.invoke.idempotency.count` meter.

## Known limit

The record is kept in the cache, with the transactions it protects. Where the cache is replicated asynchronously, a
failover can lose the writes of the last moments before it. A duplicate that arrives in exactly that window, of a
request whose record was lost, is processed.
