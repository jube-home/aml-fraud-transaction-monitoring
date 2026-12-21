---
layout: default
title: Reprocessing After a Run
nav_order: 4
parent: Reprocessing
grand_parent: Configuration
---

# Reprocessing After a Run

This page is for the time after a [Reprocessing Instance](../ReprocessingInstances/index.html) has finished, has
stopped, or has failed. It says what each outcome means, how to find the records a run rewrote and what they held
before, and what is repeated when a run starts again. There is no page, report or action in the platform for any of it,
and what is described here is done with queries and by hand.

## What Completed means

Completed means that every record the filter matched in the window was rewritten, other than those counted as errors. It
does not mean that every value written is faithful to the transaction as it was. Abstraction values are those of the
cache as it is today, and the recorded elevation comes from the Activation Rules marked Enable reprocessing alone. Tags,
counter values, HTTP Adaptation values, payload fields the model no longer defines and the created date are
kept. [Reprocessing](../index.html) sets out each of them. Read the Error Count too: it is the only count of records
that were not rewritten.

## Finding the records a run changed

The archive record of a transaction carries the identifier of the last reprocessing request that rewrote it, in the
column `EntityAnalysisModelsReprocessingRuleInstanceId` of the Archive table, together with its `Version`, which is
raised by one with each rewrite. The identifier of the request is the Id of the instance, which the API and the instance
record show. The column holds only the last run, so a record rewritten by two runs names the second.

The records one run rewrote are read by a query such as the following, which can be run through the reporting
connection, or by Ask Jooby through its SQL tool, where the caller holds the permission that reading the archive tables
needs:

```sql
SELECT "EntityAnalysisModelInstanceEntryGuid", "ReferenceDate", "Version", "ResponseElevation"
FROM "Archive"
WHERE "EntityAnalysisModelsReprocessingRuleInstanceId" = 42;
```

The state of a record before it was rewritten is held in ArchiveVersion, which has one row for each rewrite, with the
same columns as the Archive record at the time, including its `Json`, `ResponseElevation`, `ActivationRuleCount` and
`Version`. The newest ArchiveVersion row of a record, by `Version`, is what the record held before its latest rewrite,
and the `EntityAnalysisModelsReprocessingRuleInstanceId` on it is the run that had rewritten it before that, if any:

```sql
SELECT "Version", "ResponseElevation", "ActivationRuleCount", "CreatedDate", "Json"
FROM "ArchiveVersion"
WHERE "EntityAnalysisModelInstanceEntryGuid" = '00000000-0000-0000-0000-000000000000'
ORDER BY "Version" DESC;
```

The Archive Keys are held in the same way. A key whose value changed has its earlier value in ArchiveKeyVersion. A key
that the rewritten transaction no longer produced is not removed but marked deleted, with the deleted user
`ArchiveKeyReplace`, and it keeps its value. ArchiveKey and ArchiveKeyVersion carry the same column naming the run.

The platform does not show the difference between the two. Comparing the earlier and the later `Json` is a matter for a
person with the queries to do so.

Where `ReportConnectionString` is set, a run reads the archive through it, and the reporting database may be a read
replica. A replica that lags behind the main database may give a run records that have since changed, so that it
rewrites a record from stale data; this has not been confirmed by test, and it is a reason to keep the replica in step
before a run.

## An interrupted run

A run that is interrupted does not resume where it stopped. It goes back to Not Allocated and starts again from the
beginning of its window, with a new snapshot of the archive and a new random sample, and the records of the first pass
stay rewritten.

| Interruption                                       | What happens                                                                                                                                                                                  |
|----------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The service is stopped, or the engine is cancelled | The request goes back to Not Allocated, and starts again when the service is next up.                                                                                                         |
| A crash                                            | A request showing Allocated, Initial Count or Processing, with no progress written for 30 minutes, is treated as abandoned and goes back to Not Allocated.                                    |
| The filter is edited or deleted                    | The uncompleted requests of the filter are deleted. A running one stops within one record, once progress is next written, which is at least every 10 seconds, and a waiting one never starts. |
| The instance is deleted                            | The run stops in the same way, and is not marked Completed.                                                                                                                                   |
| The instance is updated through the API            | The instance is replaced with a copy that is Not Allocated, and a request that was running restarts. For up to one progress interval, the two copies may overlap.                             |

What is repeated by starting again is every record the first pass had already rewritten:

* Another version row is written to ArchiveVersion for each, and the version of the record is raised again.
* Where the sample is below 100, the second pass draws a different sample. The records rewritten by the two passes
  together are the union of two different samples, which is not the records either pass would have rewritten alone.

What is not repeated is anything a replay never does: no case, notification, webhook, hold, process, counter increment,
HTTP Adaptation call or AMQP message is made by either pass.

## A failed run

A run that fails shows the status Failed and stays there. A new request can then be made of the filter. The instance
does not show a reason or a count of what was done before the failure, other than its counts.

The reason is written to the server log of the engine, and kept as the last error of the reprocessing background job in
the background job performance counters described
in [Performance Counter Balance](../../Administration/PerformanceCounterBalance/index.html). The last error is a fixed
sentence, never the text of an exception or of the database, so the engine log is where the detail is.

The most common cause of a failure part way is a field whose data type has changed. The engine converts the fields of
the archived payload to the data type they have now, and one archived value that cannot be converted, such as 12.50 in a
field that is now a whole number, is one record in error: it is counted in Error Count, the record is left exactly as it
was, no version row is written, and the run completes. The engine log names the record and the field, and not the value.

Other causes are a filter rule that does not parse or compile, an interval that is not valid, and an unexpected error in
the model.

## A run that never starts

A request stays at Not Allocated for one of the following reasons:

* The filter is not Active. A request of an inactive filter is never allocated, and as it is uncompleted it blocks any
  further request of that filter. The same is true of a filter of a model that is inactive or deleted.
* The model is not started in the engine.
* The platform is held, which is accepted and waits for the hold to be lifted.
* The engine is not running reprocessing, which is the Environment Variable `EnableReprocessing` set to False.
* The request is queued behind others for the model. With `ReprocessingThreads` at its default of 1, the requests of a
  node are taken one at a time, in the order of the Priority of their filters.
* An earlier request of the filter has not completed. Delete it, or wait for it to complete or fail.

## Putting a record back

There is no action that reverts a run. The data a reversal needs is kept, in ArchiveVersion and ArchiveKeyVersion, until
the record is purged by retention or erased. Putting records back is therefore done by hand, by a person with access to
the database and the standing to change archived records, and the following limits apply:

* The application's own database role has no delete right, so the Archive Keys that a run retired are revived by
  clearing the deletion, and not by inserting again.
* A record changed since the run, by a hold being placed or released, by a tag being added or removed, or by a later
  run, would have that change overwritten by a restore from the version table. Check the version of the record against
  the version the run wrote before restoring it.
* The tags held inside the archived JSON were kept by the run and are restored with the JSON. The ArchiveTag table was
  not changed by the run and needs no restoring.
* A record the run found already equal to its replay, or that matched no Gateway Rule, was not written and has no
  version row. Its last rewritten date is null if no run has ever rewritten it.
* The case snapshot of a transaction was not changed by the run.
* Abstraction values restored this way are the ones the transaction originally had, and nothing else in the platform,
  such as the live counters of the model, is restored. Counter values were kept by the run.
* A run has no effect outside the archive that could need recalling, as it makes no HTTP Adaptation call, publishes no
  AMQP message and makes no remote lookup. The HTTP Adaptation values were kept by the run.

The platform does not test a manual restore, and it is best rehearsed on a copy of the database first.
