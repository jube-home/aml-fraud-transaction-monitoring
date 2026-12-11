---
layout: default
title: Advanced Analytics Tables
nav_order: 6
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Advanced Analytics Tables

AdvancedAnalytics training runs and their metrics, trials, variables and cached results. The Advanced Analytics area of the database schema has 8 tables.

## Advanced Analytics table list

- [AdvancedAnalyticsCache](AdvancedAnalyticsCache.md): Packed datasets the Advanced Analytics tooling has materialised and may reuse, addressed by Guid and expiring at ExpiryDate.
- [AdvancedAnalyticsTrainingRun](AdvancedAnalyticsTrainingRun.md): One execution of Advanced Analytics training, claimed by a server and heartbeating while it works.
- [AdvancedAnalyticsTrainingRunCurvePoint](AdvancedAnalyticsTrainingRunCurvePoint.md): Points of an evaluation curve produced by a training run, such as a receiver operating characteristic, identified by Curve and Split and ordered by PointIndex.
- [AdvancedAnalyticsTrainingRunIteration](AdvancedAnalyticsTrainingRunIteration.md): Per iteration progress within one trial of a training run: training and validation loss and the score at that iteration, which is what a learning curve is drawn from.
- [AdvancedAnalyticsTrainingRunMetric](AdvancedAnalyticsTrainingRunMetric.md): Named evaluation metrics for one trial of a training run, each tied to the split it was measured on, so the same metric name appears once per split.
- [AdvancedAnalyticsTrainingRunStep](AdvancedAnalyticsTrainingRunStep.md): The pipeline steps of a training run in order, each with its own status, timing and error, which is what the progress display reads to say what the run is doing now.
- [AdvancedAnalyticsTrainingRunTrial](AdvancedAnalyticsTrainingRunTrial.md): One candidate model within a training run, with the hyperparameters it was given and the score it reached.
- [AdvancedAnalyticsTrainingRunVariable](AdvancedAnalyticsTrainingRunVariable.md): The input variables of a training run as the run itself saw them: the statistics used to normalise each one, what it imputed for a missing value, how often a value was missing, and how important the fitted model found it.

## Advanced Analytics joins

Every declared, mapped or by name join that has a table of the Advanced Analytics area at either end, child table first:

```text
"AdvancedAnalyticsCache"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRun"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRun"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunCurvePoint"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunCurvePoint"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunCurvePoint"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunIteration"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunIteration"."AdvancedAnalyticsTrainingRunTrialId" = "AdvancedAnalyticsTrainingRunTrial"."Id" (declared, many to zero or one)
"AdvancedAnalyticsTrainingRunIteration"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunIteration"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunMetric"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunMetric"."AdvancedAnalyticsTrainingRunTrialId" = "AdvancedAnalyticsTrainingRunTrial"."Id" (declared, many to zero or one)
"AdvancedAnalyticsTrainingRunMetric"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunMetric"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunStep"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunStep"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunStep"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunTrial"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunTrial"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunTrial"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AdvancedAnalyticsTrainingRunVariable"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunVariable"."AskJoobyAnalyticsInstanceId" = "AskJoobyAnalyticsInstance"."Id" (declared, many to one)
"AdvancedAnalyticsTrainingRunVariable"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "TenantRegistry" not readable by dynamic SQL)
"AskJoobyAnalyticsTrainedModelVersion"."AdvancedAnalyticsTrainingRunId" = "AdvancedAnalyticsTrainingRun"."Id" (declared, many to zero or one)
```

The diagram of the Advanced Analytics area shows its 8 tables, the 8 joins between them and the 16 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    AdvancedAnalyticsCache
    AdvancedAnalyticsTrainingRun
    AdvancedAnalyticsTrainingRunCurvePoint
    AdvancedAnalyticsTrainingRunIteration
    AdvancedAnalyticsTrainingRunMetric
    AdvancedAnalyticsTrainingRunStep
    AdvancedAnalyticsTrainingRunTrial
    AdvancedAnalyticsTrainingRunVariable
    AskJoobyAnalyticsInstance
    AskJoobyAnalyticsTrainedModelVersion
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    AdvancedAnalyticsCache }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRun }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRun }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| AdvancedAnalyticsTrainingRun : "declared"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunCurvePoint }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunIteration }o--|| AdvancedAnalyticsTrainingRun : "declared"
    AdvancedAnalyticsTrainingRunIteration }o--o| AdvancedAnalyticsTrainingRunTrial : "declared"
    AdvancedAnalyticsTrainingRunIteration }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunIteration }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunMetric }o--|| AdvancedAnalyticsTrainingRun : "declared"
    AdvancedAnalyticsTrainingRunMetric }o--o| AdvancedAnalyticsTrainingRunTrial : "declared"
    AdvancedAnalyticsTrainingRunMetric }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunMetric }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunStep }o--|| AdvancedAnalyticsTrainingRun : "declared"
    AdvancedAnalyticsTrainingRunStep }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunStep }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunTrial }o--|| AdvancedAnalyticsTrainingRun : "declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunTrial }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AdvancedAnalyticsTrainingRunVariable }o--|| AdvancedAnalyticsTrainingRun : "declared"
    AdvancedAnalyticsTrainingRunVariable }o--|| AskJoobyAnalyticsInstance : "declared"
    AdvancedAnalyticsTrainingRunVariable }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    AskJoobyAnalyticsTrainedModelVersion }o--o| AdvancedAnalyticsTrainingRun : "declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
