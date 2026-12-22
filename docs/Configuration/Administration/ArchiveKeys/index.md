---
layout: default
title: Archive Keys
nav_order: 8
parent: Administration
grand_parent: Configuration
---

# Archive Keys

The Archive Keys view of a model shows which fields write Archive Keys, whether the history behind each of them has been
written, and how much room the Archive Keys take in the database. It is the one place to look when a lookup by an
Archive Key seems to be missing older transactions, when a field has just been made an Archive Key, or when the
ArchiveKey table is growing faster than expected.

It is worked from the model: open the model from Models and choose the Archive Keys tile. The view is available to the
landlord only. It lists the fields of that model, and beneath them, under All models (platform), the figures and the
storage, which are those of the database as a whole and are why they are not shown to a tenant. The address
`/administration/archive-keys` leads to Models. What each tenant needs to know about its own fields is shown on the
field itself and on the model, as described below.

## What the history is

When a field is made an Archive Key, which is the Archive Key switch described
in [Archive Keys and Indexing](../../../Navigation/ArchiveKey/index.html), its key is written for every transaction
processed from then on. Transactions that were archived before the switch was made have no key, and would not be found
by a lookup on it.

The platform writes that history itself, at two moments. On an upgrade from a version that did not write it, the upgrade
does it for every field already switched on, as described
in [Upgrading](../../../GettingStarted/Upgrading/index.html#archive-key-history); that needs PostgreSQL 16 or later when
there is history to write, and on a large archive it can take hours. After that, a background job does it for each field
made an Archive Key later: once the change is approved and every engine node has taken it up, the transactions already
archived for the model are read, in batches, and the key of the field is written for each. A key that is already there
is corrected if it differs from the archived transaction, and a value that cannot be converted to the type of the field
is counted and skipped. Nothing is deleted. The work is paced so that it leaves room for the engine and the archiver, it
carries on from where it stopped if a node is restarted, and several fields approved together share one pass over the
archive.

Reprocessing a transaction writes its keys again from the values it puts in the rewritten transaction, so after
reprocessing every key, including those of a TTL Counter, of an HTTP Adaptation and of an Inline Script property, equals
what the transaction holds. A TTL Counter key and an HTTP Adaptation key carry the values the transaction was originally
given, which a replay keeps and does not read again. A key for a value the reprocessed transaction no longer holds is
retired. A record that a replay finds already equal to its replay is not written, and its keys are left as they are.

## Where it shows

| Where                                      | What it shows                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                       |
|--------------------------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| On the field, under the Archive Key switch | One quiet line: that keys are written for new transactions and the history follows once the change is approved and synchronised, or how far the history has got, or when it was written and how many keys it holds, or why it failed. Nothing is shown for a record that has not been saved. It is shown only for the kinds of field that write keys: Request XPath, Inline Function, Abstraction Rule, Abstraction Calculation, TTL Counter, HTTP Adaptation and Activation Rule. The properties of an Inline Script are switched on in the script itself and appear in this view. |
| On the model                               | An Archive Keys tile with the number of fields that write keys, how many have their history written, and a note of how many are in progress or have failed. For the landlord it opens this view of the model.                                                                                                                                                                                                                                                                                                                                                                       |
| In this view                               | The fields of the model, the state of the storage of the platform, and the action to write a history again.                                                                                                                                                                                                                                                                                                                                                                                                                                                                         |

{% comment %}SHOT id=administration-archive-keys-field-status
     route=/models
     steps=none
     frame=page
     state=a Request XPath record with the Archive Key switch on and the line beneath it saying the history was written, with its date and the number of keys
     conveys=the status of the history of a field is read under the switch that caused it, with no need to leave the record
     alt=A Request XPath record with the Archive Key switch on and a line beneath it saying History written with a date and a count of keys{% endcomment %}

![A Request XPath record with the Archive Key switch on and a line beneath it saying History written with a date and a count of keys](administration-archive-keys-field-status.png)

## The status beat

The first panel gives the headline figures, each read from the database catalogue without reading the keys themselves,
so the page is cheap to open on a very large table.

| Figure               | Meaning                                                                                                                                                                    |
|----------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Keys                 | The estimated number of Archive Keys across every tenant. It is an estimate and is not counted.                                                                            |
| Size                 | The size of the Archive Keys with their lookup structures.                                                                                                                 |
| Keys per transaction | The estimated number of keys for each archived transaction. A figure that is higher than the number of fields switched on points to a field that writes more than one key. |
| Dead rows            | The share of rows that are dead and await vacuum. A high share slows lookups.                                                                                              |

Beneath the figures is a table of what was found, most pressing first, with a priority, what each row is about, what was
found, what it means and what to do. When nothing was found the panel says so.

| Priority        | Meaning                                                                                               |
|-----------------|-------------------------------------------------------------------------------------------------------|
| Action needed   | Something is not working as it should, such as the unique index being missing or a field that failed. |
| Worth a look    | Nothing is broken, but there is a cost or a risk, such as stale statistics or many dead rows.         |
| For information | Nothing needs to be done.                                                                             |

An index that has not been read since the statistics of the database were last reset is usually for information: either
the filtered index of the same name ending in `_Partial` is read instead of it, or no lookup of that value type has been
made yet.

{% comment %}SHOT id=administration-archive-keys-page
     route=/models?path=EntityAnalysisModel:1,~archive-keys
     steps=none
     frame=page
     state=the Archive Keys view of a model as the landlord with the figures and an all-clear on top, a list of fields with at least one written, one in progress and one failed, and the storage section beneath
     conveys=the Archive Keys of a model are read beside it: its fields, then the figures, what needs attention and the storage of the platform
     alt=The Archive Keys view of a model with a list of fields with status badges and progress, then the figures, a table of what was found with its priority and a Storage section{% endcomment %}

![The Archive Keys view of a model with a list of fields with status badges and progress, then the figures, a table of what was found with its priority and a Storage section](administration-archive-keys-page.png)

## The fields

Each row is one field of the model that writes Archive Keys. Select Open to see it in full. The list can be narrowed to
one status. While any field is in progress the view looks again every few seconds, and otherwise every fifteen.

| Column                                                        | Meaning                                                                                                                                                                                 |
|---------------------------------------------------------------|-----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Tenant and Model                                              | Whose field it is.                                                                                                                                                                      |
| Key                                                           | The name of the key.                                                                                                                                                                    |
| Kind                                                          | The kind of field: Request XPath, Inline script, Inline function, Abstraction rule, Abstraction calculation, TTL counter, HTTP adaptation or Activation rule.                           |
| Status                                                        | Where the history has got, as below.                                                                                                                                                    |
| Progress                                                      | How far the walk has got, from the last archived record read over the highest to read.                                                                                                  |
| Read, With a value, Inserted, Corrected and Could not convert | The counts of the last walk: transactions read, those that carried a value for the field, keys written, keys corrected and values that could not be converted to the type of the field. |
| Requested by, Requested and Completed                         | Who asked for the history, when, and when it finished.                                                                                                                                  |

| Status                   | Meaning                                                                                                                                                                                            |
|--------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Awaiting synchronisation | The field is switched on and approved, but not every engine node that is alive has taken it up. It waits, because a node that has not taken it up is still archiving transactions without the key. |
| Queued                   | Every node has taken it up. It waits a settling period, so that transactions still in the archiver buffer when the last node synchronised are in the archive before it is read.                    |
| Writing history          | The walk is running. A walk that stops at its time budget, or when a node is restarted, carries on from where it stopped.                                                                          |
| History written          | Every archived transaction of the model has been read. A sample of the keys was compared with the archived transactions and the result is on the field.                                            |
| Failed                   | A batch could not be written. The field says why in a sentence, and the history may be requested again.                                                                                            |
| Retired                  | The field is no longer an Archive Key on any node. Its keys are left in the table, and switching it on again queues a new walk.                                                                    |

## A field

Opening a row shows the field in full: its tenant, model, key and kind, who requested the history and why, when it was
eligible, started and completed, the last time the walk reported itself alive, how many times it has run and the
position it has reached, the counts, and the result of the sample check. A sample that differs from the archived
transactions is stated in a sentence with its number, and the keys that differed were corrected.

{% comment %}SHOT id=administration-archive-keys-field
     route=/models?path=EntityAnalysisModel:1,~archive-keys
     steps=click:Open
     frame=page
     state=the record of one field with its status badge, Write history again, the facts and the counts
     conveys=one field shows exactly what the last walk did and offers to do it again
     alt=The record of an Archive Key field with a History written badge, a Write history again button, a list of facts and the counts of the last walk{% endcomment %}

![The record of an Archive Key field with a History written badge, a Write history again button, a list of facts and the counts of the last walk](administration-archive-keys-field.png)

### Write history again

Write history again is offered for a field whose history is written or has failed, and is greyed for every other status.
It asks for confirmation, then queues the field for another walk: every archived transaction of the model is read again
and its key written or corrected. Nothing is deleted, and transactions keep being keyed as they arrive. The field
returns to Queued and the page follows it until it is written.

Use it after a failure has been put right, or when a key is suspected of differing from the archived transaction. A
field that is queued, waiting or running cannot be requested again, and the server refuses the request with a message
saying so.

## Storage

The last panel is Storage. It lists each structure the database keeps on the Archive Keys, by the name it has in the
database, with its size, how many times it has been used since the statistics were last reset, whether it is unique,
whether it is valid and the filter that limits it. The lookups the platform uses are filtered to live keys. The platform
never removes an index, so where a database already had a lookup that was not filtered, the filtered one stands beside
it under the same name ending in `_Partial` and both are listed. A lookup shown as unfiltered with no filtered one
beside it is reported as needing a rebuild, and one that is not valid is not being used by the database at all.

Both lookups of such a pair take room and are maintained on every write. Removing the unfiltered one is work for a
database administrator, directly in the database and outside Jube, for example with `DROP INDEX CONCURRENTLY`. The same
is true of any index on the Archive table.

Beneath that is a grid of the most common key names with the share of keys and the estimated number of rows of each, ten
to a page, taken from the statistics of the database across every tenant. It is an estimate and is not counted, and the
size is per structure and cannot be attributed to a key.

{% comment %}SHOT id=administration-archive-keys-storage
     route=/models?path=EntityAnalysisModel:1,~archive-keys
     steps=none
     frame=page
     state=the Storage section with the structures listed by name with size, scans, unique, valid and filter, and the grid of the most common keys beneath
     conveys=how much room the Archive Keys take, and how the database reaches them, is read from the page without a query
     alt=The Storage section of the Archive Keys view with a list of structures and their sizes and beneath it a grid of the most common keys with their share and estimated rows{% endcomment %}

![The Storage section of the Archive Keys view with a list of structures and their sizes and beneath it a grid of the most common keys with their share and estimated rows](administration-archive-keys-storage.png)

## Permissions and security

The view, its storage figures and the request to write a history again are for the landlord only. A user of an ordinary
tenant is shown that the view is not available to them, and the server refuses the figures and the request for them. The
list of fields, the status of a field and the summary of a model are read with the permission to read models, and a
tenant sees only its own fields. No message of the database is ever shown: a failure is given as a sentence of the
platform.

Ask Jooby has four tools for the same data, held by the Postgres observability specialist: reading a field, listing the
fields, reading the figures and the storage, and requesting the history again. The request asks for confirmation, as
every change Ask Jooby makes does, and the figures and the request are for the landlord only.

## Environment Variables

| Variable                                 | Default | Meaning                                                                            |
|------------------------------------------|---------|------------------------------------------------------------------------------------|
| `EnableArchiveKeyReindex`                | True    | Whether this node writes the history of a field that has been made an Archive Key. |
| `WaitArchiveKeyReindex`                  | 30000   | Milliseconds between looks for a field waiting for its history to be written.      |
| `ArchiveKeyReindexBatchSize`             | 10000   | Archived transactions read and keyed in one batch.                                 |
| `ArchiveKeyReindexPauseMilliseconds`     | 100     | Milliseconds between two batches.                                                  |
| `ArchiveKeyReindexSettleSeconds`         | 600     | Seconds a field waits after every live node lists it, before its history is read.  |
| `ArchiveKeyReindexCycleSeconds`          | 60      | Seconds one cycle may spend walking before it stops and carries on in the next.    |
| `ArchiveKeyReindexCommandTimeoutSeconds` | 120     | Seconds one batch may run before it is abandoned and the field marked Failed.      |
