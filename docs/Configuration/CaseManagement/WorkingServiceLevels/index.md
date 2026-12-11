---
layout: default
title: Working Service Levels
nav_order: 42.5
parent: Case Management
grand_parent: Configuration
---

# Working Service Levels

A queue of cases poses the question of whether it is being worked quickly enough, which is to say whether cases are being looked at, taken and closed inside the time the organisation has promised itself. Service levels answer it, by measuring each case against up to four targets of time and stating whether each is met, on track, at risk or breached. They do not change a case and decide nothing. The order of the queue is a separate matter, described in [Working Case Risk](../WorkingCaseRiskAndServiceLevels/index.html).

The targets are set on the Case Workflow, in the group Service level, and on the Cases Workflow Status, in the group Service level. See [Creating Case Workflows](../CreatingCaseWorkflows/index.html) and [Creating Case Workflow Status](../CreatingCaseWorkflowStatus/index.html).

| Term          | Meaning                                                                                     |
|---------------|---------------------------------------------------------------------------------------------|
| Service level | A target of time, given as a unit and a value, set on the Case Workflow or on a Cases Workflow Status. |
| Breach        | A service level whose time has run out.                                                     |

## The targets

A service level is a promise about time. Four can be set, each in minutes and each optional, and a target left empty is not measured:

| Target                    | Set on                         | Shown as        | Measured from                           | Reached when                                                                                                         |
|---------------------------|--------------------------------|-----------------|-----------------------------------------|----------------------------------------------------------------------------------------------------------------------|
| First view target         | Case Workflow, Service level   | First look      | The creation of the case                | Anyone first looks at the case, by Peek, by Take next or by Open case.                                               |
| Ownership target          | Case Workflow, Service level   | Ownership       | The creation of the case                | The case is first locked to someone, by Take next, by Take, by allocation or automatically.                          |
| Resolution target         | Case Workflow, Service level   | Resolution      | The creation of the case                | The case is closed.                                                                                                  |
| Longest stay              | Cases Workflow Status, Service level | Time in status | The case entering its present status | The case leaves the status. It is measured only while the case is open, and afresh each time the status is entered. |

The first three follow a case through its life in the order one would expect: somebody looks, somebody takes it, somebody closes it. The fourth is of a different kind, as it is concerned with a case resting too long at one stage, for example awaiting a customer, whatever its age.

### The state of a target

Each target that is set has a state:

| State    | Meaning                                                                                                    | Colour |
|----------|------------------------------------------------------------------------------------------------------------|--------|
| Met      | The thing was done within the target.                                                                      | Plain  |
| On track | Not yet done, and less than 80 percent of the target has elapsed.                                          | Plain  |
| At risk  | Not yet done, and 80 percent or more of the target has elapsed.                                            | Amber  |
| Breached | Not yet done and the target has elapsed in full, or done after the target had elapsed.                     | Red    |

Keep in mind that a target that was missed stays Breached once the thing is eventually done. A case first looked at after 45 minutes against a target of 30 remains Breached for First look for the rest of its life, as the promise was broken and looking later does not mend it. Where a case is closed without ever having been looked at or taken, First look and Ownership are no longer measured for it.

For example, a workflow has a First view target of 30 minutes, an Ownership target of 120 minutes and a Resolution target of 4,320 minutes, being three days. a case, C-1042, is created at 09:00:

| Time                     | What has happened               | First look           | Ownership             | Resolution          |
|--------------------------|---------------------------------|----------------------|-----------------------|---------------------|
| 09:10                    | Nothing                         | On track (33%)       | On track (8%)         | On track            |
| 09:24                    | Nothing                         | At risk (80%)        | On track (20%)        | On track            |
| 09:31                    | Nothing                         | Breached             | On track              | On track            |
| 09:40                    | An analyst opens the Peek       | Breached, looked at late | On track          | On track            |
| 10:30                    | The analyst takes the case      | Breached             | Met, after 90 minutes | On track            |

### Where the state is shown

The Due column of the list of cases shows the worst of the targets of a case, being the one in the gravest state and, between two in the same state, the one furthest through its time. It is shown as a badge of the state and a line naming the target and the time remaining or overrun, for example At risk above First look · in 6 min, or Breached above Resolution · 1.5 d overdue. Times are given in minutes below an hour, in hours to one decimal place below a day, and in days to one decimal place beyond.

Where every target of the case has been Met, or no target is set, the column instead shows the next deadline of the case from its diary, preceded by the type of the diary where it is other than Review, or failing that No deadline.

On the case page and in the Peek, Time in each status draws the life of the case as a bar divided by status in the order they were entered, each part as wide as its share of the time, to a minimum so that a brief stay remains visible. The present status is underlined, and a stay that exceeded the Max dwell minutes of its status is red. Beneath the bar each stay is listed with the time spent, when it was entered and by whom, how it was entered (Created, Status changed, Reopened or Escalated) and left (Moved on or Closed), the total over all visits where the status was entered more than once, and, where the status has a limit, a progress bar with the time used of the limit and the amount over limit where it was exceeded.

The filter titled Overdue on the Cases page lists the open cases presently past a target: the Resolution target has elapsed, or the First view or Ownership target has elapsed and the thing has still not been done, or the case has been in its present status beyond the Max dwell minutes. It follows that a case that was looked at late, and is otherwise inside its targets, shows Breached in the Due column while being absent from Overdue, as there is nothing left to be done about it. Attainment over time is charted on the Cases page, as described in [Working the Cases Page](../WorkingCaseQueueAndTabs/index.html).

{% comment %}SHOT id=case-management-case-risk-service-levels-section
     route=/cases
     steps=open-tab:Queue health, wait-for:Ageing, open-section:Service levels, scroll-to:Service levels
     frame=section:Service levels
     state=the Service levels section of the Queue health tab of the Cases page for the demonstration Case Workflow over the last 30 days, described as Time to first look and to resolution against target and opened on the chart Time to first look, counting the cases by how long they waited in bands from under 5 min to 7 d+, with 2 cases in the band 7 d+ and none in any other
     conveys=the service level targets are read for the queue as a whole in a section of the Queue health tab
     alt=The Service levels section of the Queue health tab of the Cases page, showing the chart Time to first look with the cases counted by how long they waited, 2 of them in the band of 7 days or more{% endcomment %}

![The Service levels section of the Queue health tab of the Cases page, showing the chart Time to first look with the cases counted by how long they waited, 2 of them in the band of 7 days or more](case-management-case-risk-service-levels-section.png)

### Breach notifications

A breach can also be brought to attention without anyone looking at the queue. A second background worker of the engine, enabled by the EnableCaseServiceLevelSweep Environment Variable, looks every 60 seconds (CaseServiceLevelSweepSeconds) for open cases that have newly breached a target, taking up to 200 for each of the four targets on each pass (CaseServiceLevelSweepBatchSize). The Environment Variable is False by default, hence no notification is raised until it is enabled. The states described above are calculated as the list is read and do not depend upon it.

For each breach found, the worker records it and raises a notification to:

* The user to whom the case is locked, if any.
* Every active user whose role is granted permission 18, Read Write Case Workflow, and is granted the Case Workflow of the case.

The notification reads Case C-1042 breached its service level, followed by the target as time to first view, time to ownership, time to resolution or time in status, and leads to the case. A breach of the Resolution target is raised at high priority and the others at normal priority. The bell and the inbox are described in [Working Notifications](../WorkingNotifications/index.html).

A breach is recorded once for a case and a target, and never again. It follows that a case notifies at most four times in its life, and that a case entering a status for the second time and resting there too long does not notify a second time for Time in status. Cases with a Closed Status other than Open, those suspended included, are passed over, as are cases that breached and were closed before the worker reached them.

## Limits

| Limit                                                      | Value |
|------------------------------------------------------------|-------|
| Share of a service level target elapsed at which it is At risk | 80% |
| Notifications for a case and a service level target        | 1     |

## Permissions and security

The state of each target is read with permission 1, Read Write Case, and a case is shown only where a role of the user is granted its Case Workflow. Changing the targets requires permission 18, Read Write Case Workflow, for those of the Case Workflow, and permission 19, Read Write Cases Workflows Status, for the longest stay of a status. Permission 18 further decides who is notified of a breach, as described above.
