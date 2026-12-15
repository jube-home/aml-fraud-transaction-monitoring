---
layout: default
title: Reprocessing Filters
nav_order: 2
parent: Reprocessing
grand_parent: Configuration
---

# Reprocessing Filters

Reprocessing can demand an overwhelming amount of data and it is extremely important that data be filtered as much as
possible. A run rewrites the archive record of every transaction the filter matches, recomputing its decision and
abstractions from today's configuration, and has no undo, so a filter should be as narrow as the question allows.
Read [Reprocessing](../index.html), and work through its checklist, before making a request of a filter.

A Reprocessing Filter, which the user interface and the API name a Reprocessing Rule, is both the filter and the
container for the reprocessing requests made of it. It specifies how far back in the Archive to read, what proportion of
the records to sample, and a rule that a sampled record must match before it is run through the model again.

## Where it lives

Navigate through the menu to Models, open the model, then the Reprocessing hub card. Creating, changing and deleting a
Reprocessing Filter follows the common manner described in [Child Objects](../../../Navigation/ChildObjects/index.html),
with two particulars:

* A Reprocessing Filter is not subject to approval, and the Approval section is not presented for it.
* A change to a Reprocessing Filter supersedes it rather than updating it in place, which is to say that the changed
  filter is given a new identifier. Saving a change, or deleting the filter, cancels any of its reprocessing requests
  that have not completed, as described in [Reprocessing Instance](../ReprocessingInstances/index.html).

{% comment %}SHOT id=reprocessing-filters-record
     route=/models
     steps=open-default-model, open-hub:Reprocessing, open-first-row
     frame=record
     state=a Reprocessing Filter named All Approved opened beneath the default model, showing the Identity group, the Rule group with a single condition in the Builder, and the Reprocessing group with the sample at 100, the value at 1 and the interval at Days
     conveys=a Reprocessing Filter is a rule over the payload together with a sample and a window counted back from the newest archived record
     alt=A Reprocessing Filter record showing its name and switches, a rule built in the Builder, and beneath it a sample slider, an interval value and a choice of Minutes, Hours, Days or Months{% endcomment %}

![A Reprocessing Filter record showing its name and switches, a rule built in the Builder, and beneath it a sample slider, an interval value and a choice of Minutes, Hours, Days or Months](reprocessing-filters-record.png)

## The rule

The rule is written in the Builder or the Coder, in the manner of other rules. The Rule constructor has the following
limited collections available for filtering:

| Name    | Description                                                                                                                                                                                                                                                                                                                                                                                                |
|---------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Payload | The fields created in the Request XPath page. The rule is tested against the archived payload, as the model defines it today. A record that passes is then run through the model again as if it were new, with the exceptions set out in [Reprocessing](../index.html): it creates no case or notification, and it does call HTTP Adaptation endpoints and the other external services of the model again. |

The rule returns True where the archived record is to be reprocessed, and only records that have first been sampled are
tested against it.

## Fields

The form is arranged in the groups Identity, Rule and Reprocessing, followed by the Audit group. The reprocessing filter
is comprised of the following parameters:

| Value                 | Description                                                                                                                                                                                             | Example                               |
|-----------------------|---------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|---------------------------------------|
| Name                  | The name of the Reprocessing Filter. Required, limited to 256 characters, and unique within the Model without regard to case.                                                                           | All Approved                          |
| Description           | Optional free text saying what the filter is for. Limited to 500 characters.                                                                                                                            | Every approved record of the last day |
| Active                | Whether requests made of the filter are picked up by the reprocessing task. Active is off for a new Reprocessing Filter and must be switched on, as a request of an inactive filter is never allocated. | True                                  |
| Locked                | Whether the filter is protected from change. Off for a new filter.                                                                                                                                      | False                                 |
| Priority              | The relative order in which waiting requests are picked up for a model, where the request of the filter with the lower value is picked up first.                                                        | 0                                     |
| Rule                  | The rule, in the Builder or the Coder, as above.                                                                                                                                                        |                                       |
| Reprocessing sample   | The percentage of sampling to take place in the reprocessing, from 0% (nothing) to 100% (everything). It is 100 for a new filter.                                                                       | 100                                   |
| Reprocessing value    | The date interval value to subtract from the newest archived reference date to arrive at a threshold to process data from.                                                                              | 1                                     |
| Reprocessing interval | The date interval type to subtract from the newest archived reference date to arrive at a threshold to process data from: Minutes, Hours, Days or Months. It is Days for a new filter.                  | Days                                  |

The interval is counted back from the newest reference date in the model's archive, not from today. The largest
Reprocessing value is 100 years in any unit, being 52,560,000 Minutes, 876,000 Hours, 36,500 Days or 1,200 Months. A
value of 0, which is what a new filter shows until it is changed, reaches only the records at the newest reference date.
A broad window, with a rule that matches everything, is the most expensive request that can be made: nothing in the
platform bounds it, previews it, asks for confirmation or limits its pace. In the API the interval type is given as a
letter, being Minutes (n), Hours (h), Days (d) or Months (m). The engine also understands Seconds (s) and Years (y), yet
they are not offered by the form and cannot be saved.

## Validation

A Reprocessing Filter is validated in the server, and is rejected where:

* The Name is empty, longer than 256 characters, or already in use within the Model, or the Description is longer than
  500 characters.
* The Priority is negative.
* The rule of the surface selected, Builder or Coder, is empty or longer than 65,536 characters. Only the rule of the
  surface selected is required.
* The Reprocessing sample is not between 0 and 100.
* The Reprocessing value is negative, or beyond the largest value permitted for the interval type.
* The Reprocessing interval is not one of the four offered.

## How many records will it reach

The platform does not tell you before a run starts. After the request is picked up, the Available Count of the instance
settles when the status reaches Initial Count, but it counts every archived record of the model from the start of the
window, and not the records that the sample and the rule will match. Matched Count is known only as the run proceeds. To
estimate the number beforehand, use the same condition as the Which transactions filter of
a [Backtest](../../Models/Backtest/index.html), which reads the archive and writes nothing, or count the archive by a
query through the reporting connection.

## Example

A narrow filter, to reprocess the transactions of one customer in the seven days leading up to the newest record, in
full, would be completed as follows:

| Value                 | Example                                                                 |
|-----------------------|-------------------------------------------------------------------------|
| Name                  | CustomerC1042LastWeek                                                   |
| Description           | Every record of customer C1042 in the last seven days                   |
| Active                | True                                                                    |
| Locked                | False                                                                   |
| Rule                  | A condition upon the Payload that the customer identifier equals C1042. |
| Reprocessing sample   | 100                                                                     |
| Reprocessing value    | 7                                                                       |
| Reprocessing interval | Days                                                                    |

The filter is deliberately not the broad example of a rule that returns True over a long window. That would replay every
record in the window, recomputing the decision and abstractions of each from today's configuration, and is the case most
likely to do harm. A filter must be Active before a request is made of it, and saving a change to the filter cancels any
of its requests that have not completed, including one that is running.

Upon the filter being created, its collection of reprocessing requests is empty, and a request is made of it as
described in [Reprocessing Instance](../ReprocessingInstances/index.html).

## Permissions and security

Creating, changing and deleting a Reprocessing Filter, including validating, parsing, testing and building its rule,
requires permission 26, Read Write Reprocessing Rule. Reading the filters is allowed to a role holding any one of
permission 26, permission 73, Trigger Reprocessing Run, or permission 74, Stop or Delete Reprocessing Run, such that a
role that may only trigger a run can see the filter it is triggering. The Models menu item is presented to a role
holding any one of the three.
