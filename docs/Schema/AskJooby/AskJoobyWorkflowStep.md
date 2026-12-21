---
layout: default
title: AskJoobyWorkflowStep
parent: Ask Jooby Tables
grand_parent: Database Schema
generated: schema-constitution
---

# AskJoobyWorkflowStep

An agent's own statement about where a graph-directed workflow has got to, scoped to the conversation rather than to a run, because a workflow outlives the turn that began it: a build stopped at step four by a spent budget has to restart at step five, and a run ends with the turn. Append only -- a correction is a later row, not an edit -- so the sequence of what an agent believed, and when, survives for an audit.

The AskJoobyWorkflowStep table is in the Ask Jooby area of the database schema and has 9 columns.

Dynamic SQL may read the AskJoobyWorkflowStep table.

## AskJoobyWorkflowStep columns

```sql
CREATE TABLE "AskJoobyWorkflowStep" (
    "Id" integer GENERATED ALWAYS AS IDENTITY NOT NULL,
    "AskJoobyConversationId" integer,
    "TenantRegistryId" integer,
    "WorkflowId" character varying(255),
    -- The graph this step belongs to, as GraphWorkflow.Id -- for example velocity-and-volume. Not a foreign key: the workflows are compiled into the binary rather than stored, so the id is resolved against RuleTaxonomyWorkflows and PlatformOpsWorkflows at read time and a row naming a workflow that no longer exists is reported as such rather than silently dropped.
    "NodeId" character varying(255),
    -- The step within that graph, as GraphWorkflowNode.Id. Resolved the same way as WorkflowId and with the same consequence when a graph is re-cut and a node is renamed: the row stays, and says plainly that it refers to a step that is no longer in the graph.
    "Completed" smallint,
    -- 1 where the agent states the step is done, 0 where it states it is not. The zero case is the reason this column exists rather than the row's presence being the signal: completion is also inferred, by matching the node's catalogued operations against the tool calls the conversation actually made, and an agent must be able to overrule a wrong inference. A stated value always wins over an inferred one, in either direction.
    "Note" text,
    -- Why the agent said what it said, in its own words. Carried because the interesting rows are the corrections -- a step the tool calls suggest was done and the agent says was not -- and a correction with no reason on it is indistinguishable from a mistake.
    "CreatedDate" timestamp without time zone,
    "CreatedUser" character varying(255),
    CONSTRAINT "PK_AskJoobyWorkflowStep" PRIMARY KEY ("Id")
);
COMMENT ON TABLE "AskJoobyWorkflowStep" IS 'An agent''s own statement about where a graph-directed workflow has got to, scoped to the conversation rather than to a run, because a workflow outlives the turn that began it: a build stopped at step four by a spent budget has to restart at step five, and a run ends with the turn. Append only -- a correction is a later row, not an edit -- so the sequence of what an agent believed, and when, survives for an audit.';
```

## AskJoobyWorkflowStep indexes

```sql
CREATE INDEX "IX_AskJoobyWorkflowStep_AskJoobyConversationId_WorkflowId" ON "AskJoobyWorkflowStep" USING btree ("AskJoobyConversationId", "WorkflowId");
```

## AskJoobyWorkflowStep relationships

The AskJoobyWorkflowStep table joins to these tables:

```text
"AskJoobyWorkflowStep"."AskJoobyConversationId" = "AskJoobyConversation"."Id" (by name, many to zero or one)
"AskJoobyWorkflowStep"."TenantRegistryId" = "TenantRegistry"."Id" (by name, many to zero or one, "TenantRegistry" not readable by dynamic SQL)
```

The diagram of the AskJoobyWorkflowStep table shows it with 2 tables it is directly related to. A solid line is a foreign key that the database declares and a dotted line is a join that it does not declare. Each line is labelled with the columns joined and where the join comes from.

```mermaid
erDiagram
    AskJoobyConversation {
        int Id PK
    }
    AskJoobyWorkflowStep {
        int Id PK
        int AskJoobyConversationId
        int TenantRegistryId
    }
    TenantRegistry["TenantRegistry (not readable by dynamic SQL)"] {
        int Id PK
    }
    AskJoobyWorkflowStep }o..o| AskJoobyConversation : "AskJoobyConversationId = Id, by name"
    AskJoobyWorkflowStep }o..o| TenantRegistry : "TenantRegistryId = Id, by name, not readable by dynamic SQL"
```

Every entity in the diagram is named exactly as its table.

Not readable by dynamic SQL: "TenantRegistry". These tables are shown so the schema is complete, but a query written by a user or an agent cannot select from them.

## AskJoobyWorkflowStep code

The AskJoobyWorkflowStep table is mapped by the class `Jube.Data.Poco.AskJoobyWorkflowStep` in `Jube.Data/Poco/AskJoobyWorkflowStep.cs`.
