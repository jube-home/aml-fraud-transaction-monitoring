---
layout: default
title: Other Tables
nav_order: 99
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Other Tables

Tables that belong to no other area. The Other area of the database schema has 10 tables.

## Other table list

- [DefaultProcessDefinition](DefaultProcessDefinition.md): A template of a ready-made BPMN process or DMN decision table the platform ships: the product copy of a ProcessDefinition and of its first approved ProcessDefinitionVersion, copied into a tenant when its administrator provisions the default processes.
- [DefaultProvision](DefaultProvision.md): The latch that proves a tenant has been given the default content of one area: one live row per tenant and area, written in the same transaction as the copy of the templates, so a tenant is provisioned at most once and the provisioning button becomes a reset afterwards.
- [DefaultRoleRegistry](DefaultRoleRegistry.md): A template of a security role the platform ships: the product copy of a RoleRegistry that is copied into a tenant when its administrator provisions the default security roles.
- [DefaultRoleRegistryPermission](DefaultRoleRegistryPermission.md): One permission granted by a template role, copied into RoleRegistryPermission with the role.
- [DefaultVisualisationRegistry](DefaultVisualisationRegistry.md): A template of a dashboard the platform ships: the product copy of a VisualisationRegistry that is copied into a tenant when its administrator provisions the default dashboards.
- [DefaultVisualisationRegistryDatasource](DefaultVisualisationRegistryDatasource.md): One tile of a template dashboard: the SQL it runs, how its result is drawn and where it sits in the grid, copied into VisualisationRegistryDatasource with the dashboard.
- [DefaultVisualisationRegistryDatasourceSeries](DefaultVisualisationRegistryDatasourceSeries.md): A named, typed column a template tile is expected to return and the chart role it takes, copied into VisualisationRegistryDatasourceSeries.
- [DefaultVisualisationRegistryParameter](DefaultVisualisationRegistryParameter.md): A parameter a template dashboard prompts for, copied into VisualisationRegistryParameter with the dashboard.
- [DefaultWorkingCalendar](DefaultWorkingCalendar.md): The template of the working calendar the platform ships: the time zone and, in DefaultWorkingCalendarDay, the working hours that are copied into WorkingCalendar when a tenant is given its default working calendar.
- [DefaultWorkingCalendarDay](DefaultWorkingCalendarDay.md): One working period of one weekday of the template working calendar, copied into WorkingCalendarDay.

## Other joins

Every declared, mapped or by name join that has a table of the Other area at either end, child table first:

```text
"DefaultProvision"."TenantRegistryId" = "TenantRegistry"."Id" (declared, many to one, "DefaultProvision" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"DefaultRoleRegistryPermission"."DefaultRoleRegistryId" = "DefaultRoleRegistry"."Id" (declared, many to one, "DefaultRoleRegistryPermission" not readable by dynamic SQL, "DefaultRoleRegistry" not readable by dynamic SQL)
"DefaultRoleRegistryPermission"."PermissionSpecificationId" = "PermissionSpecification"."Id" (declared, many to one, "DefaultRoleRegistryPermission" not readable by dynamic SQL)
"DefaultVisualisationRegistryDatasource"."DefaultVisualisationRegistryId" = "DefaultVisualisationRegistry"."Id" (declared, many to one, "DefaultVisualisationRegistryDatasource" not readable by dynamic SQL, "DefaultVisualisationRegistry" not readable by dynamic SQL)
"DefaultVisualisationRegistryDatasourceSeries"."DefaultVisualisationRegistryDatasourceId" = "DefaultVisualisationRegistryDatasource"."Id" (declared, many to one, "DefaultVisualisationRegistryDatasourceSeries" not readable by dynamic SQL, "DefaultVisualisationRegistryDatasource" not readable by dynamic SQL)
"DefaultVisualisationRegistryParameter"."DefaultVisualisationRegistryId" = "DefaultVisualisationRegistry"."Id" (declared, many to one, "DefaultVisualisationRegistryParameter" not readable by dynamic SQL, "DefaultVisualisationRegistry" not readable by dynamic SQL)
"DefaultWorkingCalendarDay"."DefaultWorkingCalendarId" = "DefaultWorkingCalendar"."Id" (declared, many to one, "DefaultWorkingCalendarDay" not readable by dynamic SQL, "DefaultWorkingCalendar" not readable by dynamic SQL)
```

The diagram of the Other area shows its 10 tables, the 5 joins between them and the 2 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    DefaultProcessDefinition["DefaultProcessDefinition (not readable by dynamic SQL)"]
    DefaultProvision["DefaultProvision (not readable by dynamic SQL)"]
    DefaultRoleRegistry["DefaultRoleRegistry (not readable by dynamic SQL)"]
    DefaultRoleRegistryPermission["DefaultRoleRegistryPermission (not readable by dynamic SQL)"]
    DefaultVisualisationRegistry["DefaultVisualisationRegistry (not readable by dynamic SQL)"]
    DefaultVisualisationRegistryDatasource["DefaultVisualisationRegistryDatasource (not readable by dynamic SQL)"]
    DefaultVisualisationRegistryDatasourceSeries["DefaultVisualisationRegistryDatasourceSeries (not readable by dynamic SQL)"]
    DefaultVisualisationRegistryParameter["DefaultVisualisationRegistryParameter (not readable by dynamic SQL)"]
    DefaultWorkingCalendar["DefaultWorkingCalendar (not readable by dynamic SQL)"]
    DefaultWorkingCalendarDay["DefaultWorkingCalendarDay (not readable by dynamic SQL)"]
    PermissionSpecification
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    DefaultProvision }o--|| TenantRegistry : "declared, not readable by dynamic SQL"
    DefaultRoleRegistryPermission }o--|| DefaultRoleRegistry : "declared, not readable by dynamic SQL"
    DefaultRoleRegistryPermission }o--|| PermissionSpecification : "declared, not readable by dynamic SQL"
    DefaultVisualisationRegistryDatasource }o--|| DefaultVisualisationRegistry : "declared, not readable by dynamic SQL"
    DefaultVisualisationRegistryDatasourceSeries }o--|| DefaultVisualisationRegistryDatasource : "declared, not readable by dynamic SQL"
    DefaultVisualisationRegistryParameter }o--|| DefaultVisualisationRegistry : "declared, not readable by dynamic SQL"
    DefaultWorkingCalendarDay }o--|| DefaultWorkingCalendar : "declared, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "DefaultProcessDefinition", "DefaultProvision", "DefaultRoleRegistry", "DefaultRoleRegistryPermission", "DefaultVisualisationRegistry", "DefaultVisualisationRegistryDatasource", "DefaultVisualisationRegistryDatasourceSeries", "DefaultVisualisationRegistryParameter", "DefaultWorkingCalendar", "DefaultWorkingCalendarDay", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
