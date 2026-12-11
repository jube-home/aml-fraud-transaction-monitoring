---
layout: default
title: Visualisation Tables
nav_order: 11
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Visualisation Tables

Visualisation registries, their data sources, parameters, roles and execution logs. The Visualisation area of the database schema has 10 tables.

## Visualisation table list

- [VisualisationRegistry](VisualisationRegistry.md): A dashboard: the grid a set of datasources are laid out on, with its column count and cell sizing.
- [VisualisationRegistryDatasource](VisualisationRegistryDatasource.md): One tile on a dashboard: the SQL it runs, how its result is rendered, and where it sits in the grid.
- [VisualisationRegistryDatasourceExecutionLog](VisualisationRegistryDatasourceExecutionLog.md): One execution of a dashboard tile's query, with how long it took and how many records it returned.
- [VisualisationRegistryDatasourceExecutionLogParameter](VisualisationRegistryDatasourceExecutionLogParameter.md): The parameter values one dashboard tile execution was given.
- [VisualisationRegistryDatasourceSeries](VisualisationRegistryDatasourceSeries.md): A named, typed series a dashboard tile's query is expected to return, which is what the chart binds to.
- [VisualisationRegistryDatasourceVersion](VisualisationRegistryDatasourceVersion.md): Audit history for VisualisationRegistryDatasource.
- [VisualisationRegistryParameter](VisualisationRegistryParameter.md): A parameter a dashboard prompts for, with its datatype, default and whether it is required.
- [VisualisationRegistryParameterVersion](VisualisationRegistryParameterVersion.md): Audit history for VisualisationRegistryParameter.
- [VisualisationRegistryRole](VisualisationRegistryRole.md): Grants one role sight of one VisualisationRegistry, and so of all of its tiles and parameters, which carry no grants of their own.
- [VisualisationRegistryVersion](VisualisationRegistryVersion.md): Audit history for VisualisationRegistry.

## Visualisation joins

Every declared, mapped or by name join that has a table of the Visualisation area at either end, child table first:

```text
"CaseWorkflowFilter"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"CaseWorkflowFilterVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"CaseWorkflowVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"RoleRegistry"."Guid" = "VisualisationRegistryRole"."RoleRegistryGuid" (mapped in code, no cardinality stated, direction unknown, "RoleRegistry" not readable by dynamic SQL)
"VisualisationRegistry"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"VisualisationRegistryDatasource"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasource"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasourceExecutionLog"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (by name, many to zero or one)
"VisualisationRegistryDatasourceExecutionLogParameter"."VisualisationRegistryDatasourceExecutionLogId" = "VisualisationRegistryDatasourceExecutionLog"."Id" (by name, many to zero or one)
"VisualisationRegistryDatasourceExecutionLogParameter"."VisualisationRegistryParameterId" = "VisualisationRegistryParameter"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasourceSeries"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (declared, many to zero or one)
"VisualisationRegistryDatasourceVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"VisualisationRegistryDatasourceVersion"."VisualisationRegistryDatasourceId" = "VisualisationRegistryDatasource"."Id" (declared, many to zero or one)
"VisualisationRegistryParameter"."ImportId" = "Import"."Id" (declared, many to zero or one)
"VisualisationRegistryParameter"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
"VisualisationRegistryParameterVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (by name, many to zero or one)
"VisualisationRegistryParameterVersion"."VisualisationRegistryParameterId" = "VisualisationRegistryParameter"."Id" (declared, many to zero or one)
"VisualisationRegistryRole"."ImportId" = "Import"."Id" (by name, many to zero or one)
"VisualisationRegistryRole"."VisualisationRegistryGuid" = "VisualisationRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown)
"VisualisationRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"VisualisationRegistryVersion"."VisualisationRegistryId" = "VisualisationRegistry"."Id" (declared, many to zero or one)
```

The diagram of the Visualisation area shows its 10 tables, the 12 joins between them and the 10 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    CaseWorkflowFilter
    CaseWorkflowFilterVersion
    CaseWorkflowVersion
    Import
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"]
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    VisualisationRegistry
    VisualisationRegistryDatasource
    VisualisationRegistryDatasourceExecutionLog
    VisualisationRegistryDatasourceExecutionLogParameter
    VisualisationRegistryDatasourceSeries
    VisualisationRegistryDatasourceVersion
    VisualisationRegistryParameter
    VisualisationRegistryParameterVersion
    VisualisationRegistryRole
    VisualisationRegistryVersion
    CaseWorkflowFilter }o..o| VisualisationRegistry : "by name"
    CaseWorkflowFilterVersion }o..o| VisualisationRegistry : "by name"
    CaseWorkflowVersion }o..o| VisualisationRegistry : "by name"
    RoleRegistry }o..o{ VisualisationRegistryRole : "mapped in code, direction unknown, not readable by dynamic SQL"
    VisualisationRegistry }o--o| Import : "declared"
    VisualisationRegistry }o--o| TenantRegistry : "declared, not readable by dynamic SQL"
    VisualisationRegistryDatasource }o--o| Import : "declared"
    VisualisationRegistryDatasource }o--o| VisualisationRegistry : "declared"
    VisualisationRegistryDatasourceExecutionLog }o..o| VisualisationRegistryDatasource : "by name"
    VisualisationRegistryDatasourceExecutionLogParameter }o..o| VisualisationRegistryDatasourceExecutionLog : "by name"
    VisualisationRegistryDatasourceExecutionLogParameter }o--o| VisualisationRegistryParameter : "declared"
    VisualisationRegistryDatasourceSeries }o--o| VisualisationRegistryDatasource : "declared"
    VisualisationRegistryDatasourceVersion }o..o| VisualisationRegistry : "by name"
    VisualisationRegistryDatasourceVersion }o--o| VisualisationRegistryDatasource : "declared"
    VisualisationRegistryParameter }o--o| Import : "declared"
    VisualisationRegistryParameter }o--o| VisualisationRegistry : "declared"
    VisualisationRegistryParameterVersion }o..o| VisualisationRegistry : "by name"
    VisualisationRegistryParameterVersion }o--o| VisualisationRegistryParameter : "declared"
    VisualisationRegistryRole }o..o| Import : "by name"
    VisualisationRegistryRole }o..o{ VisualisationRegistry : "mapped in code, direction unknown"
    VisualisationRegistryVersion }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
    VisualisationRegistryVersion }o--o| VisualisationRegistry : "declared"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "RoleRegistry", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
