---
layout: default
title: Archive Tables
nav_order: 2
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Archive Tables

The archive of processed transactions, its keys and its tags. The Archive area of the database schema has 11 tables.

## Archive table list

- [Archive](Archive.md): The permanent record of model invocations: one row per transaction processed, holding the whole request and response payload as JSON along with the entry key value, the elevation reached, the activation count and the reference date.
- [ArchiveEntityAnalysisModelAbstractionEntry](ArchiveEntityAnalysisModelAbstractionEntry.md): Abstraction rule matches recorded against one distinct search key value during the background search key calculation, which is what lets an abstraction be counted without replaying the archive.
- [ArchiveKey](ArchiveKey.md): One typed row per archived transaction and field flagged Archive Key, written by the engine beside the Archive row.
- [ArchiveKeyReindex](ArchiveKeyReindex.md): One row per field flagged Archive Key, recording whether the keys of that field have been written for the whole of its history in ArchiveKey and the counts of the last walk of Archive that wrote them.
- [ArchiveKeyVersion](ArchiveKeyVersion.md): Superseded ArchiveKey rows, kept when an entry is replaced, for instance by reprocessing.
- [ArchiveTag](ArchiveTag.md): Tags applied to an archived invocation after the fact, by a user or by the tagging pipeline.
- [ArchiveTagVersion](ArchiveTagVersion.md): Superseded ArchiveTag rows.
- [ArchiveVersion](ArchiveVersion.md): Superseded Archive rows, kept when an archived entry is rewritten, for instance by reprocessing.
- [ArchiverStagePerformanceCounter](ArchiverStagePerformanceCounter.md): Timing for each stage of the archiver background task on one engine instance, aggregated into a count, a total and a minimum and maximum in microseconds per sampling period.
- [ArchiverWarning](ArchiverWarning.md): One row per archiver stage that ran slower than its warning threshold, naming the model, the entry and the stage, with how long it took.
- [MockArchive](MockArchive.md): Archive shaped rows served by the mock endpoints for demonstration and testing.

## Archive joins

Every declared, mapped or by name join that has a table of the Archive area at either end, child table first:

```text
"Archive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"Archive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelAbstractionRuleId" = "EntityAnalysisModelAbstractionRule"."Id" (by name, many to zero or one)
"ArchiveEntityAnalysisModelAbstractionEntry"."EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId" = "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance"."Id" (declared, many to zero or one)
"ArchiveKey"."EntityAnalysisModelInstanceEntryGuid" = "Archive"."EntityAnalysisModelInstanceEntryGuid" (declared, many to one)
"ArchiveKeyReindex"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ArchiveKeyReindex" not readable by dynamic SQL)
"ArchiveKeyReindex"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ArchiveKeyReindex" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ArchiveKeyVersion"."ArchiveKeyId" = "ArchiveKey"."Id" (declared, many to zero or one)
"ArchiveTagVersion"."ArchiveTagId" = "ArchiveTag"."Id" (declared, many to zero or one)
"ArchiveVersion"."ArchiveId" = "Archive"."Id" (declared, many to zero or one)
"ArchiveVersion"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"ArchiveVersion"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
"ArchiverStagePerformanceCounter"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"ArchiverWarning"."EntityAnalysisModelGuid" = "EntityAnalysisModel"."Guid" (mapped in code, no cardinality stated, direction unknown)
"CaseSuppressionTransaction"."ArchiveId" = "Archive"."Id" (by name, many to one)
"GraphEdgeEvent"."ArchiveId" = "Archive"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL)
"MockArchive"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (declared, many to zero or one)
"MockArchive"."EntityAnalysisModelActivationRuleId" = "EntityAnalysisModelActivationRule"."Id" (by name, many to zero or one)
```

The diagram of the Archive area shows its 11 tables, the 4 joins between them and the 14 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    Archive
    ArchiveEntityAnalysisModelAbstractionEntry
    ArchiveKey
    ArchiveKeyReindex["ArchiveKeyReindex (not readable by dynamic SQL)"]
    ArchiveKeyVersion
    ArchiveTag
    ArchiveTagVersion
    ArchiveVersion
    ArchiverStagePerformanceCounter
    ArchiverWarning
    CaseSuppressionTransaction
    EntityAnalysisModel
    EntityAnalysisModelAbstractionRule
    EntityAnalysisModelActivationRule
    EntityAnalysisModelSearchKeyDistinctValueCalculationInstance
    GraphEdgeEvent["GraphEdgeEvent (not readable by dynamic SQL)"]
    MockArchive
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    Archive }o--o| EntityAnalysisModel : "declared"
    Archive }o..o| EntityAnalysisModelActivationRule : "by name"
    ArchiveEntityAnalysisModelAbstractionEntry }o..o| EntityAnalysisModelAbstractionRule : "by name"
    ArchiveEntityAnalysisModelAbstractionEntry }o--o| EntityAnalysisModelSearchKeyDistinctValueCalculationInstance : "declared"
    ArchiveKey }o--|| Archive : "declared"
    ArchiveKeyReindex }o..|| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    ArchiveKeyReindex }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ArchiveKeyVersion }o--o| ArchiveKey : "declared"
    ArchiveTagVersion }o--o| ArchiveTag : "declared"
    ArchiveVersion }o--o| Archive : "declared"
    ArchiveVersion }o--o| EntityAnalysisModel : "declared"
    ArchiveVersion }o..o| EntityAnalysisModelActivationRule : "by name"
    ArchiverStagePerformanceCounter }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    ArchiverWarning }o..o{ EntityAnalysisModel : "mapped in code, direction unknown"
    CaseSuppressionTransaction }o..|| Archive : "by name"
    GraphEdgeEvent }o..|| Archive : "by name, not readable by dynamic SQL"
    MockArchive }o--o| EntityAnalysisModel : "declared"
    MockArchive }o..o| EntityAnalysisModelActivationRule : "by name"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "ArchiveKeyReindex", "GraphEdgeEvent", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
