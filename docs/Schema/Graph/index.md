---
layout: default
title: Graph Tables
nav_order: 8
has_children: true
parent: Database Schema
generated: schema-constitution
---

# Graph Tables

The entity graph: nodes, edges, communities, patterns and the registries that build them. The Graph area of the database schema has 15 tables.

## Graph table list

- [GraphBuildState](GraphBuildState.md): Watermark and counters of the edge build, one row per edge definition per tenant.
- [GraphCommunity](GraphCommunity.md): A community found by the nightly community detection over the hub-pruned tenant graph, with its size, density and the confirmed-case rate of its members.
- [GraphEdge](GraphEdge.md): One aggregate edge per edge definition, from node and to node: the count, amounts, first and last seen and the recency-decayed weight terms, maintained incrementally by the edge build.
- [GraphEdgeEvent](GraphEdgeEvent.md): One row per archived transaction that created or reinforced a GraphEdge: the evidence behind every edge, the source of flow tracing and playback, and the link from the picture to the Journal.
- [GraphEntityMatch](GraphEntityMatch.md): A candidate that two graph nodes are the same real-world entity, with the evidence for it.
- [GraphExploration](GraphExploration.md): A saved exploration on the Graph page, per user: the seed, window, layout, edge filter and expanded nodes as an address string, like CaseSearchFilter.
- [GraphNode](GraphNode.md): A node of the tenant-wide graph: one row per (report key name, value) seen on any archived transaction that an active GraphRegistryEdge pairs.
- [GraphNodeTag](GraphNodeTag.md): Per node and tag name, the graph distance in hops to the nearest transaction or case carrying that tag, with the counts of tagged nodes within one, two and three hops.
- [GraphPattern](GraphPattern.md): A motif instance found by the pattern detectors over the money-flow events (fan-in, fan-out, gather-scatter, scatter-gather, temporal cycle, pass-through, smurfing, structuring window, dense block), with its members, parameters, score and the archive ids that are its evidence.
- [GraphPatternNode](GraphPatternNode.md): The members of a GraphPattern with their role (source, intermediary, sink, member).
- [GraphRegistry](GraphRegistry.md): A named graph configuration of a tenant: which kinds of edge are derived from the archived report keys, and how the graph is shown by default.
- [GraphRegistryEdge](GraphRegistryEdge.md): One kind of edge derived for a GraphRegistry: two report keys (ArchiveKey.Key names) that occur on the same archived transaction make an edge between their values.
- [GraphRegistryEdgeVersion](GraphRegistryEdgeVersion.md): Version history of GraphRegistryEdge: a copy of the row as it was before each update.
- [GraphRegistryRole](GraphRegistryRole.md): Role grants on a GraphRegistry: which roles may see it in the directory, on a case, and may see its restricted edges.
- [GraphRegistryVersion](GraphRegistryVersion.md): Version history of GraphRegistry: a copy of the row as it was before each update.

## Graph joins

Every declared, mapped or by name join that has a table of the Graph area at either end, child table first:

```text
"GraphBuildState"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphBuildState" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphCommunity"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphEdge"."FromNodeId" = "GraphNode"."Id" (declared, many to one)
"GraphEdge"."ToNodeId" = "GraphNode"."Id" (declared, many to one)
"GraphEdge"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphEdgeEvent"."ArchiveId" = "Archive"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL)
"GraphEdgeEvent"."GraphEdgeId" = "GraphEdge"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL)
"GraphEdgeEvent"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphEdgeEvent" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphEntityMatch"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphEntityMatch" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphExploration"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "GraphExploration" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
"GraphNode"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphNodeTag"."GraphNodeId" = "GraphNode"."Id" (by name, many to one)
"GraphNodeTag"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphPattern"."CaseId" = "Case"."Id" (by name, many to zero or one)
"GraphPattern"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to one, "TenantRegistry" not readable by dynamic SQL)
"GraphPatternNode"."GraphNodeId" = "GraphNode"."Id" (by name, many to one, "GraphPatternNode" not readable by dynamic SQL)
"GraphPatternNode"."GraphPatternId" = "GraphPattern"."Id" (declared, many to one, "GraphPatternNode" not readable by dynamic SQL)
"GraphRegistry"."ImportId" = "Import"."Id" (by name, many to zero or one)
"GraphRegistry"."TenantRegistryId" = "TenantRegistry"."Id" (mapped in code, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
"GraphRegistryEdge"."GraphRegistryId" = "GraphRegistry"."Id" (declared, many to zero or one)
"GraphRegistryEdge"."ImportId" = "Import"."Id" (by name, many to zero or one)
"GraphRegistryEdgeVersion"."GraphRegistryId" = "GraphRegistry"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryEdgeVersion"."GraphRegistryEdgeId" = "GraphRegistryEdge"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryEdgeVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryEdgeVersion" not readable by dynamic SQL)
"GraphRegistryRole"."GraphRegistryGuid" = "GraphRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "GraphRegistryRole" not readable by dynamic SQL)
"GraphRegistryRole"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryRole" not readable by dynamic SQL)
"GraphRegistryRole"."RoleRegistryGuid" = "RoleRegistry"."Guid" (mapped in code, no cardinality stated, direction unknown, "GraphRegistryRole" not readable by dynamic SQL, "RoleRegistry" not readable by dynamic SQL)
"GraphRegistryVersion"."GraphRegistryId" = "GraphRegistry"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL)
"GraphRegistryVersion"."ImportId" = "Import"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL)
"GraphRegistryVersion"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "GraphRegistryVersion" not readable by dynamic SQL, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the Graph area shows its 15 tables, the 11 joins between them and the 19 joins that leave the area, each ending at a table of another area. A table that is not in the table list above belongs to another area. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with where the join comes from, and the columns are in the list of joins above.

```mermaid
erDiagram
    Archive
    Case
    GraphBuildState["GraphBuildState (not readable by dynamic SQL)"]
    GraphCommunity
    GraphEdge
    GraphEdgeEvent["GraphEdgeEvent (not readable by dynamic SQL)"]
    GraphEntityMatch["GraphEntityMatch (not readable by dynamic SQL)"]
    GraphExploration["GraphExploration (not readable by dynamic SQL)"]
    GraphNode
    GraphNodeTag
    GraphPattern
    GraphPatternNode["GraphPatternNode (not readable by dynamic SQL)"]
    GraphRegistry
    GraphRegistryEdge
    GraphRegistryEdgeVersion["GraphRegistryEdgeVersion (not readable by dynamic SQL)"]
    GraphRegistryRole["GraphRegistryRole (not readable by dynamic SQL)"]
    GraphRegistryVersion["GraphRegistryVersion (not readable by dynamic SQL)"]
    Import
    RoleRegistry["RoleRegistry (not readable by dynamic SQL)"]
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"]
    GraphBuildState }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphCommunity }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphEdge }o--|| GraphNode : "declared"
    GraphEdge }o--|| GraphNode : "declared"
    GraphEdge }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphEdgeEvent }o..|| Archive : "by name, not readable by dynamic SQL"
    GraphEdgeEvent }o..|| GraphEdge : "by name, not readable by dynamic SQL"
    GraphEdgeEvent }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphEntityMatch }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphExploration }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphNode }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphNodeTag }o..|| GraphNode : "by name"
    GraphNodeTag }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphPattern }o..o| Case : "by name"
    GraphPattern }o..|| TenantRegistry : "by name, not readable by dynamic SQL"
    GraphPatternNode }o..|| GraphNode : "by name, not readable by dynamic SQL"
    GraphPatternNode }o--|| GraphPattern : "declared, not readable by dynamic SQL"
    GraphRegistry }o..o| Import : "by name"
    GraphRegistry }o..o| TenantRegistry : "mapped in code, not readable by dynamic SQL"
    GraphRegistryEdge }o--o| GraphRegistry : "declared"
    GraphRegistryEdge }o..o| Import : "by name"
    GraphRegistryEdgeVersion }o..o| GraphRegistry : "by name, not readable by dynamic SQL"
    GraphRegistryEdgeVersion }o..o| GraphRegistryEdge : "by name, not readable by dynamic SQL"
    GraphRegistryEdgeVersion }o..o| Import : "by name, not readable by dynamic SQL"
    GraphRegistryRole }o..o{ GraphRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    GraphRegistryRole }o..o| Import : "by name, not readable by dynamic SQL"
    GraphRegistryRole }o..o{ RoleRegistry : "mapped in code, direction unknown, not readable by dynamic SQL"
    GraphRegistryVersion }o..o| GraphRegistry : "by name, not readable by dynamic SQL"
    GraphRegistryVersion }o..o| Import : "by name, not readable by dynamic SQL"
    GraphRegistryVersion }o..o| TenantRegistry : "by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "GraphBuildState", "GraphEdgeEvent", "GraphEntityMatch", "GraphExploration", "GraphPatternNode", "GraphRegistryEdgeVersion", "GraphRegistryRole", "GraphRegistryVersion", "RoleRegistry", "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

Back to the [database schema overview](../index.md).
