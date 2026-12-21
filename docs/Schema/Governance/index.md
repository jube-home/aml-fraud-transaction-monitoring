---
layout: default
title: Governance Tables
nav_order: 14
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Governance Tables

Entity risk rating, approvals, model governance, erasure and preservation. The Governance area of the database schema has 11 tables.

## Governance table list

- [EntityApproval](EntityApproval.md)
- [EntityRiskRating](EntityRiskRating.md): The risk rating of an entity key (for example an account or customer id), as supplied by the institution or set by hand.
- [EntityRiskRatingRequest](EntityRiskRatingRequest.md): A proposed manual change to an entity risk rating.
- [ErasureRequest](ErasureRequest.md): A governed request to erase everything held about one subject, identified by an archive key name and value.
- [ModelDriftObservation](ModelDriftObservation.md): One drift check of one live score of one model: how far the distribution of the score in the recent window has moved from the distribution in the baseline window before it, measured as the population stability index (PSI).
- [ModelGovernanceRecord](ModelGovernanceRecord.md): The governance statement for one model: who owns it, what it is for, how risky it is and how a person oversees it.
- [PreservationDiff](PreservationDiff.md): One comparison of a tenant's configuration, kept as an audit of what was compared and what differed: two snapshots, a snapshot against the live tenant, or the live tenant against a .jemp package about to be imported.
- [PreservationOperation](PreservationOperation.md): One row for each Preservation import preview, import or export run as a background job, carrying its status and outcome.
- [PreservationPackage](PreservationPackage.md): One row for each Preservation package held for a background job, either uploaded in pieces to be previewed or imported, or produced by an export to be downloaded in pieces.
- [PreservationPackageChunk](PreservationPackageChunk.md): The bytes of a Preservation package, one row for each piece.
- [PreservationSnapshot](PreservationSnapshot.md): A point in time export of a tenant's whole configuration, taken by hand from the Preservation page or automatically before a change, and able to be restored.

## Governance joins

Every declared, mapped or by name join that has a table of the Governance area at either end, child table first:

```text
"EntityApproval"."ImportId" = "Import"."Id" (by name, many to zero or one)
"EntityApproval"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"EntityRiskRating"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityRiskRating" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"EntityRiskRatingRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "EntityRiskRatingRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ErasureRequest"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ErasureRequest" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ModelDriftObservation"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "ModelDriftObservation" not readable by dynamic SQL)
"ModelDriftObservation"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ModelDriftObservation" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"ModelGovernanceRecord"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "ModelGovernanceRecord" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"PreservationDiff"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"PreservationOperation"."ExportId" = "Export"."Id" (by name, many to zero or one, "PreservationOperation" not readable by dynamic SQL)
"PreservationOperation"."ImportId" = "Import"."Id" (by name, many to zero or one, "PreservationOperation" not readable by dynamic SQL)
"PreservationOperation"."PreservationPackageId" = "PreservationPackage"."Id" (declared, many to zero or one, "PreservationOperation" not readable by dynamic SQL, "PreservationPackage" not readable by dynamic SQL)
"PreservationOperation"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "PreservationOperation" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"PreservationPackage"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "PreservationPackage" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"PreservationPackageChunk"."PreservationPackageId" = "PreservationPackage"."Id" (declared, many to one, "PreservationPackageChunk" not readable by dynamic SQL, "PreservationPackage" not readable by dynamic SQL)
"PreservationSnapshot"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the Governance area shows its 11 tables, the 2 joins between them and the 14 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    EntityAnalysisModel
    EntityApproval
    EntityRiskRating["EntityRiskRating (not readable by dynamic SQL)"]
    EntityRiskRatingRequest["EntityRiskRatingRequest (not readable by dynamic SQL)"]
    ErasureRequest["ErasureRequest (not readable by dynamic SQL)"]
    Export
    Import
    ModelDriftObservation["ModelDriftObservation (not readable by dynamic SQL)"]
    ModelGovernanceRecord["ModelGovernanceRecord (not readable by dynamic SQL)"]
    PreservationDiff
    PreservationOperation["PreservationOperation (not readable by dynamic SQL)"]
    PreservationPackage["PreservationPackage (not readable by dynamic SQL)"]
    PreservationPackageChunk["PreservationPackageChunk (not readable by dynamic SQL)"]
    PreservationSnapshot
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    EntityApproval }o..o| Import : "by name"
    EntityApproval }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    EntityRiskRating }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    EntityRiskRatingRequest }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ErasureRequest }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ModelDriftObservation }o..|| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    ModelDriftObservation }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    ModelGovernanceRecord }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    PreservationDiff }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    PreservationOperation }o..o| Export : "by name, not readable by dynamic SQL"
    PreservationOperation }o..o| Import : "by name, not readable by dynamic SQL"
    PreservationOperation }o--o| PreservationPackage : "declared, not readable by dynamic SQL"
    PreservationOperation }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    PreservationPackage }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    PreservationPackageChunk }o--|| PreservationPackage : "declared, not readable by dynamic SQL"
    PreservationSnapshot }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "EntityRiskRating", "EntityRiskRatingRequest", "ErasureRequest", "ModelDriftObservation", "ModelGovernanceRecord", "PreservationOperation", "PreservationPackage", "PreservationPackageChunk", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
