---
layout: default
title: Case Risk Getting Started
nav_order: 41.5
parent: Case Management
grand_parent: Configuration
---

# Case risk: getting started

Case risk orders the Cases queue. It works without any setting, but it only becomes useful once three things are in
place, in this order.

1. **Say what closing a case means.** On each Cases Workflow Status in which a case can be closed, open Outcome and
   choose Confirmed or Not confirmed. A workflow needs at least one of each. Until then no closure is counted and every
   case that shares nothing with another shows the same likelihood, 8 percent.
2. **Say how serious the workflow is.** On the Case Workflow, under Risk, choose the Typology severity.
3. **Say where the money is.** On the Case Workflow, under Risk, choose the Value field: the Integer or Float request
   field of the model that holds the amount. Leave it empty if the workflow has no amount.

Leave the Ranking group empty. Its settings have sound defaults and are for tuning once a few hundred cases have been
closed.

After that, close cases. Each closure in a status with an Outcome moves the likelihood of every later case that shares
its rule, its key or its network.

## Where to look

* The warning This workflow cannot learn, on the Case Workflow and on the Quality tab of the Cases page, says which
  outcome no status records.
* The panel Current case risk, on the Case Workflow, shows each ranking setting being used.
* The Risk column of the Cases page shows the likelihood band, the percentage, the impact and the priority.
* Case detail views on a case, and the Peek, show Why this ranking and Why this impact.

The settings are described in [Creating Case Workflows](../CreatingCaseWorkflows/index.html)
and [Creating Case Workflow Status](../CreatingCaseWorkflowStatus/index.html), and the calculation in full
in [Working Case Risk](../WorkingCaseRiskAndServiceLevels/index.html).
