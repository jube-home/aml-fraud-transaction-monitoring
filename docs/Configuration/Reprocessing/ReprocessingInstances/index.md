---
layout: default
title: Reprocessing Instance
nav_order: 3
parent: Reprocessing
grand_parent: Configuration
---

# Reprocessing Instance

A reprocessing request, henceforth an instance, is an entry made in the database requesting that the engine perform
reprocessing as per the specification of a [Reprocessing Filter](../ReprocessingFilters/index.html). The filter is the
container for its instances, and it must be available, and Active, before a request is made of it. A request of an
inactive filter, or of a filter of a model that is not started, is accepted and then waits for ever, and as it is
uncompleted it blocks any further request of that filter, which is refused as a conflict.

A run rewrites archived records and has effects outside the archive. Read [Reprocessing](../index.html), and work
through its checklist, before making a request.

Only one uncompleted reprocessing request may exist for a filter at any given point in time, and a new request cannot be
created until any unprocessed request moves to a Completed or Failed state. A second request for a filter that already
has an uncompleted one is refused as a conflict. The limit is for each filter and not for each model: two filters of one
model can each have a request that runs at the same time, and so can two engine nodes, in which case the requests
rewrite overlapping records and the last writer wins for each.

## Where it lives

On the form of a saved Reprocessing Filter the hub card Reprocessing Instances lists the instances of the filter, with
the columns Status, Created Date, Reference Date, Started Date and the counts. Opening a row shows the instance read
only, and Delete removes it, which will also stop it. The list does not refresh itself: reload it to see progress.

A request is not made from the page. New opens a form that has nothing to enter, and the button that would create the
request stays disabled, so a request is made through the API, or through the Ask Jooby agent that authors reprocessing
instances, which asks for the confirmation of a write before it acts. The page lists the instances and stops them, and
it does not start them. Nothing before a request counts the records it will reach, restates the window, or asks the user
to confirm.

{% comment %}SHOT id=reprocessing-instances-list
     route=/models
     steps=open-default-model, open-hub:Reprocessing, open-first-row, open-hub:Reprocessing Instances
     frame=page
     state=the Reprocessing Instances card of a saved Reprocessing Filter, listing the instances of the filter with their Status, Created Date, Reference Date, Started Date and counts, and the New button
     conveys=the instances of a filter are listed on the filter itself, and New opens a form that cannot create a request
     alt=The Reprocessing Instances list of a Reprocessing Filter with a row for each of its three instances showing its status, created, started and reference dates and its counts, an Open button on each, and a New button{% endcomment %}

![The Reprocessing Instances list of a Reprocessing Filter with a row for each of its three instances showing its status, created, started and reference dates and its counts, an Open button on each, and a New button](reprocessing-instances-list.png)

The same is done through the API, or through the Ask Jooby tool for the same purpose. A request is made by posting the
identifier of the filter, every other value being assigned by the server:

```http
POST https://localhost:5001/api/EntityAnalysisModelReprocessingRuleInstance/ByExistingUpdateUncompleted
Content-Type: application/json

{
  "entityAnalysisModelReprocessingRuleId": 1
}
```

The instance is created in the status Not Allocated, with no more to enter, and is refused as a conflict where the
filter already has an uncompleted instance. The instances of a filter are read by
`GET /api/EntityAnalysisModelReprocessingRuleInstance/ByEntityAnalysisModelReprocessingId?entityAnalysisModelReprocessingId=1`,
the query string parameter holding the identifier of the filter, or by
`GET /api/EntityAnalysisModelReprocessingRuleInstance/ByEntityAnalysisModelReprocessingId/1`, which is the route the hub
card uses, a single instance by `GET /api/EntityAnalysisModelReprocessingRuleInstance/{id}`, and an instance is deleted,
which will also stop it, by `DELETE /api/EntityAnalysisModelReprocessingRuleInstance/{id}`.

{% comment %}SHOT id=reprocessing-instance-record
     route=/models
     steps=open-default-model, open-hub:Reprocessing, open-first-row, open-hub:Reprocessing Instances, open-first-row
     frame=record
     state=a Reprocessing Instance opened read only, showing its Status, its dates and the counts Available, Sampled, Matched, Processed and Error
     conveys=an instance shows its status and its funnel of counts, and has nothing to enter
     alt=A Reprocessing Instance opened read only, showing its status, created, started, reference and completed dates, and its available, sampled, matched, processed and error counts{% endcomment %}

## Status

The reprocessing job has the following processing steps:

| Name          | Description                                                                                                                                                                                                                                                                                                                                        |
|---------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Not Allocated | The request has not been picked up by the reprocessing engine.                                                                                                                                                                                                                                                                                     |
| Allocated     | The request has been picked up by the reprocessing engine.                                                                                                                                                                                                                                                                                         |
| Initial Count | The initial count has been completed, to establish created date range and universe of records.                                                                                                                                                                                                                                                     |
| Processing    | The request has begun processing data.                                                                                                                                                                                                                                                                                                             |
| Completed     | The request has completed.                                                                                                                                                                                                                                                                                                                         |
| Failed        | The request could not run: the filter rule does not parse or compile, its interval is not valid, or an unexpected error stopped it. A new request can be created. No reason is shown on the instance, and the records of the pages written before the failure stay rewritten. See [Reprocessing After a Run](../ReprocessingAfterARun/index.html). |

In the list and the record of an instance the status is shown by its name. In the API the status is returned as a
number, from 0 for Not Allocated through to 4 for Completed and 5 for Failed. Where more than one request is waiting for
a model, that of the filter with the lowest Priority is picked up first.

## Fields

The instance is updated as reprocessing takes place, and has the following values, all of which are assigned by the
server:

| Name            | Description                                                                                                                                                                                                                                                                                                        |
|-----------------|--------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Status          | The current status of the reprocessing job.                                                                                                                                                                                                                                                                        |
| Created Date    | The date and time the reprocessing request was created.                                                                                                                                                                                                                                                            |
| Started Date    | The date and time the reprocessing engine started working the request, being empty until it is allocated.                                                                                                                                                                                                          |
| Reference Date  | The current date and time being processed in that moment. This is the reference date specified in the model.                                                                                                                                                                                                       |
| Available Count | The total number of records in the universe as brought back during the initial counts.                                                                                                                                                                                                                             |
| Sampled Count   | The total number of records that have been sampled for the purposes of reprocessing.                                                                                                                                                                                                                               |
| Matched Count   | The total number of records that have been matched (after being sampled) for the purposes of reprocessing. Of these, a record whose rewrite equals what it already holds, and a record that matches no Gateway Rule on the replay, are left as they were and counted by the run but not yet shown on the instance. |
| Processed Count | The total number of records reprocessed so far.                                                                                                                                                                                                                                                                    |
| Completed Date  | The date and time that the job completed.                                                                                                                                                                                                                                                                          |
| Error Count     | The number of records in error observed during reprocessing: a record whose rule or re-run fails, a page of records whose archive write fails, and a record deleted from the archive before it could be written.                                                                                                   |

The counts are read as a funnel, each being drawn from the one before. By way of example, suppose a filter with a
Reprocessing sample of 50, a window of one day and a rule matching payments above a certain amount, requested of a model
whose archive holds 280 records in that window. The Available Count settles at 280 upon the status reaching Initial
Count. As the status moves to Processing the Sampled Count rises towards about 140, being half of the records, and the
Matched Count towards however many of those the rule returns True for, say 37, each of which is run through the model
again and, where the result differs, written back to the archive. The Reference Date advances from the oldest record of
the window to the newest as the run proceeds, which is the plainest sign of progress, and the Error Count remains at 0
unless a record fails. Upon Completed, the 37 archived records carry the results of the model as it is configured now,
each that differed at a version one higher than before, and the remaining 243 are untouched.

The Available Count is the number of archived records of the model from the start of the window, and is not the number
that the sample and the rule will match. Each record rewritten carries more than the results of the rule:
see [what a replay changes](../index.html). The 243 untouched records in the example keep their earlier values.

Upon the status reaching Completed it can be seen that the reprocessing job has finished, which will allow a new
reprocessing request to be created for the filter.

## How reprocessing reads and updates the archive

The manner in which a request is carried out is as follows:

| Aspect                          | Behaviour                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
|---------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| The window                      | The newest reference date in the model's archive is found, and the filter's interval is counted back from it. Every archived record from that start up to and including the newest reference date is read.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
| Records archived during the run | Only records archived before the request started are read. Transactions that arrive while reprocessing runs are not picked up, so the run has a fixed end.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
| The order                       | Records are read oldest first, by reference date and then by entry, a page at a time (`ReprocessingBulkLimit` records per page). Each page continues exactly after the last record of the one before, so every record in the window is read once, however many records share a reference date, and a later page is read as quickly as an early one.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| The sample                      | The filter's sample is a percentage: 100 considers every record, 50 about half, 0 none.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| What happens to a match         | A sampled record that the filter rule matches is run through the model again, which calls no HTTP Adaptation endpoint and publishes nothing to AMQP, as set out in [Reprocessing](../index.html). The new results of a page's matches are then written to the archive together, in one transaction: each record that differs is updated in place, its previous version is kept in the archive's version history (ArchiveVersion), its version is increased, its created date is kept, its last rewritten date is set, and it is stamped with the reprocessing request. A record that equals its replay is not written. The stamp holds the last request only, and nothing in the platform shows the version history. Only archive keys whose value changed are rewritten (with a version kept); keys the new result no longer produces are removed, for that record only, and keys that did not change are left as they are. |
| Partial history                 | A record is counted as having partial history where the cache did not cover the window of an Abstraction Rule, so its archived value was kept, or, for a rule with no archived value, a value was computed over history the cache no longer holds. The count is in the engine log at the end of the run and is not yet held on the request. See [Reprocessing Eligibility](../ReprocessingEligibility/index.html).                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |
| The cache                       | Reprocessing does not write the payload cache. A transaction's cached payload, its search key journals and the latest transaction for each search key value belong to the transaction as it arrived, and a re-run changes none of them, so none are rewritten; neither are the latest reference date, TTL counters, the sanctions cache or the archive message queue. The cache's own record of which journals were read is updated. Abstractions are read as the cache is now, and counters keep the values they were given.                                                                                                                                                                                                                                                                                                                                                                                                |
| Errors                          | A record whose filter rule or re-run fails, or one that holds a value that does not convert to its field's data type, is counted in Error Count, not in Matched Count, and left exactly as it was, and the run carries on. If a page's archive write fails, or a matched record's archive row has been deleted in the meantime, those records are counted as errors too.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                     |
| Stopping                        | Deleting the request stops it within one record once the progress is next written (every 10 seconds); a deleted request stays deleted and is not marked completed.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                           |

## Interrupted runs, restart and removal

A request that is interrupted is not resumed. Starting again is not free: it writes another version row for every record
it rewrites again, and where the sample is below 100 draws a different sample, so the records rewritten by the two
passes together are not the records of either. Records already rewritten stay rewritten. Cases, notifications, outbound
calls and counters are not repeated, as a replay never makes or touches them. The detail is
in [Reprocessing After a Run](../ReprocessingAfterARun/index.html).

| Event                          | Behaviour                                                                                                                                                                                                                                                                                 |
|--------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Shutdown                       | If the service is stopped while a request is running, the request goes back to Not Allocated and starts again from the beginning of its window when the service is next up.                                                                                                               |
| Crash                          | A request that shows Allocated, Initial Count or Processing, and whose progress has not moved for 30 minutes, is treated as abandoned and goes back to Not Allocated. Progress is written at least every 10 seconds while records are being processed, so a live run is never taken over. |
| Unexpected error               | The request is marked Failed, not left running, so it does not block a new request for the filter.                                                                                                                                                                                        |
| Editing or deleting the filter | Saving a new version of a filter, or deleting it, deletes its uncompleted requests (a running one stops, a waiting one never starts). Completed and Failed requests are kept, and move to the new version.                                                                                |

The number of records read per page is set by the ReprocessingBulkLimit Environment Variable, which is 10,000 by
default. A value that is not a positive whole number falls back to 10,000 and anything above 100,000 is held at 100,000,
so memory use on a very large archive is bounded.

The 30 minutes is fixed in the engine and is not a setting.

The Completed and Failed requests of a filter are moved to the new version of the filter when it is saved, so the
history of a filter is kept across its edits and the instances listed for the new version are those of the old one that
had finished.

## Permissions and security

Three permissions govern reprocessing, for the purposes of allowing a role to run a filter without being allowed to
change it:

| Permission                      | Number | Allows                                                                                                                                                                                                                                                                                                                                                                                                                                |
|---------------------------------|--------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Read Write Reprocessing Rule    | 26     | Create, edit, delete, validate, parse, test and build the rule of a filter. Editing or deleting a rule supersedes it and cancels its uncompleted requests.                                                                                                                                                                                                                                                                            |
| Trigger Reprocessing Run        | 73     | Trigger a run (create a request, validate one, update one). Update is an operation of the API that the page does not offer, and it is not a way to edit a request: it replaces the request with a copy, which returns a request that is running to Not Allocated and so restarts it, and it can name any filter of the tenant, not only the one the request was made of, which sidesteps the one uncompleted request for each filter. |
| Stop or Delete Reprocessing Run | 74     | Delete a request, which stops it if it is running.                                                                                                                                                                                                                                                                                                                                                                                    |

Reading (list, open, and the SQL tables behind them) is allowed to a role holding any one of the three, so a role that
may only trigger can see the filters and the runs it is triggering. Roles that held 26 before the split were given 73
and 74 by the upgrade, so nothing they could do changed. Granting any of the three follows the same rule as every other
permission: a caller can only grant, or give a role carrying, a permission the caller holds.

Everything is limited to the caller's own tenant, and a request, its status, its counts and its dates are assigned by
the server, which is to say that values supplied by a client are ignored. A second request for a filter that already has
an uncompleted one is refused (conflict), through the API and through the Ask Jooby tool alike.

Starting a run is the effect of a write that is not governed by a second person, and a Reprocessing Filter is not
approved. A user holding permission 26 can therefore stop a run indirectly, by editing or deleting the rule it belongs
to, which deletes its uncompleted requests.
