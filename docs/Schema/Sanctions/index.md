---
layout: default
title: Sanctions Tables
nav_order: 10
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Sanctions Tables

Sanction entries, their sources, imports, exemptions and rescreening. The Sanctions area of the database schema has 9 tables.

## Sanctions table list

- [SanctionEntry](SanctionEntry.md): One sanction list entry, with the element value that is screened against, the reference it came from and the payload behind it, hashed so a reimport can tell an unchanged entry from a new one.
- [SanctionEntryImport](SanctionEntryImport.md): One import of a sanction source, counting what was inserted, revived, left unchanged, removed and rejected, with the error if it failed.
- [SanctionEntryImportFile](SanctionEntryImportFile.md): The bytes of a sanctions file uploaded for import, held only while its import is pending or running.
- [SanctionEntryRejection](SanctionEntryRejection.md): One row a sanction import could not accept, with the raw data and the reason, so a bad source file can be diagnosed without rerunning it.
- [SanctionEntrySource](SanctionEntrySource.md): A sanction list source: where it is fetched from, how it is delimited, and which columns carry the screened string and the reference.
- [SanctionExemption](SanctionExemption.md): A good-guy entry: a screened name that an analyst has judged is not the sanctioned entity it matched.
- [SanctionRescreenHit](SanctionRescreenHit.md): A name that was screened earlier and matches a sanction entry that arrived with a later list update, found by the rescreen.
- [SanctionRescreenRun](SanctionRescreenRun.md): One pass of the rescreen that checks names already screened in recent transactions against the sanction entries added or revived by a list import.
- [SanctionStopToken](SanctionStopToken.md): Tokens ignored when matching sanction strings, such as corporate suffixes, grouped by category.

## Sanctions joins

Every declared, mapped or by name join that has a table of the Sanctions area at either end, child table first:

```text
"SanctionEntry"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
"SanctionEntryImport"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
"SanctionEntryImportFile"."SanctionEntryImportId" = "SanctionEntryImport"."Id" (declared, one to one, "SanctionEntryImportFile" not readable by dynamic SQL)
"SanctionEntryRejection"."SanctionEntryImportId" = "SanctionEntryImport"."Id" (declared, many to zero or one)
"SanctionEntryRejection"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (declared, many to zero or one)
"SanctionExemption"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (by name, many to one, "SanctionExemption" not readable by dynamic SQL)
"SanctionExemption"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionExemption" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"SanctionRescreenHit"."EntityAnalysisModelId" = "EntityAnalysisModel"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
"SanctionRescreenHit"."SanctionEntryId" = "SanctionEntry"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
"SanctionRescreenHit"."SanctionEntrySourceId" = "SanctionEntrySource"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL)
"SanctionRescreenHit"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "SanctionRescreenHit" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the Sanctions area shows its 9 tables, the 8 joins between them and the 3 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    EntityAnalysisModel
    SanctionEntry
    SanctionEntryImport
    SanctionEntryImportFile["SanctionEntryImportFile (not readable by dynamic SQL)"]
    SanctionEntryRejection
    SanctionEntrySource
    SanctionExemption["SanctionExemption (not readable by dynamic SQL)"]
    SanctionRescreenHit["SanctionRescreenHit (not readable by dynamic SQL)"]
    SanctionRescreenRun["SanctionRescreenRun (not readable by dynamic SQL)"]
    SanctionStopToken
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    SanctionEntry }o--o| SanctionEntrySource : "declared"
    SanctionEntryImport }o--o| SanctionEntrySource : "declared"
    SanctionEntryImportFile |o--|| SanctionEntryImport : "declared, not readable by dynamic SQL"
    SanctionEntryRejection }o--o| SanctionEntryImport : "declared"
    SanctionEntryRejection }o--o| SanctionEntrySource : "declared"
    SanctionExemption }o..|| SanctionEntrySource : "by name, not readable by dynamic SQL"
    SanctionExemption }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| EntityAnalysisModel : "by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| SanctionEntry : "by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| SanctionEntrySource : "by name, not readable by dynamic SQL"
    SanctionRescreenHit }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "SanctionEntryImportFile", "SanctionExemption", "SanctionRescreenHit", "SanctionRescreenRun", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
