---
layout: default
title: Database Schema
nav_order: 11
has_children: true
generated: schema-constitution
---

# Database Schema

The Jube database schema has 415 tables and 6445 columns, grouped into 17 areas. Each table has its own page holding the table definition as SQL with every column description beside its column, its indexes, the joins that connect it to other tables and the class that maps it.

These pages are inferred from the mapped classes in `Jube.Data/Poco`, which state the schema exactly, when Jube.App is built, and are never edited by hand. Join lines are labelled declared when a foreign key states them, mapped in code when only an association on a mapped class does, and by name when only the name of an integer column that matches a table does. A join whose direction the keys do not show carries no cardinality.

## Database Schema areas

- [Models Tables](Models/index.md), 63 tables: Entity analysis models, their rules, lists, dictionaries, counters and every version of each.
- [Archive Tables](Archive/index.md), 11 tables: The archive of processed transactions, its keys and its tags.
- [Cases Tables](Cases/index.md), 45 tables: Cases, their notes, files, events, research, reports, risk assessments and suppressions, and the key journal.
- [Case Workflows Tables](CaseWorkflows/index.md), 33 tables: The workflows that govern cases: actions, displays, filters, forms, macros, statuses and checklists.
- [Ask Jooby Tables](AskJooby/index.md), 40 tables: Ask Jooby conversations, messages, memory, runs, tool calls, costs, settings and the retrieval corpus.
- [Advanced Analytics Tables](AdvancedAnalytics/index.md), 8 tables: AdvancedAnalytics training runs and their metrics, trials, variables and cached results.
- [Exhaustive Tables](Exhaustive/index.md), 30 tables: Exhaustive search instances, their data, trials, variables, histograms and promoted models.
- [Graph Tables](Graph/index.md), 15 tables: The entity graph: nodes, edges, communities, patterns and the registries that build them.
- [Process Tables](Process/index.md), 16 tables: Process definitions, instances, task claims, hooks, offers and working calendars.
- [Sanctions Tables](Sanctions/index.md), 9 tables: Sanction entries, their sources, imports, exemptions and rescreening.
- [Visualisation Tables](Visualisation/index.md), 10 tables: Visualisation registries, their data sources, parameters, roles and execution logs.
- [Cache Tables](Cache/index.md), 23 tables: Cache tables written by the engine, the removal batches that trim them and the local cache instances.
- [Security and Tenancy Tables](Security/index.md), 16 tables: Users, roles, permissions, tenants, logins and notifications.
- [Governance Tables](Governance/index.md), 11 tables: Entity risk rating, approvals, model governance, erasure and preservation.
- [Monitoring Tables](Monitoring/index.md), 54 tables: Performance counters, health probes, container, database and cache telemetry, logs and the web application firewall.
- [Platform Tables](Platform/index.md), 21 tables: Environment settings, platform holds, first responder checks, reference data, imports and exports, and example tables.
- [Other Tables](Other/index.md), 10 tables: Tables that belong to no other area.

## Database Schema joins between areas

The number of joins from a child table in one area to a parent table in another:

```text
Advanced Analytics to Ask Jooby: 7
Advanced Analytics to Security and Tenancy: 8
Archive to Models: 11
Archive to Security and Tenancy: 1
Ask Jooby to Advanced Analytics: 1
Ask Jooby to Models: 2
Ask Jooby to Process: 1
Ask Jooby to Security and Tenancy: 20
Cache to Models: 9
Case Workflows to Cases: 5
Case Workflows to Models: 3
Case Workflows to Platform: 22
Case Workflows to Security and Tenancy: 10
Case Workflows to Visualisation: 3
Cases to Archive: 1
Cases to Ask Jooby: 2
Cases to Case Workflows: 1
Cases to Process: 1
Cases to Security and Tenancy: 9
Exhaustive to Models: 2
Exhaustive to Platform: 24
Exhaustive to Security and Tenancy: 3
Governance to Models: 1
Governance to Platform: 3
Governance to Security and Tenancy: 10
Graph to Archive: 1
Graph to Cases: 1
Graph to Platform: 5
Graph to Security and Tenancy: 12
Models to Monitoring: 1
Models to Platform: 26
Models to Security and Tenancy: 5
Monitoring to Models: 9
Monitoring to Security and Tenancy: 6
Other to Security and Tenancy: 2
Platform to Ask Jooby: 1
Platform to Security and Tenancy: 2
Process to Cases: 1
Process to Platform: 8
Process to Security and Tenancy: 13
Sanctions to Models: 1
Sanctions to Security and Tenancy: 2
Security and Tenancy to Cases: 1
Security and Tenancy to Platform: 3
Security and Tenancy to Visualisation: 1
Visualisation to Platform: 4
Visualisation to Security and Tenancy: 2
```

## Database Schema extensions and schemas

The schema needs these Postgres extensions and schemas besides the public schema:

```sql
CREATE SCHEMA IF NOT EXISTS "fluxnova";
CREATE EXTENSION IF NOT EXISTS "pg_stat_statements";
CREATE EXTENSION IF NOT EXISTS "pg_trgm";
CREATE EXTENSION IF NOT EXISTS "vector";
```

The diagram of the database schema shows each area as one entity and each pair of areas that are joined as one line, labelled with the number of joins and drawn from the area that holds the child tables to the area that holds the parent tables. The lines state no cardinality because an area holds many tables. The counts are the same as in the list of joins between areas above.

```mermaid
erDiagram
    AdvancedAnalytics["Advanced Analytics"]
    Archive
    AskJooby["Ask Jooby"]
    Cache
    CaseWorkflows["Case Workflows"]
    Cases
    Exhaustive
    Governance
    Graph_t["Graph"]
    Models
    Monitoring
    Other
    Platform
    Process
    Sanctions
    Security["Security and Tenancy"]
    Visualisation
    AdvancedAnalytics }o..o{ AskJooby : "7 joins from child tables to parent tables"
    AdvancedAnalytics }o..o{ Security : "8 joins from child tables to parent tables"
    Archive }o..o{ Models : "11 joins from child tables to parent tables"
    Archive }o..o{ Security : "1 join from child tables to parent tables"
    AskJooby }o..o{ AdvancedAnalytics : "1 join from child tables to parent tables"
    AskJooby }o..o{ Models : "2 joins from child tables to parent tables"
    AskJooby }o..o{ Process : "1 join from child tables to parent tables"
    AskJooby }o..o{ Security : "20 joins from child tables to parent tables"
    Cache }o..o{ Models : "9 joins from child tables to parent tables"
    CaseWorkflows }o..o{ Cases : "5 joins from child tables to parent tables"
    CaseWorkflows }o..o{ Models : "3 joins from child tables to parent tables"
    CaseWorkflows }o..o{ Platform : "22 joins from child tables to parent tables"
    CaseWorkflows }o..o{ Security : "10 joins from child tables to parent tables"
    CaseWorkflows }o..o{ Visualisation : "3 joins from child tables to parent tables"
    Cases }o..o{ Archive : "1 join from child tables to parent tables"
    Cases }o..o{ AskJooby : "2 joins from child tables to parent tables"
    Cases }o..o{ CaseWorkflows : "1 join from child tables to parent tables"
    Cases }o..o{ Process : "1 join from child tables to parent tables"
    Cases }o..o{ Security : "9 joins from child tables to parent tables"
    Exhaustive }o..o{ Models : "2 joins from child tables to parent tables"
    Exhaustive }o..o{ Platform : "24 joins from child tables to parent tables"
    Exhaustive }o..o{ Security : "3 joins from child tables to parent tables"
    Governance }o..o{ Models : "1 join from child tables to parent tables"
    Governance }o..o{ Platform : "3 joins from child tables to parent tables"
    Governance }o..o{ Security : "10 joins from child tables to parent tables"
    Graph_t }o..o{ Archive : "1 join from child tables to parent tables"
    Graph_t }o..o{ Cases : "1 join from child tables to parent tables"
    Graph_t }o..o{ Platform : "5 joins from child tables to parent tables"
    Graph_t }o..o{ Security : "12 joins from child tables to parent tables"
    Models }o..o{ Monitoring : "1 join from child tables to parent tables"
    Models }o..o{ Platform : "26 joins from child tables to parent tables"
    Models }o..o{ Security : "5 joins from child tables to parent tables"
    Monitoring }o..o{ Models : "9 joins from child tables to parent tables"
    Monitoring }o..o{ Security : "6 joins from child tables to parent tables"
    Other }o..o{ Security : "2 joins from child tables to parent tables"
    Platform }o..o{ AskJooby : "1 join from child tables to parent tables"
    Platform }o..o{ Security : "2 joins from child tables to parent tables"
    Process }o..o{ Cases : "1 join from child tables to parent tables"
    Process }o..o{ Platform : "8 joins from child tables to parent tables"
    Process }o..o{ Security : "13 joins from child tables to parent tables"
    Sanctions }o..o{ Models : "1 join from child tables to parent tables"
    Sanctions }o..o{ Security : "2 joins from child tables to parent tables"
    Security }o..o{ Cases : "1 join from child tables to parent tables"
    Security }o..o{ Platform : "3 joins from child tables to parent tables"
    Security }o..o{ Visualisation : "1 join from child tables to parent tables"
    Visualisation }o..o{ Platform : "4 joins from child tables to parent tables"
    Visualisation }o..o{ Security : "2 joins from child tables to parent tables"
```

Entity names in the diagram are the area folder names, shown with the area title: CaseWorkflows is the Case Workflows area, AskJooby is the Ask Jooby area, AdvancedAnalytics is the Advanced Analytics area, Graph_t is the Graph area, Security is the Security and Tenancy area.
