---
layout: default
title: Reprocessing
nav_order: 4
has_children: true
parent: Configuration
---

# Reprocessing

Reprocessing replays transactions held in the archive through the model as it is configured today, and rewrites the
archive record of each transaction that a filter matches. It is a change to stored records and not a report: the record
that was there is replaced, and the earlier version is kept where only a database query can reach it. Where the question
is only what a rule would have caught, and nothing is to change, use [Backtest](../Models/Backtest/index.html), which
reads the archive and writes nothing.

This page is the one to read first. The pages beneath it are
reference: [Reprocessing Filters](ReprocessingFilters/index.html) for the filter that selects the
records, [Reprocessing Eligibility](ReprocessingEligibility/index.html) for the switch on an Activation
Rule, [Reprocessing Instance](ReprocessingInstances/index.html) for making and following a run,
and [Reprocessing After a Run](ReprocessingAfterARun/index.html) for finding what a run changed, and for a run that
stopped.

## Read this before running a replay

A replay keeps what it cannot faithfully recompute and rewrites the archive record of each matched transaction. Three
things remain open, each set out below, and none of the rewrites is undone by anything the platform offers:

* There is no confirmation before a run, no count of the records it will reach, no preview, no list afterwards of what
  it changed, and no action to put the records back.
* A run that is interrupted starts again from the beginning, and two runs on one model can overlap.
* A run is not throttled: it reads and writes as fast as it can and competes with live traffic.

A replay does not create cases, send notifications or webhooks, change a hold, start a process, increment a TTL Counter,
call an HTTP Adaptation endpoint, publish to AMQP, make a remote Svirfd lookup, write the sanctions cache, or touch the
response elevation limit, the billing journal or the counters of the model, which live transactions share. It keeps the
tags, the payload fields the model no longer defines, the TTL Counter values, the HTTP Adaptation values, the remote
Svirfd record, the hold and the created date of the record exactly as they were. Read [the checklist](#before-you-start)
and [the worked examples](#worked-examples) before making a request, and keep the first run narrow.

## What reprocessing is for

Reprocessing suits a narrow set of records, after a rule or a list has changed, where the archive should show the new
outcome. A common case is one customer or one merchant over a few days. It does not suit the following:

* Filling in a new TTL Counter. A replay never increments a counter and keeps the value each transaction was given, so a
  counter created after the transactions stays absent from all of them.
* A whole archive. A run is not bounded, previewed or throttled, and is expensive.
* A routine. Reprocessing is not a substitute for the forward-only processing of a transaction, and each run overwrites
  records that earlier runs and analysts have worked on.

## How a run goes

A [Reprocessing Filter](ReprocessingFilters/index.html) holds a rule, a sample and a window. A request made of it,
called an instance, is picked up by the engine, which finds the newest reference date in the model's archive, counts the
window back from it, and reads the archived transactions from the start of the window up to and including that newest
date, oldest first, a page at a time. For each transaction it draws the filter's sample, tests the filter rule, and for
a match runs the transaction through the model again, in the same pipeline as a live transaction, with the exceptions
below. The results of a page are then written to the archive together, in one transaction. A record whose rewrite would
equal what it already holds is not written, and a record that matches no Gateway Rule on the replay is left exactly as
it was; both are counted.

Only transactions archived before the request started are read, and the window is counted back from the newest archived
transaction of the model, not from today.

## What a replay recomputes, and what it does not

The following table follows the stages of the pipeline in order. Recomputed means worked out again with today's
configuration. Read as now means read from the cache, the lists or the dictionaries as they are today, and not as they
were on the date of the transaction.

| Stage                                                                   | On a replay                                                                                                                                                                                                                                                                                                                                                                                                                                                | What it means for the stored record                                                                                                                                                                                                                                                                                                                                      |
|-------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Selection of records                                                    | Records of the model with a reference date from the start of the window to the newest, archived before the request started, oldest first, a page of `ReprocessingBulkLimit` records at a time.                                                                                                                                                                                                                                                             | Only records that the sample and the filter rule then match are rewritten.                                                                                                                                                                                                                                                                                               |
| Sample, then filter                                                     | A random draw for each record against the filter's sample, then the filter rule.                                                                                                                                                                                                                                                                                                                                                                           | A sample below 100 reaches a different set of records each time a run is made or restarted.                                                                                                                                                                                                                                                                              |
| Request fields                                                          | The whole archived document is read and the payload is built from it in code. A field the model defines is converted to today's data type, and a field it does not define is kept as it was. A field that is missing takes today's default, except a date default, which is never worked out from today.                                                                                                                                                   | A value that cannot be converted to the data type is one record in error: it is counted, the record is left exactly as it was, and the run carries on. A field the model no longer defines stays in the record.                                                                                                                                                          |
| Inline Script properties                                                | Read from the archived payload, and the scripts run again, with `e.Reprocessing` True. A property already in the archived payload is kept, and its Archive Key follows it. A script that cancels the evaluation of an Activation Rule cancels only the rules that are evaluated, which are the marked ones, and not the outcomes that are kept.                                                                                                            | A script that calls an outside system calls it again unless it tests the flag.                                                                                                                                                                                                                                                                                           |
| Reference date check                                                    | Run as for a live transaction, and the cache is updated only where the date is not older than the one stored.                                                                                                                                                                                                                                                                                                                                              | None in practice.                                                                                                                                                                                                                                                                                                                                                        |
| Svirfd                                                                  | Looked up again from the local database. A remote lookup is not made on a replay, and the archived record is carried over unchanged where no lookup is made.                                                                                                                                                                                                                                                                                               | With the local database the record is replaced with today's lookup. Where Svirfd runs in remote mode the record the transaction was given is kept.                                                                                                                                                                                                                       |
| Inline Functions, lists and dictionaries                                | Recomputed with today's lists and dictionary values.                                                                                                                                                                                                                                                                                                                                                                                                       | The archived values are replaced.                                                                                                                                                                                                                                                                                                                                        |
| Gateway Rules                                                           | Tested again, with no sampling: a transaction is treated as inside the gateway sample. The gateway counters of the model and of the rule are not incremented.                                                                                                                                                                                                                                                                                              | A record that matches no Gateway Rule on the replay is left exactly as it was, with no version row, and is counted.                                                                                                                                                                                                                                                      |
| Payload cache, latest transaction, journal                              | Not written.                                                                                                                                                                                                                                                                                                                                                                                                                                               | None. The cache's own record of which journals were read is the only trace.                                                                                                                                                                                                                                                                                              |
| Sanctions                                                               | Screened again against today's list and exemptions. A cache entry still within its expiry is read, as for a live transaction, but a match is not written to the sanctions cache.                                                                                                                                                                                                                                                                           | The record shows today's screening, or a screening cached since the last change of list that has not yet expired. The sanctions cache is not written.                                                                                                                                                                                                                    |
| TTL Counters                                                            | Carried over from the archived document. The counter stores are never read, and never incremented or decremented.                                                                                                                                                                                                                                                                                                                                          | The value the transaction was given is kept, as set out [below](#ttl-counters-and-idempotency), and a counter with no archived value is absent, not zero. The Archive Key of the counter equals the kept value. A rule that reads the counter sees the kept value.                                                                                                       |
| Graph recall                                                            | Evaluated against today's graph.                                                                                                                                                                                                                                                                                                                                                                                                                           | The archived value is replaced.                                                                                                                                                                                                                                                                                                                                          |
| Abstraction Rules                                                       | Aggregated from the cache's journal as it is now, windowed on the reference date of the transaction, where the cache still covers the window of the rule. Where it does not, or the rule is backed by a cache of its own, the archived value is kept. A rule with no archived value is computed anyway. A rule with no search key is always recomputed.                                                                                                    | Where the cache covers the window the value is recomputed. Where it does not, the value the transaction was given is kept and the row is counted as partial history. A rule written after the transaction was archived has nothing to keep, so its value is written and the row is still counted as partial history: that value may be lower than the true one, or zero. |
| Abstraction Calculations, Exhaustive and Advanced Analytics adaptations | Recomputed with today's models.                                                                                                                                                                                                                                                                                                                                                                                                                            | The archived values are replaced.                                                                                                                                                                                                                                                                                                                                        |
| HTTP Adaptations                                                        | Not called, and the archived values are carried over unchanged. The circuit breaker and retry state that live traffic shares for the endpoint are not touched.                                                                                                                                                                                                                                                                                             | The value the transaction was given is kept, and the Archive Key of the adaptation equals it. A rule that reads the adaptation sees the kept value.                                                                                                                                                                                                                      |
| Activation Rules                                                        | A rule marked Enable reprocessing is evaluated again. A rule that is not marked is not evaluated: the activation the archived transaction lists for it is kept, with its Archive Key, and a rule that did not activate then stays absent. A rule deleted or switched off since keeps its archived activation.                                                                                                                                              | Marked rules are recomputed, and unmarked rules keep what they recorded. See the elevation row.                                                                                                                                                                                                                                                                          |
| Activation sample                                                       | Not applied: a rule is evaluated whatever its sample. The evaluation and activation counters of the rule are not incremented.                                                                                                                                                                                                                                                                                                                              | A rule with a sample below 100 is evaluated on every replayed record.                                                                                                                                                                                                                                                                                                    |
| Response elevation                                                      | Recomputed over the rules kept and the rules evaluated together, by the rule a live transaction uses. A kept rule contributes its own elevation where it is unchanged since the transaction was archived, and otherwise the archived elevation is kept as a floor. The response elevation limit queue, which live transactions are checked against, is neither read nor added to, and the elevation and billing counters of the model are not incremented. | A replay never lowers a recorded decision by omission: a decline recorded by an unmarked rule stays, and a marked rule that no longer matches lowers the elevation only by its own contribution. See [Reprocessing Eligibility](ReprocessingEligibility/index.html).                                                                                                     |
| Elevation range: hold, notification, webhook                            | Named only. Nothing is stamped or dispatched.                                                                                                                                                                                                                                                                                                                                                                                                              | The existing `hold` element is carried over unchanged.                                                                                                                                                                                                                                                                                                                   |
| Activation watcher                                                      | Not sent.                                                                                                                                                                                                                                                                                                                                                                                                                                                  | None.                                                                                                                                                                                                                                                                                                                                                                    |
| Case creation                                                           | Never.                                                                                                                                                                                                                                                                                                                                                                                                                                                     | None.                                                                                                                                                                                                                                                                                                                                                                    |
| Processes                                                               | Never started.                                                                                                                                                                                                                                                                                                                                                                                                                                             | None.                                                                                                                                                                                                                                                                                                                                                                    |
| TTL Counter increment                                                   | Never.                                                                                                                                                                                                                                                                                                                                                                                                                                                     | None.                                                                                                                                                                                                                                                                                                                                                                    |
| Tags                                                                    | Read from the archived document and kept.                                                                                                                                                                                                                                                                                                                                                                                                                  | The tags are unchanged.                                                                                                                                                                                                                                                                                                                                                  |
| Message queues                                                          | Nothing is queued.                                                                                                                                                                                                                                                                                                                                                                                                                                         | None.                                                                                                                                                                                                                                                                                                                                                                    |
| AMQP                                                                    | Never published, whatever `AMQP` is set to.                                                                                                                                                                                                                                                                                                                                                                                                                | None.                                                                                                                                                                                                                                                                                                                                                                    |
| Invoke idempotency                                                      | Not claimed. A replay has no request body.                                                                                                                                                                                                                                                                                                                                                                                                                 | None.                                                                                                                                                                                                                                                                                                                                                                    |
| Archive write                                                           | The record is updated in place only if the rewrite differs from what it holds, and its previous version is kept.                                                                                                                                                                                                                                                                                                                                           | See the next section.                                                                                                                                                                                                                                                                                                                                                    |

## Everything a replay writes

| Store                                                                                                | What changes                                                                                                                                                                                                                                                                                                                                                                                                   | Previous value kept                                      | Where             |
|------------------------------------------------------------------------------------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|----------------------------------------------------------|-------------------|
| The archived transaction, held as JSON in the Archive                                                | The document is replaced, except the `hold` and `tag` elements, which are preserved by the statement that rewrites it. Nothing is written where the rewritten document and columns equal the stored ones, ignoring the timings, logs and run number inside it.                                                                                                                                                 | Yes                                                      | ArchiveVersion    |
| Response elevation, prevailing Activation Rule, activation count and entry key of the archive record | Overwritten.                                                                                                                                                                                                                                                                                                                                                                                                   | Yes                                                      | ArchiveVersion    |
| Created date of the archive record, and `createdDate` inside the JSON                                | Not changed: both keep the time the platform first processed the transaction. The separate last rewritten date of the record is set to the time of the rewrite, and is null for a record a replay has never rewritten. Retention is counted on the reference date and is not affected.                                                                                                                         | Yes                                                      | ArchiveVersion    |
| The run and the version of the archive record                                                        | Set to the run that rewrote it, and the version is raised by one. Only the last run to rewrite a record is held.                                                                                                                                                                                                                                                                                               | The earlier run is held on the previous version          | ArchiveVersion    |
| Archive Keys                                                                                         | A changed value is updated in place. A new key is inserted, or a key retired earlier is revived. A key the transaction no longer produces is retired by logical deletion and keeps its value. A key that did not change is left alone. The keys of TTL Counters, of HTTP Adaptations and of Inline Script properties equal the values in the rewritten record, which are the values the transaction was given. | A changed value, yes. A retired key keeps its own value. | ArchiveKeyVersion |
| Tags inside the archived JSON                                                                        | Kept.                                                                                                                                                                                                                                                                                                                                                                                                          | Not applicable                                           |                   |
| Tags held in the ArchiveTag table                                                                    | Not touched.                                                                                                                                                                                                                                                                                                                                                                                                   | Not applicable                                           |                   |
| Cases, case events and the Case Key Journal                                                          | Nothing is written. The snapshot a case holds of the transaction is not updated, so a case and its archive record may disagree after a run; the effect on what the case page shows has not been confirmed by test.                                                                                                                                                                                             | Not applicable                                           |                   |
| Activation watcher, notifications, webhooks, holds, processes                                        | Nothing.                                                                                                                                                                                                                                                                                                                                                                                                       | Not applicable                                           |                   |
| TTL Counter stores                                                                                   | Nothing is written. They are read.                                                                                                                                                                                                                                                                                                                                                                             | Not applicable                                           |                   |
| Payload cache, latest transaction and journals, message queues                                       | Nothing is written, apart from the cache's own bookkeeping of which journals were read.                                                                                                                                                                                                                                                                                                                        | Not applicable                                           |                   |
| Sanctions cache                                                                                      | Nothing is written.                                                                                                                                                                                                                                                                                                                                                                                            | Not applicable                                           |                   |
| Reference date in the cache                                                                          | Updated only where the replayed date is not older than the one stored.                                                                                                                                                                                                                                                                                                                                         | No                                                       |                   |
| Counters of the model, the response elevation limit queue and the billing journal                    | Nothing is written. A replay is not counted as an invocation, a gateway match, an activation or an elevation, and does not add to the response time figures.                                                                                                                                                                                                                                                   | Not applicable                                           |                   |
| HTTP Adaptation endpoints and the AMQP exchange                                                      | Nothing is sent.                                                                                                                                                                                                                                                                                                                                                                                               | Not applicable                                           |                   |
| The Reprocessing Instance                                                                            | Its status, counts and dates.                                                                                                                                                                                                                                                                                                                                                                                  | Not applicable                                           |                   |

ArchiveVersion and ArchiveKeyVersion hold one row for each rewrite, and a restarted run writes another version row for
every record it rewrites again that now differs. No page shows them: they are read by a database query, as set out
in [Reprocessing After a Run](ReprocessingAfterARun/index.html).

## What reaches other systems

A replay makes no outbound call of its own. It does not reach any of the following:

* **HTTP Adaptations.** No POST is made to any adaptation endpoint, so no call is billed and no endpoint receives the
  transaction again. The stored value is not replaced with today's response: the value the transaction was given is
  kept. See [HTTP Adaptation](../Models/HTTPAdaptation/index.html).
* **AMQP.** Nothing is published to the outbound exchange `jubeOutbound`, whatever the `AMQP` Environment Variable is
  set to, and there is no way to switch it on for a run.
* **Svirfd.** The remote lookup is not made, and the archived record is kept. A lookup against the local database is, as
  it reaches nothing outside the platform.
* **Cases, notifications, webhooks, holds, the activation watcher and processes.** Never created, sent, stamped or
  started.

One outbound route remains and is in the hands of the author. A script that makes its own outbound calls makes them
again unless it tests `e.Reprocessing`, as set out in [Inline Script Events](../Models/InlineScriptEvents/index.html).

The platform declares what it does with each stage of the pipeline and each effect that leaves the process or touches
state shared with live transactions, and a test fails if a stage has no declared behaviour, so a stage cannot be added
without a decision on how a replay treats it. Each is declared as allowed, suppressed, recomputed or carried over.

## What a replay shares with live traffic

A replay runs in the same engine as live transactions. It does not touch the following that live transactions share:

* **Counters.** The invocation, gateway, activation and response elevation counters of the model, the response time
  figures, the billing journal and the "last activated" date of a rule are not changed by a replay, so the dashboards do
  not show invocations and activations that did not arrive.
* **The response elevation limit.** A replay neither reads nor adds to the queue that a live transaction's activation is
  checked against, so a large run cannot cause live activations to be suppressed.
* **The circuit breaker of an HTTP Adaptation host.** A replay makes no call, so it cannot trip a breaker that live
  transactions use.

It does share the following:

* **Load.** A run reads and writes as fast as it can, with no pause between records, and competes with live traffic for
  the database and the cache. There is no setting that limits its rate.

A run is not isolated from another run. The only guard is that a filter has at most one uncompleted request. Two filters
of one model can each have a run at the same time, and so can two engine nodes, in which case both rewrite the
overlapping records and the last writer wins for each record.

## What can be put back

The previous version of every record a replay overwrites, and of every Archive Key it changes, is kept in ArchiveVersion
and ArchiveKeyVersion before the overwrite. Nothing in the platform reads them back. There is no action that reverts a
run, and putting a record back is a manual job for a person with access to the database, set out with its limits
in [Reprocessing After a Run](ReprocessingAfterARun/index.html).

The version rows last as long as the record: the retention purge and an erasure remove them with it, as described
in [Retention](../../Concepts/Retention/index.html).

## TTL Counters and idempotency

A TTL Counter is held in two stores in the cache: the entries, which record the amount added in each minute, hour or
day, and the running total. A live transaction that matches an Activation Rule adds to both, and a background task takes
entries off as they age out of the window.

Reprocessing never changes a counter. A replayed transaction keeps the counter values it was originally given, and a
counter that did not exist at the time is shown as not available.

A replay therefore does the following:

* It never reads either store. The value of each counter is the one in the archived document, so a replay is repeatable
  and does not depend on live traffic or on how much the cache still holds.
* It never increments, decrements or rebuilds a counter.
* It writes the archived value back unchanged, and into the Archive Key of the counter, and an Activation Rule that
  tests the counter during the replay sees that value.
* A counter with no archived value is absent from the rewritten record and has no Archive Key. It is not zero, so a rule
  that tests a counter created after the transactions does not match on that history.

| Case                                                       | What the replay writes                                                                             |
|------------------------------------------------------------|----------------------------------------------------------------------------------------------------|
| A counter that was read when the transaction arrived       | The value it was given, unchanged.                                                                 |
| A counter created after the transactions replayed          | Nothing. The counter is absent.                                                                    |
| A counter whose window or resolution has been edited since | The value it was given.                                                                            |
| A counter deleted since                                    | The value is kept in the document, and its Archive Key is retired as the counter no longer exists. |
| A replay run twice                                         | The same value both times, and the second pass writes nothing.                                     |

To ask what a new counter would have read for past transactions, use [Backtest](../Models/Backtest/index.html) and not a
replay.

`ActivationRuleIdempotency` is a separate matter. With the setting on, the increment step first records the identifier
of the transaction in a set in the cache for the counter, and skips the increment where it is already there, so the same
transaction increments the same counter at most once while its payload is still cached. It concerns a retried live
request that takes over an abandoned one and reuses its transaction identifier. A replay never reaches that step, so
reprocessing never increments a counter whatever `ActivationRuleIdempotency` is set to, and the setting is neither
needed for a replay to be safe nor a protection that applies to one. The records it writes last only as long as the
payload of the transaction, which is why it could not stand in for the guard on a replay of old transactions.
See [Environment Variables](../../Concepts/EnvironmentVariables/index.html)
and [TTL Counters](../Models/TTLCounters/index.html).

## Before you start

Work through the following before making a request.

* Is this a question, in which case use [Backtest](../Models/Backtest/index.html), or a change to stored records, in
  which case reprocessing is the tool?
* How many records are in the window? The window is counted back from the newest archived transaction of the model, not
  from today, and a window of 0 reaches only the records at the newest reference date. The largest value is 100 years in
  any unit. The number cannot be seen before starting; see [Reprocessing Filters](ReprocessingFilters/index.html) for
  the ways to estimate it.
* Does the model have HTTP Adaptations, or run Svirfd remotely? A replay makes no call and keeps the archived values, so
  the rewritten record does not show a new score from a new service.
* Does the model sample at the gateway, or on Activation Rules? A replay does not sample, so every record is evaluated,
  and a record that matches no Gateway Rule is left as it was.
* Which Activation Rules are flagged Enable reprocessing? Only those are evaluated again. The others keep what they
  recorded, and the stored elevation is recomputed over both.
* Do the rules in question read Abstraction Rules? Where the cache still covers a window they are recomputed from
  today's cache, and where it does not the archived value is kept and the row is counted as partial history. TTL
  Counters keep the values the transactions were given.
* Has any field of the model changed its data type since these records were archived? A value that no longer converts is
  one record in error, left as it was, and the run carries on.
* Is another request for this model waiting or running, from this filter or from another?
* Is the filter Active, the model started, and the change to the Activation Rules approved?
* Is the platform under hold? A request made then is accepted and waits.
* Has the first run been narrowed to a few records that can be checked by hand, with a new filter and a new request,
  before a larger window is tried?

## Worked examples

### Safe: a new rule, one customer, seven days

A new Activation Rule is written on payload fields only, to catch a pattern from last week. The model has no HTTP
Adaptation, no gateway sampling, no Activation sample below 100, and `AMQP` is off. Enable reprocessing is switched on
for the new rule alone, and the change approved. A filter is created with a rule matching one customer, a sample of 100
and a window of seven days, and a request is made.

Before the run, a transaction of that customer last Tuesday was declined at an elevation of 5 by an older rule A. After
it, the record lists A, which is kept as it was archived, and the new rule B, which is evaluated, and its elevation is
still 5, since the highest of the two prevails. Had B matched a transaction that no rule had declined, its elevation
would now be recorded and B listed. The example is safe in that nothing left the platform, the decisions already
recorded are kept, and the tags, counters and adaptation values are kept as well. The original of each record is in
ArchiveVersion.

### Safe: a list changed, one merchant, one day

A list of high risk merchants was corrected, and the last day of one merchant is to be screened again. The model has no
adaptations, no sampling and no inline script that calls out. A filter with a rule on the merchant, a sample of 100 and
a window of one day is run. Each matched record is recomputed with today's list, and the rewritten records show today's
result. The previous version of each is in ArchiveVersion.

### Return True over 30 days with an HTTP Adaptation

The filter's rule is a bare `Return True`, the window is 30 days and the sample is 100. The model has an HTTP Adaptation
that calls a scoring service that is billed for each call. The archive holds two million transactions in that window.
The run makes no call to the service and publishes nothing to AMQP, so nothing is billed and nothing is sent, and each
record keeps the score it was given. It still rewrites every record that differs, and recomputes the abstractions and
the decision from today's configuration, so the window should be narrowed all the same.

### Unsafe: replaying to fill in a TTL Counter created yesterday

A counter named Velocity1h is created and approved yesterday, and a filter is run over the last month in the hope that
the counter will be filled in. Nothing is filled in: a replay never increments a counter and keeps the values the
transactions were given, so the counter stays absent from every record. The correct way to build history in a counter is
to let live traffic increment it.

### A model with a 20 per cent gateway sample

Every record in the archive passed the gateway when it first arrived. A replay does not sample, so each record is tested
against the gateway rules and rewritten as any other. A record that matches no Gateway Rule is left exactly as it was
and counted, and is not rewritten as empty.

## Frequently asked questions

### Fears that are unfounded

**Will it create cases again?** No. A replay never creates a case, and a test checks it.

**Will it send notifications or webhooks again?** No. The response elevation range is named on the record, but nothing
is dispatched.

**Will it release or change a hold?** No. A replay never stamps a hold, and the existing `hold` element of a record is
carried over unchanged by the same statement that rewrites it.

**Will it count TTL Counters twice?** No. A replay never increments a counter at all, with or without idempotency, and
keeps the value each transaction was given.

**Will my fraud tags survive?** Yes. The tags inside the archived transaction are kept, and so is the ArchiveTag table.

**Will the HTTP Adaptation values survive?** Yes. They are carried over unchanged, with their Archive Keys.

**Will a replay of a sampled model blank records?** No. A replay does not sample, and a record that matches no Gateway
Rule is left as it was.

**Is the counter value afterwards the one the transaction was given?** Yes, whatever the cache holds today.

**If I run it twice, does it change anything the second time?** Not where nothing differs: a record whose rewrite equals
what it holds is not written, gets no version row and is counted as unchanged.

**Do I need `ActivationRuleIdempotency` on for reprocessing to be safe?** No. The setting concerns retried live
requests, and plays no part in a replay.

**Will it change the payload cache?** No. A replay does not add the transaction to the cache, does not move the latest
reference date, does not write the sanctions cache, and does not queue any message. The cache's own bookkeeping of the
journals it read is the only trace.

**Will it call my scoring service again?** No. A replay makes no HTTP Adaptation call, so nothing is billed, an endpoint
that is not idempotent receives nothing, and a failing endpoint cannot trip the circuit breaker that live transactions
use. The record keeps the value it was given.

**Will downstream systems on AMQP see the transactions again?** No. A replay never publishes to AMQP, whatever `AMQP` is
set to.

**Will it change the counters, the dashboards or the response elevation limit that live traffic uses?** No. A replay is
not counted as an invocation, a gateway match, an activation or an elevation, and neither reads nor adds to the response
elevation limit queue.

**Is the old record gone for good?** No. The previous version is in ArchiveVersion, and the previous values of changed
Archive Keys in ArchiveKeyVersion, until the retention purge or an erasure removes them with the record. Nothing in the
platform reads them back, so recovery is by hand.

**Can another tenant's records be touched?** No. Every call is limited to the caller's own tenant, and the engine reads
only the archive of the model of the filter.

**Will it run while the platform is held?** A run parks between records while the platform is held, and a request made
then waits.

### Fears that are founded

**Will it lower the decision recorded for a transaction by leaving a rule out?** No. A rule that is not marked Enable
reprocessing keeps the outcome it recorded, and the elevation, count and prevailing rule are recomputed over those and
the rules evaluated again. A marked rule that no longer matches lowers the elevation only by its own contribution, and
where a kept rule has been edited since the transaction was archived the archived elevation is kept as a floor. A
decision can still rise, where a marked rule now matches, and can fall where a marked rule no longer does. The original
is in ArchiveVersion.

**Can it slow or affect live traffic?** It can slow it. A replay runs at full speed in the same engine, and competes
with live traffic for the database and the cache. It no longer adds to the counters or the response elevation limit of
the model, or calls the adaptation endpoints. Run it at a quiet time, and narrowly.

**Are the abstraction values afterwards the ones the transaction originally had?** Not always. Where the cache still
covers the window of a rule it is recomputed, and may differ for the cache is as it is today. Where it does not, the
archived value is kept and the row is counted as partial history, in the engine log. A rule written after the
transaction was archived has no archived value, so a value computed over partial history is written and counted.

**Can I see what it changed?** Not on a page. Records carry the last run that rewrote them, and the earlier version of
each is in ArchiveVersion. See [Reprocessing After a Run](ReprocessingAfterARun/index.html).

**Can I undo it?** There is no action for it. The data needed is kept, and a person with access to the database can put
records back from it, within the limits set out in [Reprocessing After a Run](ReprocessingAfterARun/index.html).

**What if it stops half way?** The records before the stop stay rewritten. A run that is interrupted by a shutdown, a
crash or an edit of the filter starts again from the beginning, writing another version row for each record it rewrites
again, and with a sample below 100 the second pass draws a different sample. A run that fails stays at Failed and no
reason is shown on the instance. A record whose value no longer converts to its field's type does not fail the run: it
is one record in error.

**Can two runs collide?** Yes. A filter has at most one uncompleted request, but two filters of one model can each have
one, and they can run at the same time.

{% comment %}SHOT id=reprocessing-hub-card
     route=/models
     steps=open-default-model, scroll-to:Reprocessing
     frame=page
     state=the Reprocessing hub card of the default model listing one Reprocessing Filter with its name, whether it is Active, its sample and its window
     conveys=Reprocessing Filters are listed on the hub card of the model, and a run is requested of one of them
     alt=The Reprocessing hub card of a model listing a single Reprocessing Filter with its name, its Active switch, its sample and its window{% endcomment %}

![The Reprocessing hub card of a model listing a single Reprocessing Filter with its name, its Active switch, its sample and its window](reprocessing-hub-card.png)

{% comment %}SHOT id=reprocessing-activation-rule-enable
     route=/models
     steps=open-default-model, open-hub:Activation Rules, open-row:VolumeThresholdByAccountId, scroll-to:Output and sampling
     frame=record
     state=the Output and sampling group of an Activation Rule showing the switch Enable reprocessing switched on
     conveys=the Activation Rules whose outcome a replay records are those flagged Enable reprocessing
     alt=The Output and sampling group of an Activation Rule record with the Enable reprocessing switch on{% endcomment %}

![The Output and sampling group of an Activation Rule record with the Enable reprocessing switch on](reprocessing-activation-rule-enable.png)

## Permissions and security

Three permissions govern reprocessing: 26, Read Write Reprocessing Rule, for the filters, 73, Trigger Reprocessing Run,
and 74, Stop or Delete Reprocessing Run. They are set out in [Reprocessing Instance](ReprocessingInstances/index.html).
Enable reprocessing is a change to an Activation Rule and needs permission 17. A Reprocessing Filter is not approved by
a second person, so the engine runs the rule of a filter as it was saved.
