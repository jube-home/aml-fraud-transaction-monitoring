---
layout: default
title: First Responder
nav_order: 7
parent: Administration
grand_parent: Configuration
---

# First Responder

The First responder page answers one question quickly: over this period of time, is anything on the platform outside the
bounds it should be in. It does so with no language model. A report evaluates a catalogue of deterministic checks over a
window of time, each check reducing the stored platform metrics to a single value and comparing that value with a
threshold. Only the checks that match are kept, so a healthy platform produces a short report and an unhealthy one
produces a list of exactly what is wrong, each line with the number that makes it so.

The page is in the Platform hub of Administration, before Performance, and is available to the landlord only. It holds
no tenant data.

## What a check is

Every check is the same shape, which is what makes a report easy to read and to audit:

| Part                     | Meaning                                                                                                                                                                                                                                                  |
|--------------------------|----------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Check                    | A stable key, for example `Runtime.ThreadPoolQueueLengthMean`, with a title and a sentence on how its value is worked out and why it matters.                                                                                                            |
| Subject                  | What the value is about: a node, a background job on a node, a queue, a load balancer server or a probe target. A check is evaluated once for every subject found in the window, so a few dozen checks become many hundreds of evaluations on a cluster. |
| Value                    | The single number the stored samples of the window reduce to: a mean, a maximum, the latest state, a count or a share.                                                                                                                                   |
| Comparison and threshold | Above, below, at or above, or at or below a threshold. The value matches when the comparison holds.                                                                                                                                                      |
| Severity                 | Alert for a check with a reasoned, fixed threshold. Note is reserved for checks that compare a value with its own history.                                                                                                                               |

Where the platform already applies a threshold of its own, the check uses the same number, so a report agrees with the
warnings the platform writes to its log: a background job is failing at three failures in a row and stuck at ten minutes
in one cycle, a queue is deep at ten thousand items, and any dead row in the process outbox is a lost launch.

## The checks

| Family                     | What is checked                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                   |
|----------------------------|-------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| Runtime                    | Per node: work queueing for a thread pool thread (mean and peak), busy threads against cores, container CPU throttling, the share of time paused for garbage collection, CPU use against the cores or the container limit, container memory against its limit, and lock contention.                                                                                                                                                                                                                                                                                                                               |
| Background jobs            | Per job on each node: failures in a row, minutes inside one cycle, and the share of runs in the window that failed.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                               |
| Queues                     | Per queue on each node: depth, dropped items, the age of the oldest item, dead rows in the process outbox, an AMQP queue with messages and no consumer, and the share of the database connection pool in use.                                                                                                                                                                                                                                                                                                                                                                                                     |
| Proxy and network          | Per load balancer server: whether it is up, failed health checks, the share of 5xx responses and requests queued. Per probe target: the share of failed probes through the load balancer and the slowest connect. Per service: the share of samples in which the overlay network disagreed with the running tasks.                                                                                                                                                                                                                                                                                                |
| Engine                     | Per model on each node: the share of invocations that passed the implicit asynchronous timeout, invocations that failed after their caller had been answered, the slowest and the mean invocation, transactions waiting to be archived and slow steps logged. Per node: backlogs of asynchronous invocations, case creation, notifications, webhooks and tagging, and invocations still running after timing out.                                                                                                                                                                                                 |
| Engine nodes               | Per node: seconds since it last reported itself alive, for a window that ends now. Errors recorded while loading or compiling model configuration.                                                                                                                                                                                                                                                                                                                                                                                                                                                                |
| HTTP                       | Per node: the share of requests that ended in an error and of callbacks that timed out. Per route on each node, measured by the web server itself: the slowest and the mean request and the share answered 5xx. Routes that hold a stream open are left out of the slowest and the mean. Per node: connections and requests queued at the web server and requests in flight.                                                                                                                                                                                                                                      |
| Postgres                   | Sessions waiting on locks, the longest running query, deadlocks, replication and replay lag, the share of reads served from memory, the share of transactions rolled back and error lines in the database log.                                                                                                                                                                                                                                                                                                                                                                                                    |
| RESP                       | Per node: whether it is connected to the cache, commands outstanding, connection failures and internal errors. Cache memory against its limit, evictions, blocked clients, slow commands and connection events. For [RESP high availability](../RespHighAvailability/index.html): whether any instance has it switched on, a leader, etcd and observer quorum, redundancy, replica lag, failovers, writes lost by a failover and failovers withheld.                                                                                                                                                              |
| etcd and Patroni           | Per etcd member: health, sight of a leader, leader changes, alarms, failed proposals and time to flush to disk. Two checks cover the storage quota: `EtcdAndPatroni.EtcdNoSpaceAlarm`, when etcd is refusing writes, and `EtcdAndPatroni.EtcdDatabaseBytes`, an early warning when a member database reaches 1.5GiB (see [etcd Storage Quota and NOSPACE Recovery](../../../GettingStarted/DeployingWithJubeCluster/DeploymentRunbook/#etcd-storage-quota-and-nospace-recovery)). Per database node: lag, a pending restart, a cluster with no leader lock and paused replay. Changes of state of either cluster. |
| Docker                     | Per container: restarts, a kill for memory, memory and processes against their limits, and an unhealthy state.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                    |
| Payment holds              | Per model: payments still held after the hold period of the range that held them had passed. Listed under the Engine family.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                      |
| Archiver and case creation | Slow stages logged and the slowest stage, for the archiver and for case creation.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |
| Logs                       | Error lines logged by each node and lines written to the error stream by each container.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                          |
| Security                   | Requests matched by the web application firewall per node, failed sign-ins and, where [upload scanning](../../../Concepts/UploadScanning/index.html) is on, a scanner that did not answer, uploads refused because they could not be scanned and uploads the scan rejected.                                                                                                                                                                                                                                                                                                                                       |
| Process                    | Instances of each process started in the window that have an incident.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                            |
| Ask Jooby                  | The share of runs that failed and the number that went off track.                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                                 |

Each family also has two checks of its own. The first alerts when its metrics have stopped being sampled, so that a
report cannot pass because nothing was written; it is left out for metrics that an installation has never collected,
such as the load balancer on a single node. The second alerts when the family could not be read at all, in which case
the rest of the report still runs.

## A caller that times out when the platform does not

A caller reports timeouts, and the load balancer shows that no response took long. The HTTP family settles where the
time is going without the load balancer, because its figures are taken by the web server of each node from the moment a
request arrives to the moment its response is written.

| What the report shows                                                                                               | Where the time is going                                                                                                                                                                                                            |
|---------------------------------------------------------------------------------------------------------------------|------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------------|
| `Http.ServerRequestSecondsMaximum` matches for the route                                                            | Inside the node. Look at the Engine and Runtime matches for the same node, which say whether it is the invocation itself, a queue for a thread, CPU throttling or garbage collection.                                              |
| `Http.KestrelQueuedConnectionsMaximum` or `Http.KestrelQueuedRequestsMaximum` matches and the request time does not | At the door of the node. Requests were accepted and waited to be started, which the request timings do not include; `Runtime.ThreadPoolQueueLengthMean` normally matches with it.                                                  |
| `ProxyAndNetwork` matches for queueing or connect time and nothing above                                            | Between the load balancer and the node.                                                                                                                                                                                            |
| Nothing in HTTP, Runtime, Engine or Proxy and network matches                                                       | Before the request reaches the load balancer or after the response leaves it: an external load balancer, the network, or the caller itself. The platform cannot measure that leg, because it begins before the first byte arrives. |

The last row is a finding and not an absence of one: it rules out everything the platform can see, with the figures to
show for it.

## The contrast window

A value outside its threshold says that something is wrong; it does not say whether it has just become wrong. So every
report evaluates the same checks a second time over a contrast window, and each match carries the value the same check
had for the same subject then. By default the contrast window is the period of the same length immediately before the
window, so a report over the last 15 minutes is contrasted with the 15 minutes before those. The same period a day
earlier, or any other period, may be chosen instead.

| On each match | Meaning                                                                                                                    |
|---------------|----------------------------------------------------------------------------------------------------------------------------|
| Before        | The value over the contrast window. Empty when there was nothing to evaluate there, for example a node that did not exist. |
| Change        | The value less the value before.                                                                                           |
| New           | The value before did not cross the threshold, or there was none: the departure happened between the two windows.           |
| Ongoing       | The value before crossed the threshold as well.                                                                            |

The report counts its new alerts separately, which is the figure to look at first after a change or at the start of an
incident.

## Running a report

Select Run. The window defaults to the last 15 minutes; the last hour or a start and an end may be chosen instead. A
window is at least a minute and at most 24 hours long and must start within the last 7 days, which is how long the
platform keeps its metrics by default, so a report may be run after the event over the period in which something went
wrong.

The report is queued and is run within a couple of seconds by whichever node claims it first. One report runs at a time.
The page shows it as Pending, then Running, then Succeeded with its counts:

| Figure           | Meaning                                                                                 |
|------------------|-----------------------------------------------------------------------------------------|
| Checks evaluated | How many evaluations were made, one per check and subject, whether or not they matched. |
| Alerts and notes | How many evaluations matched, by severity.                                              |
| New alerts       | How many of the alerts did not also match in the contrast window.                       |
| Sources failed   | How many families could not be read. Each is also listed as an alert.                   |

Opening a report lists the checks that matched, alerts first, each with its subject, value, comparison, threshold, unit
and the number of samples the value came from. Opening one of them shows what the check means. A report that is pending
or running may be cancelled with the Cancel button, after a confirmation: the node running it stops within seconds, the
report is kept with the status Cancelled and the checks it had matched, and it is listed with the others. A report that
has finished may be deleted from the list.

Each report records a fingerprint of the checks and default thresholds that ran, so two reports can be known to have
used the same catalogue.

## Ask Jooby

The report is also what Ask Jooby reaches for first. Platform Reliability, the supervisor for questions about the health
of the platform, hands a question about something being slow, failing, queueing or timing out to its first responder
specialist before any other, unless the question already names one slice and one figure. That specialist runs a report
over the period in question in a single call, which evaluates the checks there and then, keeps the report as a record
like any other, and hands back the finished report with its matches: the check, what it is about, the value, the
threshold and the value before. Nothing is queued and nothing is polled, so the report costs the conversation one step.
The supervisor then uses those figures to decide which specialist to send next and what to ask it, so the deeper
analysis starts from a number that is known to be out of bounds and not from a survey of every counter. A report with no
matches is given as the answer.

The specialist holds six operations: run a report and return it finished, queue a report to be run in the background,
list reports, read one, list its matches and remove a finished report. Running, queueing and removing a report ask for
confirmation, as every change Ask Jooby makes does. All six are for the landlord only. Running a report from Ask Jooby
is refused, as it is from the page, while another report is pending or running.

## Environment Variables

| Variable                      | Default | Meaning                                                            |
|-------------------------------|---------|--------------------------------------------------------------------|
| `EnableFirstResponder`        | True    | Whether this node runs first responder reports.                    |
| `WaitFirstResponder`          | 2000    | Milliseconds between looks for a report waiting to be run.         |
| `FirstResponderRetentionDays` | 90      | Days a finished report is kept with the checks that matched in it. |
