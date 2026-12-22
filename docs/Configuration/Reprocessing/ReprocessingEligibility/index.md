---
layout: default
title: Reprocessing Eligibility
nav_order: 1
parent: Reprocessing
grand_parent: Configuration
---

# Reprocessing Eligibility

Eligibility is the one switch on an Activation Rule, Enable reprocessing, that decides whether the rule is evaluated
again when a transaction is replayed by [Reprocessing](../index.html). Only the rules that are marked are evaluated. A
rule that is not marked is not evaluated: the outcome it recorded when the transaction was first processed is kept, and
the decision stored on the record is worked out again over the rules kept and the rules evaluated together, so a replay
never lowers a recorded decision by leaving a rule out.

Reprocessing is computationally expensive and should not be used in place of a forward only transaction or event
methodology. A common use case is an extremely targeted specification, such as a particular high risk client or customer
subset. The load of a run is reduced by the filtering of the records themselves, described
in [Reprocessing Filters](../ReprocessingFilters/index.html), and by leaving the other rules unmarked, which also keeps
what they recorded.

## Where it lives

Eligibility is a property of the Activation Rule. Navigate through the menu to Models, open the model, then the
Activation Rules hub card, and open the Activation Rule, for example Volume1DayUSDForIPOver100 in the default model. The
switch Enable reprocessing is in the group Output and Sampling.

| Value               | Description                                                                                                                                                                                  | Example |
|---------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------|
| Enable reprocessing | Whether the Activation Rule is evaluated again when a transaction is replayed by reprocessing. A rule that is not marked keeps the outcome it recorded. It is off for a new Activation Rule. | True    |

To set a rule to be eligible for reprocessing, it is a simple matter of switching Enable reprocessing on and saving the
Activation Rule, which creates a version in the common manner described
in [Child Objects](../../../Navigation/ChildObjects/index.html).

Reprocessing relies upon the Activation Rule configuration as it stands in the engine. It follows that the change must
be approved before it has any effect upon reprocessing, whereupon it is taken up by the engine at its next cycle, and no
explicit synchronisation is required.

By way of example, suppose a new Activation Rule has been written to catch a pattern that came to light last week, and
the question is which of last week's transactions it would have caught. Enable reprocessing is switched on for that rule
alone and the change approved, a [Reprocessing Filter](../ReprocessingFilters/index.html) is created with a window of
seven days, and a run is requested. Each archived transaction of the week that the filter matches is then passed through
the model again. Only the new rule is evaluated. Every other rule keeps what it recorded for the transaction, and the
archived record of each transaction is rewritten with the new rule's outcome added to theirs. No case is created and no
notification sent, and the other effects described in [Reprocessing](../index.html) apply.

{% comment %}SHOT id=reprocessing-eligibility-output-and-sampling
     route=/models
     steps=open-default-model, open-hub:Activation Rules, open-row:VolumeThresholdByAccountId, scroll-to:Output and sampling
     frame=record
     state=the VolumeThresholdByAccountId Activation Rule of the default model scrolled to the Output and sampling group of its form, showing the Activation sample slider and the switches Visible, Shadow, Enable reprocessing, Archive Key and Response payload, of which Visible, Enable reprocessing and Response payload are switched on, with the Activity, Audit and Approval sections beneath
     conveys=eligibility for reprocessing is one switch among the output switches of the Activation Rule
     alt=The Output and sampling group of an Activation Rule record showing the Activation sample slider and the switches Visible, Shadow, Enable reprocessing, Archive Key and Response payload, with Enable reprocessing switched on, above the Approval section{% endcomment %}

![The Output and sampling group of an Activation Rule record showing the Activation sample slider and the switches Visible, Shadow, Enable reprocessing, Archive Key and Response payload, with Enable reprocessing switched on, above the Approval section](reprocessing-eligibility-output-and-sampling.png)

## Behaviour

Reprocessing jobs are responsible for fetching data from the Archive table, filtering and performing model invocation
for each event returned.

When reprocessing takes place, model invocation is almost exactly the same as if it were being called real-time, and on
a similar one by one basis in order of transaction processing date. The stage by stage account is
in [Reprocessing](../index.html). This page covers what Enable reprocessing does to Activation Rules.

### What the switch does

On a replay the Activation Rules of the model are taken in their priority order, and the Activation sample is not
applied to any of them.

* A rule marked Enable reprocessing is evaluated again, as it would be on a live transaction. If it matches, it is
  written into the activations of the rewritten transaction and contributes its response elevation, its place in the
  activation count and its candidacy as the prevailing rule. If it does not match, it is not in the rewritten
  transaction.
* A rule that is not marked is not evaluated. If the archived transaction lists it as activated, that activation is kept
  as it was archived, with its visible and forced flags, and it contributes to the decision as set out below. It still
  writes its Archive Key, where Archive Key is on for the rule. If the archived transaction does not list it, the rule
  stays absent: a rule that would match today but did not then is not added, and a rule written after the transaction
  was archived has no outcome to keep.
* A rule that has been deleted, or switched off, since the transaction was archived is no longer part of the model, but
  its archived activation is kept, with a place in the count, and the archived elevation is kept as a floor, as set out
  below. Where it was the prevailing rule, it stays the prevailing rule, as its place in the priority order is no longer
  known and keeping it changes the record least. The replay chooses to keep it, so that a decision it can no longer
  reproduce is not lost.
* The effects of a kept activation stay suppressed with all the rest: no case, notification, webhook, hold, process, TTL
  Counter increment or counter of the rule.

The response elevation, the activation count and the prevailing Activation Rule held in the archive are then recomputed
over the rules kept and the rules evaluated together, by the same rule a live transaction uses, which is that the
highest elevation prevails and, among visible activations, the last in priority order is the prevailing rule.

The archive does not record what each rule contributed. It records, for each rule, only that it activated and whether it
was visible and forced, and for the transaction as a whole the one elevation that prevailed, with its colours and
content, the count and the prevailing rule. The replay therefore works out what a kept rule contributed from the rule as
it is now, but only where it can be sure the rule is the same: the rule must still exist, must not have been changed
since the transaction was archived (the date of its last change is not after the date the transaction was first
processed), and must not elevate more than the archived elevation. In that case its own elevation, content and colours
are used. Where the rule has changed, or has gone, or now elevates more than was recorded, what it contributed cannot be
known, and the replay keeps the archived elevation, content and colours as a floor. It never works out a lower decision
from a guess.

By way of example, suppose a transaction was declined with a response elevation of 5 by rule A, which is not marked
Enable reprocessing, and rule B is a new rule that is, with an elevation of 2, and matches the transaction. After a
replay the record lists A, which is kept, and B as activated, its response elevation is still 5, its count is 2, and, as
B comes later in priority order, its prevailing rule is B. The decline is still recorded, and had B not matched the
transaction the record would have read as it did before. Suppose instead that A is marked, no longer matches, and B,
which is not marked, activated with an elevation of 2 when the transaction was archived and has not been edited since.
The replay removes A from the record and keeps B, so the elevation falls from 5 to 2: it is lowered by A's own
contribution and by no more. Had B been edited since the transaction was archived, the replay could not know what B
contributed, and would keep the 5 as a floor, so the elevation would not fall at all.

Two limits follow. A rule that was activated but suppressed when the transaction was first processed, for example by an
override or the response elevation limit, is shown in the archive as activated all the same, and is kept and counted as
one that was not suppressed. And the Archive Key of a rule that has been deleted is retired by the replay as the rule is
no longer there to say that the key is on.

An Inline Script that cancels the evaluation of Activation Rules, such as the demonstration example Event example:
Activation Rule Skip, cancels the rules that are evaluated, which is to say the marked rules, and does not cancel the
outcomes that are kept. A replay of a model that uses it for every rule therefore keeps the recorded activations of the
rules that are not marked, and no longer clears them.

The switch is off for a new Activation Rule.

### The cache

Reprocessing takes its data from the archive and reads the cache. A replayed transaction does not re-add its payload to
the cache, does not move the latest reference date, does not read or increment TTL counters, does not claim the
idempotency keys used by case creation and notifications, and does not write the Search Key journals. A replay does not
write the sanctions cache either, although it reads it, so a cached screening that has not yet expired may be used
instead of a new one.

While the transaction is sourced from the Archive, the transaction is replayed through the invoke engine on the same
basis as a real-time transaction, and abstraction values are read from the cache as it is now, and not as it was at the
reference date of the transaction. TTL counter values are not read from the cache at all: the values the transaction was
given are kept.

An Abstraction Rule is recomputed only where the cache still covers its window. The replay tests that for each rule, on
the journal of its search key. The window is not covered, and the row is counted as having partial history, where any of
the following is true:

* The cache no longer holds the transaction itself in the journal of the search key, which shows that the cache has been
  emptied or expired past it.
* The window of the rule starts before the oldest history the cache keeps, which is the cache time to live of the model
  counted back from the newest reference date the cache has seen.
* The journal read came back at its limit, which is the lower of the fetch limit of the model and of the search key, and
  its oldest entry is newer than the start of the window, so older entries in the window were not read.

A rule whose value is read from a cache of its own, a cached search key, is never recomputed on a replay, because the
cache holds only today's value for it. A model with the entity cache switched off has nothing to compute a history rule
from. In all of these cases, and where the search key is no longer in the transaction, an archived value is kept, and
the row is counted as partial history. A rule with no archived value, which is to say a rule written after the
transaction was archived, has nothing to keep: the recomputed value is written, which may be lower than the true value
or zero, and the row is counted as partial history all the same, so the value should be read with that in mind. A rule
with no search key is worked out from the transaction alone, is always recomputed, and never counts as partial history.
Abstraction Calculations are then worked out over the values that were used, whether kept or recomputed. The count is
shown with the figures of the run in the engine log, and is not yet held on the instance. Care must still be taken to
ensure that the time frames of eligibility in the cache exceed that filtered from the archive.
See [Reprocessing](../index.html#ttl-counters-and-idempotency) for the counters.

### What is suppressed on a replay

The following side effects are suppressed on a replay, and each is checked by a test:

* Cache writes, including the sanctions cache.
* TTL counter reads and increments.
* The activation watcher.
* Case creation, which is to say a replay never creates a case.
* Response elevation stamping and dispatch (holds, notifications and webhooks).
* The message queues.
* HTTP Adaptation calls, and with them the circuit breaker and retry state that live traffic shares.
* Publishing to AMQP, whatever `AMQP` is set to.
* The remote Svirfd lookup.
* The response elevation limit queue, the billing journal, and the counters and response time figures of the model, of
  its Gateway Rules and of its Activation Rules.

A replay screens sanctions and looks up Svirfd locally again, and does so as a live transaction does, apart from the
cache write. See [Reprocessing](../index.html).

### Archive Keys

A replay writes the Archive Keys of the transaction again from the rewritten record, including the keys of TTL Counters,
of HTTP Adaptations and of Inline Script properties. A TTL Counter key and an HTTP Adaptation key carry the values the
transaction was originally given, which the replay keeps, and an Inline Script property key stays while the rewritten
record holds the value. A key that the rewritten transaction no longer produces is retired by logical deletion, and
keeps its value. The page for [Archive Keys](../../Administration/ArchiveKeys/index.html) describes the keys themselves.

The archive record itself is updated in place when it differs, its previous version is kept, and its created date is not
changed.

## Permissions and security

Switching Enable reprocessing is a change to the Activation Rule, and requires permission 17, Read Write Activation
Rule. The permissions governing the filters and the runs themselves are set out
in [Reprocessing Instance](../ReprocessingInstances/index.html).
