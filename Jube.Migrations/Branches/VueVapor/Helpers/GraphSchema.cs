/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class GraphSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseTag(migration);
            CreateEntityAnalysisModelGraphRecall(migration);
            CreateEntityAnalysisModelGraphRecallVersion(migration);
            CreateGraphBuildState(migration);
            CreateGraphCommunity(migration);
            CreateGraphEdge(migration);
            CreateGraphEdgeEvent(migration);
            CreateGraphEntityMatch(migration);
            CreateGraphExploration(migration);
            CreateGraphNode(migration);
            CreateGraphNodeTag(migration);
            CreateGraphPattern(migration);
            CreateGraphPatternNode(migration);
            CreateGraphRegistry(migration);
            CreateGraphRegistryEdge(migration);
            CreateGraphRegistryEdgeVersion(migration);
            CreateGraphRegistryRole(migration);
            CreateGraphRegistryVersion(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("EntityAnalysisModelGraphRecall_EntityAnalysisModelId_fkey")
                .FromTable("EntityAnalysisModelGraphRecall").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id");

            migration.Create.ForeignKey("GraphEdge_FromNodeId_fkey").FromTable("GraphEdge").ForeignColumn("FromNodeId")
                .ToTable("GraphNode").PrimaryColumn("Id");

            migration.Create.ForeignKey("GraphEdge_ToNodeId_fkey").FromTable("GraphEdge").ForeignColumn("ToNodeId")
                .ToTable("GraphNode").PrimaryColumn("Id");

            migration.Create.ForeignKey("GraphPatternNode_GraphPatternId_fkey").FromTable("GraphPatternNode")
                .ForeignColumn("GraphPatternId")
                .ToTable("GraphPattern").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_GraphRegistryEdge_GraphRegistryId_GraphRegistry_Id")
                .FromTable("GraphRegistryEdge").ForeignColumn("GraphRegistryId")
                .ToTable("GraphRegistry").PrimaryColumn("Id");
        }

        private static void CreateCaseTag(Migration migration)
        {
            migration.Create.Table("CaseTag")
                .WithColumn("Id").AsInt64().PrimaryKey("CaseTag_pkey").Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_CaseTag_Case").OnTable("CaseTag").OnColumn("CaseId").Ascending()
                .OnColumn("Deleted").Ascending();

            SchemaComment.OnTable(migration, "CaseTag",
                "A tag applied to a case from the case manager, the case-level twin of ArchiveTag; the graph distance cycle seeds proximity-to-tag from both. Soft deleted, never removed.");
            SchemaComment.OnColumn(migration, "CaseTag", "CaseId", "The case the tag is applied to, matching Case.Id.");
            SchemaComment.OnColumn(migration, "CaseTag", "Name",
                "The tag name, from the model's EntityAnalysisModelTag vocabulary.");
        }

        private static void CreateEntityAnalysisModelGraphRecall(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelGraphRecall")
                .WithColumn("Id").AsInt32().PrimaryKey("EntityAnalysisModelGraphRecall_pkey").Identity()
                .WithColumn("EntityAnalysisModelId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("RequestXPathName").AsString().NotNullable()
                .WithColumn("NodeKey").AsString().Nullable()
                .WithColumn("GraphRegistryGuid").AsGuid().Nullable()
                .WithColumn("CounterpartName").AsString().Nullable()
                .WithColumn("ResponsePayload").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ReportTable").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Active").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Locked").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().NotNullable().WithDefaultValue(RawSql.Insert("gen_random_uuid()"))
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_EntityAnalysisModelGraphRecall_Model").OnTable("EntityAnalysisModelGraphRecall")
                .OnColumn("EntityAnalysisModelId").Ascending().OnColumn("Deleted").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_EntityAnalysisModelGraphRecall_Name" ON "EntityAnalysisModelGraphRecall" ("EntityAnalysisModelId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0""");

            SchemaComment.OnTable(migration, "EntityAnalysisModelGraphRecall",
                "An entity a model recalls from the graph at invocation: the payload field whose value names a graph node, read as a typed object under Graph.{Name} in rules (distances to confirmed cases and to tags, hub flag, degrees, community rate, centralities, pattern membership and, against a named counterpart entity, the edge facts). The HTTP Adaptation twin for the network graph.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "EntityAnalysisModelId",
                "The model the graph recall belongs to, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "Name",
                "The entity name used in rules as Graph.{Name}; unique within the model, identifier-safe.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "RequestXPathName",
                "The model request XPath (flagged Report Table) whose value identifies the entity.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "NodeKey",
                "The graph node key the value is filed under when it differs from the field name, as GraphRegistryEdge.ToNodeKey; null means the field name.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "GraphRegistryGuid",
                "The Graph Registry whose edge definitions scope the edge facts against the counterpart; null uses every active definition of the tenant.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "CounterpartName",
                "The name of another entity of the same model this one is paired with for edge facts and bridge detection; joins are explicit, never guessed.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "ResponsePayload",
                "When 1 the entity object is returned in the response JSON under Graph.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "ReportTable",
                "When 1 the entity object is written into the archive JSON for reporting and training.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecall", "Description",
                "Optional free text the user enters to describe what this Graph Recall is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void CreateEntityAnalysisModelGraphRecallVersion(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelGraphRecallVersion")
                .WithColumn("Id").AsInt32().PrimaryKey("EntityAnalysisModelGraphRecallVersion_pkey").Identity()
                .WithColumn("EntityAnalysisModelGraphRecallId").AsInt32().NotNullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("RequestXPathName").AsString().NotNullable()
                .WithColumn("NodeKey").AsString().Nullable()
                .WithColumn("GraphRegistryGuid").AsGuid().Nullable()
                .WithColumn("CounterpartName").AsString().Nullable()
                .WithColumn("ResponsePayload").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ReportTable").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Active").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Locked").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_EntityAnalysisModelGraphRecallVersion_Parent")
                .OnTable("EntityAnalysisModelGraphRecallVersion")
                .OnColumn("EntityAnalysisModelGraphRecallId").Ascending();

            SchemaComment.OnTable(migration, "EntityAnalysisModelGraphRecallVersion",
                "Version history of EntityAnalysisModelGraphRecall, one row per saved change.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion",
                "EntityAnalysisModelGraphRecallId",
                "The row this earlier state belongs to, matching EntityAnalysisModelGraphRecall.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "EntityAnalysisModelId",
                "The model the graph recall belongs to, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "Name",
                "The entity name used in rules as Graph.{Name}; unique within the model, identifier-safe.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "RequestXPathName",
                "The model request XPath (flagged Report Table) whose value identifies the entity.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "NodeKey",
                "The graph node key the value is filed under when it differs from the field name, as GraphRegistryEdge.ToNodeKey; null means the field name.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "GraphRegistryGuid",
                "The Graph Registry whose edge definitions scope the edge facts against the counterpart; null uses every active definition of the tenant.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "CounterpartName",
                "The name of another entity of the same model this one is paired with for edge facts and bridge detection; joins are explicit, never guessed.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "ResponsePayload",
                "When 1 the entity object is returned in the response JSON under Graph.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "ReportTable",
                "When 1 the entity object is written into the archive JSON for reporting and training.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelGraphRecallVersion", "Description",
                "The Description the Graph Recall carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelGraphRecall.");
        }

        private static void CreateGraphBuildState(Migration migration)
        {
            migration.Create.Table("GraphBuildState")
                .WithColumn("Id").AsInt32().PrimaryKey("GraphBuildState_pkey").Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("GraphRegistryEdgeGuid").AsGuid().NotNullable()
                .WithColumn("LastArchiveKeyId").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("Nodes").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("Edges").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("Events").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("LastRunDate").AsDateTime().Nullable()
                .WithColumn("LastBatchMilliseconds").AsInt32().Nullable()
                .WithColumn("StateId").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Error").AsString().Nullable();

            migration.Create.Index("IX_GraphBuildState_Def").OnTable("GraphBuildState")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("GraphRegistryEdgeGuid").Ascending().WithOptions()
                .Unique();

            SchemaComment.OnTable(migration, "GraphBuildState",
                "Watermark and counters of the edge build, one row per edge definition per tenant.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "GraphRegistryEdgeGuid",
                "Guid of the edge definition the build state is for, matching GraphRegistryEdge.Guid.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "LastArchiveKeyId",
                "The highest ArchiveKey.Id fully processed for this definition.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "Nodes",
                "Number of nodes the build has written for the definition since its state was last reset.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "Edges",
                "Number of edges the build has written for the definition since its state was last reset.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "Events",
                "Number of edge events the build has written for the definition since its state was last reset.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "LastRunDate",
                "When the edge build last ran for the definition (UTC).");
            SchemaComment.OnColumn(migration, "GraphBuildState", "LastBatchMilliseconds",
                "How long the last batch of the edge build took, in milliseconds.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "StateId",
                "As GraphBuildStateKind: 1 Idle, 2 Running, 3 Failed, 4 WaitingForIndex.");
            SchemaComment.OnColumn(migration, "GraphBuildState", "Error",
                "The failure of the last run, when StateId is 3. Null otherwise.");
        }

        private static void CreateGraphCommunity(Migration migration)
        {
            migration.Create.Table("GraphCommunity")
                .WithColumn("Id").AsInt64().PrimaryKey("GraphCommunity_pkey").Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("Size").AsInt32().NotNullable()
                .WithColumn("Density").AsDouble().NotNullable()
                .WithColumn("ConfirmedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ClosedCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ConfirmedRate").AsDouble().Nullable()
                .WithColumn("TenantRateRatio").AsDouble().Nullable()
                .WithColumn("Label").AsString().Nullable()
                .WithColumn("ComputedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0);

            migration.Create.Index("IX_GraphCommunity_Tenant").OnTable("GraphCommunity").OnColumn("TenantRegistryId")
                .Ascending().OnColumn("Deleted").Ascending();

            SchemaComment.OnTable(migration, "GraphCommunity",
                "A community found by the nightly community detection over the hub-pruned tenant graph, with its size, density and the confirmed-case rate of its members. GraphNode.CommunityId points here. Rows not produced by the latest run are marked deleted.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "Size", "Nodes in the community.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "Density",
                "Edges inside the community divided by the possible edges.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "ConfirmedCount",
                "Members whose case key closed as Confirmed.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "ClosedCount",
                "Members whose case key closed with any outcome.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "ConfirmedRate",
                "ConfirmedCount over members, null when no member has a closed case.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "TenantRateRatio",
                "ConfirmedRate over the tenant-wide confirmed rate; above 1 means riskier than typical.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "Label",
                "The dominant node types of the community, for the panel.");
            SchemaComment.OnColumn(migration, "GraphCommunity", "ComputedDate",
                "When the community detection that produced the community ran (UTC).");
        }

        private static void CreateGraphEdge(Migration migration)
        {
            migration.Create.Table("GraphEdge")
                .WithColumn("Id").AsInt64().PrimaryKey("GraphEdge_pkey").Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("GraphRegistryEdgeGuid").AsGuid().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("FromNodeId").AsInt64().NotNullable()
                .WithColumn("ToNodeId").AsInt64().NotNullable()
                .WithColumn("Count").AsInt32().NotNullable()
                .WithColumn("AmountSum").AsDouble().NotNullable().WithDefaultValue(0)
                .WithColumn("FirstSeen").AsDateTime().NotNullable()
                .WithColumn("LastSeen").AsDateTime().NotNullable()
                .WithColumn("DecayedCount").AsDouble().NotNullable()
                .WithColumn("DecayedAmount").AsDouble().NotNullable()
                .WithColumn("DecayedAt").AsDateTime().NotNullable()
                .WithColumn("Specificity").AsFloat().NotNullable().WithDefaultValue(1)
                .WithColumn("Confidence").AsFloat().NotNullable().WithDefaultValue(1)
                .WithColumn("Weight").AsFloat().NotNullable()
                .WithColumn("FromHub").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ToHub").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Restricted").AsInt16().NotNullable().WithDefaultValue(0);

            migration.Create.Index("IX_GraphEdge_Def_From_To").OnTable("GraphEdge")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("GraphRegistryEdgeGuid").Ascending()
                .OnColumn("FromNodeId").Ascending().OnColumn("ToNodeId").Ascending().WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphEdge_From" ON "GraphEdge" ("TenantRegistryId", "FromNodeId", "KindId", "LastSeen") INCLUDE ("ToNodeId", "Weight", "Count", "AmountSum", "ToHub", "GraphRegistryEdgeGuid", "Restricted")""");

            migration.Create.Index("IX_GraphEdge_FromNodeId").OnTable("GraphEdge").OnColumn("FromNodeId").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphEdge_From_NoHub" ON "GraphEdge" ("TenantRegistryId", "FromNodeId", "Weight" DESC) INCLUDE ("ToNodeId", "KindId", "LastSeen") WHERE "ToHub" = 0""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphEdge_To" ON "GraphEdge" ("TenantRegistryId", "ToNodeId", "KindId", "LastSeen") INCLUDE ("FromNodeId", "Weight", "Count", "AmountSum", "FromHub", "GraphRegistryEdgeGuid", "Restricted")""");

            migration.Create.Index("IX_GraphEdge_ToNodeId").OnTable("GraphEdge").OnColumn("ToNodeId").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphEdge_To_NoHub" ON "GraphEdge" ("TenantRegistryId", "ToNodeId", "Weight" DESC) INCLUDE ("FromNodeId", "KindId", "LastSeen") WHERE "FromHub" = 0""");

            SchemaComment.OnTable(migration, "GraphEdge",
                "One aggregate edge per edge definition, from node and to node: the count, amounts, first and last seen and the recency-decayed weight terms, maintained incrementally by the edge build. See docs/Frontend/GraphNetworkAnalysisDesign.md section 4.3 for the weight.");
            SchemaComment.OnColumn(migration, "GraphEdge", "GraphRegistryEdgeGuid",
                "The GraphRegistryEdge definition that derived this edge.");
            SchemaComment.OnColumn(migration, "GraphEdge", "KindId",
                "Edge kind copied from the definition, as GraphEdgeKind.");
            SchemaComment.OnColumn(migration, "GraphEdge", "FromNodeId",
                "The node the edge leaves, matching GraphNode.Id.");
            SchemaComment.OnColumn(migration, "GraphEdge", "ToNodeId",
                "The node the edge arrives at, matching GraphNode.Id.");
            SchemaComment.OnColumn(migration, "GraphEdge", "Count", "Archived transactions behind the edge.");
            SchemaComment.OnColumn(migration, "GraphEdge", "AmountSum",
                "Sum of the amount key over those transactions, for money flow.");
            SchemaComment.OnColumn(migration, "GraphEdge", "FirstSeen",
                "The earliest transaction behind the edge (UTC).");
            SchemaComment.OnColumn(migration, "GraphEdge", "LastSeen", "The latest transaction behind the edge (UTC).");
            SchemaComment.OnColumn(migration, "GraphEdge", "DecayedCount",
                "Sum over events of 2 to the power of minus (DecayedAt minus event time in days) over the half-life, as of DecayedAt.");
            SchemaComment.OnColumn(migration, "GraphEdge", "DecayedAmount",
                "The same decayed sum of ln(1 + amount / reference amount), as of DecayedAt.");
            SchemaComment.OnColumn(migration, "GraphEdge", "DecayedAt",
                "The instant the decayed terms are stated at; readers bring them to now with one multiplication.");
            SchemaComment.OnColumn(migration, "GraphEdge", "Specificity",
                "1 / ln(2 + k) for an identity edge through an identifier shared by k entities; 1 for money flow.");
            SchemaComment.OnColumn(migration, "GraphEdge", "Confidence",
                "1 for exact identifiers; the match posterior for resolution edges.");
            SchemaComment.OnColumn(migration, "GraphEdge", "Weight",
                "KindPrior times Confidence times Specificity times (1 + ln(1 + DecayedCount)) times (1 + DecayedAmount).");
            SchemaComment.OnColumn(migration, "GraphEdge", "FromHub",
                "Denormalised GraphNode.Hub of the from node, so traversal can exclude hubs from the index alone.");
            SchemaComment.OnColumn(migration, "GraphEdge", "ToHub", "Denormalised GraphNode.Hub of the to node.");
            SchemaComment.OnColumn(migration, "GraphEdge", "Restricted",
                "Copied from the definition: 1 when visible only to roles granted on the registry.");
        }

        private static void CreateGraphEntityMatch(Migration migration)
        {
            migration.Create.Table("GraphEntityMatch")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("NodeIdA").AsInt64().NotNullable()
                .WithColumn("NodeIdB").AsInt64().NotNullable()
                .WithColumn("SourceId").AsInt16().NotNullable()
                .WithColumn("Posterior").AsDouble().NotNullable()
                .WithColumn("Evidence").AsCustom("jsonb").Nullable()
                .WithColumn("DecisionId").AsInt16().NotNullable()
                .WithColumn("DecidedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionNote").AsString(500).Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("ResolvedEntityId").AsInt64().Nullable();

            migration.Create.Index("IX_GraphEntityMatch_Pair").OnTable("GraphEntityMatch")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("NodeIdA").Ascending().OnColumn("NodeIdB")
                .Ascending().WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphEntityMatch_Queue" ON "GraphEntityMatch" ("TenantRegistryId", "DecisionId", "Posterior" DESC)""");

            SchemaComment.OnTable(migration, "GraphEntityMatch",
                "A candidate that two graph nodes are the same real-world entity, with the evidence for it. An analyst confirms or rejects it; confirmed matches are merged into one resolved entity by setting GraphNode.ResolvedEntityId, and undoing a decision takes the merge away again. Nothing is ever merged without a confirmation unless auto-confirm of hard identifiers is switched on.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "TenantRegistryId",
                "The tenant both nodes belong to.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "NodeIdA",
                "The lower of the two node ids. Joins GraphNode on Id.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "NodeIdB",
                "The higher of the two node ids. Joins GraphNode on Id.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "SourceId",
                "Enumeration (GraphEntityMatchSource): 1 shared hard identifier, 2 fuzzy comparison of values.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "Posterior",
                "Estimated probability the nodes are the same entity, from the Fellegi-Sunter weights; a shared hard identifier is near certain. Evidence, not a decision.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "Evidence",
                "JSON: what agreed and how much it weighed, for example the shared identifier and how many records share it, or the folded values, the similarity and the weights.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "DecisionId",
                "Enumeration (GraphEntityMatchDecision): 1 Pending, 2 Confirmed, 3 Rejected.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "DecidedUser",
                "Who confirmed or rejected it, or System when auto-confirmed.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "DecidedDate", "UTC. When it was decided.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "DecisionNote",
                "Optional reason given with the decision.");
            SchemaComment.OnColumn(migration, "GraphEntityMatch", "ResolvedEntityId",
                "For a confirmed match, the id of the resolved entity both nodes now belong to (the lowest node id in the merged group); empty otherwise.");
        }

        private static void CreateGraphExploration(Migration migration)
        {
            migration.Create.Table("GraphExploration")
                .WithColumn("Id").AsInt32().PrimaryKey("GraphExploration_pkey").Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("User").AsString().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("GraphRegistryGuid").AsGuid().NotNullable()
                .WithColumn("Address").AsString().NotNullable()
                .WithColumn("Pinned").AsCustom("jsonb").Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_GraphExploration_Tenant_User").OnTable("GraphExploration")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("User").Ascending().OnColumn("Deleted").Ascending();

            SchemaComment.OnTable(migration, "GraphExploration",
                "A saved exploration on the Graph page, per user: the seed, window, layout, edge filter and expanded nodes as an address string, like CaseSearchFilter. Never versioned and never approved.");
            SchemaComment.OnColumn(migration, "GraphExploration", "User",
                "The user who saved it; explorations are private.");
            SchemaComment.OnColumn(migration, "GraphExploration", "GraphRegistryGuid",
                "Guid of the Graph Registry the exploration is on.");
            SchemaComment.OnColumn(migration, "GraphExploration", "Address",
                "The Graph page address (query string) that restores the view.");
            SchemaComment.OnColumn(migration, "GraphExploration", "Pinned",
                "Optional pinned node positions as JSON, passed to the layout as anchors.");
        }

        private static void CreateGraphNode(Migration migration)
        {
            migration.Create.Table("GraphNode")
                .WithColumn("Id").AsInt64().PrimaryKey("GraphNode_pkey").Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("Key").AsString().NotNullable()
                .WithColumn("Value").AsString().NotNullable()
                .WithColumn("Hub").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("HubOverrideId").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("HubByEdgeGuids").AsCustom("uuid[]").Nullable()
                .WithColumn("Degree").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("DegreeMoney").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("DegreeIdentity").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("HubNeighbourCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ResolvedEntityId").AsInt64().Nullable()
                .WithColumn("ComponentId").AsInt64().Nullable()
                .WithColumn("ComponentSize").AsInt32().Nullable()
                .WithColumn("CommunityId").AsInt64().Nullable()
                .WithColumn("CoreNumber").AsInt32().Nullable()
                .WithColumn("PageRank").AsDouble().Nullable()
                .WithColumn("HubScore").AsDouble().Nullable()
                .WithColumn("AuthorityScore").AsDouble().Nullable()
                .WithColumn("ClusteringCoefficient").AsDouble().Nullable()
                .WithColumn("DistanceToConfirmed").AsInt16().Nullable()
                .WithColumn("ConfirmedWithin1").AsInt32().Nullable()
                .WithColumn("ConfirmedWithin2").AsInt32().Nullable()
                .WithColumn("ConfirmedWithin3").AsInt32().Nullable()
                .WithColumn("DistanceToNotConfirmed").AsInt16().Nullable()
                .WithColumn("PropagationScore").AsDouble().Nullable()
                .WithColumn("Statistics").AsCustom("jsonb").Nullable()
                .WithColumn("FirstSeen").AsDateTime().NotNullable()
                .WithColumn("LastSeen").AsDateTime().NotNullable()
                .WithColumn("ComputedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphNode_Tenant_Community" ON "GraphNode" ("TenantRegistryId", "CommunityId") WHERE "CommunityId" IS NOT NULL""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphNode_Tenant_Component" ON "GraphNode" ("TenantRegistryId", "ComponentId") WHERE "ComponentId" IS NOT NULL""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphNode_Tenant_Hub" ON "GraphNode" ("TenantRegistryId", "Key") WHERE "Hub" = 1""");

            migration.Create.Index("IX_GraphNode_Tenant_Key_Value").OnTable("GraphNode")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("Key").Ascending().OnColumn("Value").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "GraphNode",
                "A node of the tenant-wide graph: one row per (report key name, value) seen on any archived transaction that an active GraphRegistryEdge pairs. Carries the cached graph features the nightly jobs compute (degree, hubs, components, communities, centralities, distance to confirmed true positives, propagation score). Derived; never edited by hand.");
            SchemaComment.OnColumn(migration, "GraphNode", "Key",
                "The ArchiveKey.Key name, which is also the node type (AccountId, DeviceId, Ip).");
            SchemaComment.OnColumn(migration, "GraphNode", "Value",
                "The key value as text, normalised from whichever typed ArchiveKey column was populated.");
            SchemaComment.OnColumn(migration, "GraphNode", "Hub",
                "1 when the node is above its edge definition's hub threshold (a public IP, a payroll account): traversal does not pass through it unless asked.");
            SchemaComment.OnColumn(migration, "GraphNode", "HubOverrideId",
                "Tenant override of hub detection, as GraphHubOverride: 0 none, 1 never a hub, 2 always a hub.");
            SchemaComment.OnColumn(migration, "GraphNode", "HubByEdgeGuids",
                "The GraphRegistryEdge guids under which the node was found to be a hub.");
            SchemaComment.OnColumn(migration, "GraphNode", "Degree", "Distinct neighbours over all edge kinds.");
            SchemaComment.OnColumn(migration, "GraphNode", "DegreeMoney", "Distinct neighbours over money-flow edges.");
            SchemaComment.OnColumn(migration, "GraphNode", "DegreeIdentity",
                "Distinct neighbours over identity-link edges.");
            SchemaComment.OnColumn(migration, "GraphNode", "HubNeighbourCount",
                "How many of the node's neighbours are hubs, kept because sitting behind a shared IP is itself a fact.");
            SchemaComment.OnColumn(migration, "GraphNode", "ResolvedEntityId",
                "The GraphNode this node resolves to after entity resolution; null when not merged.");
            SchemaComment.OnColumn(migration, "GraphNode", "ComponentId",
                "Connected component the node belongs to (the lowest node id in it), from the nightly union-find.");
            SchemaComment.OnColumn(migration, "GraphNode", "ComponentSize", "Size of that component.");
            SchemaComment.OnColumn(migration, "GraphNode", "CommunityId",
                "The GraphCommunity the node belongs to, from the nightly community detection.");
            SchemaComment.OnColumn(migration, "GraphNode", "CoreNumber",
                "k-core number: the densest core the node survives in.");
            SchemaComment.OnColumn(migration, "GraphNode", "PageRank", "PageRank on the hub-pruned tenant graph.");
            SchemaComment.OnColumn(migration, "GraphNode", "HubScore", "HITS hub score.");
            SchemaComment.OnColumn(migration, "GraphNode", "AuthorityScore", "HITS authority score.");
            SchemaComment.OnColumn(migration, "GraphNode", "ClusteringCoefficient",
                "Local clustering coefficient: how many of the node's neighbours are themselves connected.");
            SchemaComment.OnColumn(migration, "GraphNode", "DistanceToConfirmed",
                "Hop distance to the nearest case key whose case closed as Confirmed, capped at 4; null when none within the cap.");
            SchemaComment.OnColumn(migration, "GraphNode", "ConfirmedWithin1",
                "Distinct confirmed case keys within one hop.");
            SchemaComment.OnColumn(migration, "GraphNode", "ConfirmedWithin2",
                "Distinct confirmed case keys within two hops.");
            SchemaComment.OnColumn(migration, "GraphNode", "ConfirmedWithin3",
                "Distinct confirmed case keys within three hops.");
            SchemaComment.OnColumn(migration, "GraphNode", "DistanceToNotConfirmed",
                "Hop distance to the nearest case key whose case closed as Not confirmed, the negative evidence.");
            SchemaComment.OnColumn(migration, "GraphNode", "PropagationScore",
                "Seed propagation score from confirmed and not-confirmed seeds; a score, not a probability.");
            SchemaComment.OnColumn(migration, "GraphNode", "Statistics",
                "Vertex statistics as JSON: sum, mean, min, max, median, variance, skew and kurtosis of inbound and outbound amounts and inter-arrival times, round-amount share, pass-through ratio and median hold.");
            SchemaComment.OnColumn(migration, "GraphNode", "FirstSeen",
                "Earliest archived transaction the node appeared on (UTC).");
            SchemaComment.OnColumn(migration, "GraphNode", "LastSeen",
                "Latest archived transaction the node appeared on (UTC).");
            SchemaComment.OnColumn(migration, "GraphNode", "ComputedDate",
                "When the cached features were last computed (UTC); null until the first nightly run.");
        }

        private static void CreateGraphNodeTag(Migration migration)
        {
            migration.Create.Table("GraphNodeTag")
                .WithColumn("Id").AsInt64().PrimaryKey("GraphNodeTag_pkey").Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("GraphNodeId").AsInt64().NotNullable()
                .WithColumn("Tag").AsString().NotNullable()
                .WithColumn("Distance").AsInt16().NotNullable()
                .WithColumn("Within1").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Within2").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Within3").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ComputedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_GraphNodeTag_Node_Tag").OnTable("GraphNodeTag")
                .OnColumn("GraphNodeId").Ascending().OnColumn("Tag").Ascending().WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphNodeTag_Tenant_Tag" ON "GraphNodeTag" ("TenantRegistryId", "Tag", "Distance") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "GraphNodeTag",
                "Per node and tag name, the graph distance in hops to the nearest transaction or case carrying that tag, with the counts of tagged nodes within one, two and three hops. Rewritten per tenant by every distance cycle; a node absent for a tag is beyond the distance cap.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "GraphNodeId",
                "The node the distances are measured from, matching GraphNode.Id.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "Tag", "The tag name.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "Distance",
                "Hops from the node to the nearest node carrying the tag; 0 when the node itself carries it.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "Within1",
                "Number of nodes carrying the tag within one hop.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "Within2",
                "Number of nodes carrying the tag within two hops.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "Within3",
                "Number of nodes carrying the tag within three hops.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "ComputedDate",
                "When the distance cycle that wrote the row ran (UTC).");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "GraphNodeTag", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void CreateGraphPattern(Migration migration)
        {
            migration.Create.Table("GraphPattern")
                .WithColumn("Id").AsInt64().PrimaryKey("GraphPattern_pkey").Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("AnchorNodeId").AsInt64().NotNullable()
                .WithColumn("Score").AsDouble().NotNullable()
                .WithColumn("WindowFrom").AsDateTime().NotNullable()
                .WithColumn("WindowTo").AsDateTime().NotNullable()
                .WithColumn("Parameters").AsCustom("jsonb").Nullable()
                .WithColumn("ArchiveIds").AsCustom("bigint[]").Nullable()
                .WithColumn("MemberCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CaseId").AsInt32().Nullable()
                .WithColumn("StateId").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("FirstDetectedDate").AsDateTime().NotNullable()
                .WithColumn("LastDetectedDate").AsDateTime().NotNullable()
                .WithColumn("DecidedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_GraphPattern_Identity").OnTable("GraphPattern")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("KindId").Ascending().OnColumn("AnchorNodeId")
                .Ascending().OnColumn("WindowFrom").Ascending().WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE INDEX "IX_GraphPattern_Tenant_State" ON "GraphPattern" ("TenantRegistryId", "StateId", "LastDetectedDate" DESC)""");

            SchemaComment.OnTable(migration, "GraphPattern",
                "A motif instance found by the pattern detectors over the money-flow events (fan-in, fan-out, gather-scatter, scatter-gather, temporal cycle, pass-through, smurfing, structuring window, dense block), with its members, parameters, score and the archive ids that are its evidence.");
            SchemaComment.OnColumn(migration, "GraphPattern", "KindId",
                "As GraphPatternKind: 1 FanOut, 2 FanIn, 3 GatherScatter, 4 ScatterGather, 5 TemporalCycle, 6 PassThrough, 7 SmurfTypeOne, 8 SmurfTypeTwo, 9 StructuringWindow, 10 DenseBlock.");
            SchemaComment.OnColumn(migration, "GraphPattern", "AnchorNodeId",
                "The node the instance is anchored on, matching GraphNode.Id.");
            SchemaComment.OnColumn(migration, "GraphPattern", "Score",
                "Detector score; its meaning depends on the kind and is stated in Parameters.");
            SchemaComment.OnColumn(migration, "GraphPattern", "WindowFrom",
                "Start of the period the instance covers (UTC).");
            SchemaComment.OnColumn(migration, "GraphPattern", "WindowTo",
                "End of the period the instance covers (UTC).");
            SchemaComment.OnColumn(migration, "GraphPattern", "Parameters",
                "Detector parameters and measured values as JSON.");
            SchemaComment.OnColumn(migration, "GraphPattern", "ArchiveIds",
                "Archive ids of the transactions that form the instance.");
            SchemaComment.OnColumn(migration, "GraphPattern", "MemberCount", "Number of nodes in the instance.");
            SchemaComment.OnColumn(migration, "GraphPattern", "CaseId",
                "The case opened from the pattern, when one was.");
            SchemaComment.OnColumn(migration, "GraphPattern", "StateId",
                "As GraphPatternState: 1 New, 2 Seen, 3 Dismissed, 4 Cased.");
            SchemaComment.OnColumn(migration, "GraphPattern", "FirstDetectedDate",
                "When a detector first found the instance (UTC).");
            SchemaComment.OnColumn(migration, "GraphPattern", "LastDetectedDate",
                "When a detector last found the instance (UTC).");
            SchemaComment.OnColumn(migration, "GraphPattern", "DecidedUser",
                "The user who last marked the instance seen, dismissed or cased. Null while it is new.");
            SchemaComment.OnColumn(migration, "GraphPattern", "DecidedDate",
                "When that decision was made (UTC). Null while it is new.");
        }

        private static void CreateGraphPatternNode(Migration migration)
        {
            migration.Create.Table("GraphPatternNode")
                .WithColumn("Id").AsInt64().PrimaryKey("GraphPatternNode_pkey").Identity()
                .WithColumn("GraphPatternId").AsInt64().NotNullable()
                .WithColumn("GraphNodeId").AsInt64().NotNullable()
                .WithColumn("Role").AsString().NotNullable();

            migration.Create.Index("IX_GraphPatternNode_Node").OnTable("GraphPatternNode").OnColumn("GraphNodeId")
                .Ascending();

            migration.Create.Index("IX_GraphPatternNode_Pattern").OnTable("GraphPatternNode").OnColumn("GraphPatternId")
                .Ascending();

            SchemaComment.OnTable(migration, "GraphPatternNode",
                "The members of a GraphPattern with their role (source, intermediary, sink, member).");
            SchemaComment.OnColumn(migration, "GraphPatternNode", "GraphPatternId",
                "The pattern instance the member belongs to, matching GraphPattern.Id.");
            SchemaComment.OnColumn(migration, "GraphPatternNode", "GraphNodeId",
                "The node that is the member, matching GraphNode.Id.");
            SchemaComment.OnColumn(migration, "GraphPatternNode", "Role",
                "The part the node plays in the instance: source, intermediary, sink or member.");
        }

        private static void CreateGraphRegistry(Migration migration)
        {
            migration.Create.Table("GraphRegistry")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("ContextKindId").AsInt16().Nullable()
                .WithColumn("DefaultLayoutId").AsInt16().Nullable()
                .WithColumn("DefaultHops").AsInt16().Nullable()
                .WithColumn("DefaultWindowDays").AsInt32().Nullable()
                .WithColumn("RenderCap").AsInt32().Nullable()
                .WithColumn("HubPolicyId").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("DefaultWindowInterval").AsString().Nullable()
                .WithColumn("DefaultWindowValue").AsInt32().Nullable();

            migration.Create.Index("IX_GraphRegistry_Guid").OnTable("GraphRegistry").OnColumn("Guid").Ascending();

            migration.Create.Index("IX_GraphRegistry_TenantRegistryId_Deleted").OnTable("GraphRegistry")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("Deleted").Ascending();

            SchemaComment.OnTable(migration, "GraphRegistry",
                "A named graph configuration of a tenant: which kinds of edge are derived from the archived report keys, and how the graph is shown by default. It is a standalone tool, listed in the Graph directory, and a Case Workflow may reference one so that the case page shows the network around the case key. Mirrors VisualisationRegistry.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "Id", "Server-assigned identity of the graph registry.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "Guid",
                "Globally unique identifier used by Case Workflows and role grants to address the registry.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "TenantRegistryId",
                "The tenant the registry belongs to.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "Name",
                "Display name, unique per tenant (case-insensitive).");
            SchemaComment.OnColumn(migration, "GraphRegistry", "Active",
                "1 when the registry is in use: its edges are built and it can be shown.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "Locked", "1 when the registry is read-only.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "ContextKindId",
                "Where the registry is shown, as VisualisationContextKind: 1 Directory, 2 Case.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "DefaultLayoutId",
                "Layout the canvas opens with, as GraphLayout: 1 Force, 2 Radial, 3 Flow, 4 Hierarchy.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "DefaultHops",
                "How many hops the neighbourhood opens with, 1 to 3.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "DefaultWindowDays",
                "Calculated by the application from DefaultWindowInterval and DefaultWindowValue on every write; kept for queries. The time window in days the canvas opens with.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "RenderCap",
                "The most nodes drawn before clusters collapse into one node; at most 150.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "HubPolicyId",
                "How hubs are treated on the canvas, as GraphHubPolicy: 1 Hidden, 2 Collapsed.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "Description",
                "Optional free text the user enters to describe what this Graph Registry is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "DefaultWindowInterval",
                "Unit of the time window the canvas opens with: d days, m months of 30 days, y years of 365 days. Read with DefaultWindowValue.");
            SchemaComment.OnColumn(migration, "GraphRegistry", "DefaultWindowValue",
                "How many DefaultWindowInterval units the time window the canvas opens with lasts. Null means 30 days.");
        }

        private static void CreateGraphRegistryEdge(Migration migration)
        {
            migration.Create.Table("GraphRegistryEdge")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("GraphRegistryId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("KindId").AsInt16().Nullable()
                .WithColumn("FromKey").AsString().Nullable()
                .WithColumn("ToKey").AsString().Nullable()
                .WithColumn("FromNodeKey").AsString().Nullable()
                .WithColumn("ToNodeKey").AsString().Nullable()
                .WithColumn("AmountKey").AsString().Nullable()
                .WithColumn("HalfLifeDays").AsInt32().Nullable()
                .WithColumn("KindPrior").AsDouble().Nullable()
                .WithColumn("HubThreshold").AsInt32().Nullable()
                .WithColumn("MinimumAmount").AsDouble().Nullable()
                .WithColumn("Hard").AsInt16().Nullable()
                .WithColumn("Restricted").AsInt16().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("IconName").AsString().Nullable()
                .WithColumn("FromNodeIcon").AsString().Nullable()
                .WithColumn("ToNodeIcon").AsString().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("EntityAnalysisModelGuid").AsGuid().Nullable()
                .WithColumn("HalfLifeInterval").AsString().Nullable()
                .WithColumn("HalfLifeValue").AsInt32().Nullable();

            migration.Create.Index("IX_GraphRegistryEdge_GraphRegistryId_Deleted").OnTable("GraphRegistryEdge")
                .OnColumn("GraphRegistryId").Ascending().OnColumn("Deleted").Ascending();

            migration.Create.Index("IX_GraphRegistryEdge_Guid").OnTable("GraphRegistryEdge").OnColumn("Guid")
                .Ascending();

            SchemaComment.OnTable(migration, "GraphRegistryEdge",
                "One kind of edge derived for a GraphRegistry: two report keys (ArchiveKey.Key names) that occur on the same archived transaction make an edge between their values. Everything else about the graph (nodes, weights, hubs, communities, features) is derived from these rows by the graph jobs.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "GraphRegistryId", "The parent registry.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "Guid",
                "Globally unique identifier; derived GraphEdge rows carry it as GraphRegistryEdgeGuid.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "Name",
                "Edge type as shown in the legend and the edge filter, such as Shares device or Pays. Unique within the registry.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "KindId",
                "Kind of edge, as GraphEdgeKind: 1 Identity link (undirected, a key shares an identifier), 2 Money flow (directed, from pays to), 3 Ownership (directed), 4 Resolution (same entity, written by the resolver and never configured), 5 Case (the system In case edge, never configured).");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "FromKey",
                "The ArchiveKey.Key whose value is the from node, usually the account or customer key.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "ToKey",
                "The ArchiveKey.Key whose value is the to node, such as a device id, an IP or a beneficiary account.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "FromNodeKey",
                "The node type the from value is stored under; null means FromKey. Lets a counterparty field such as ToAccountId land on the same node type as AccountId so chains connect.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "ToNodeKey",
                "The node type the to value is stored under; null means ToKey.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "AmountKey",
                "For money flow, the ArchiveKey.Key holding the amount; the field must itself be flagged Report Table on the model.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "HalfLifeDays",
                "Calculated by the application from HalfLifeInterval and HalfLifeValue on every write; kept for queries. Half-life in days of the recency decay applied to the edge weight.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "KindPrior",
                "Prior strength of this edge type in weights and propagation, 0 to 1.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "HubThreshold",
                "Distinct from-nodes above which a to-node is a hub; null means the 99.9th percentile of the degree distribution, recomputed hourly.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "MinimumAmount",
                "Money flow below this amount is not an edge.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "Hard",
                "1 when the link is hard evidence of the same controller (national id, card, bank account, phone) and collapses into one resolved entity; 0 for a soft link (device, IP, address) that stays a weighted edge.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "Restricted",
                "1 when the edge is visible only to roles granted on the registry.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "Active",
                "1 when edges of this kind are built and shown.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "Locked", "1 when the row is read-only.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "IconName",
                "Lucide icon name drawn on the link in the graph and the legend; null draws a plain line.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "FromNodeIcon",
                "Lucide icon name for the node type of the from node; null lets the graph choose one from the node key name.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "ToNodeIcon",
                "Lucide icon name for the node type of the to node; null lets the graph choose one from the node key name.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "Description",
                "Optional free text the user enters to describe what this Graph Registry Edge is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "EntityAnalysisModelGuid",
                "The model whose transactions make this edge. Null means every model of the tenant that carries both fields: rows written before this column existed, and the system case edge.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "HalfLifeInterval",
                "Unit of the half-life of the recency decay: d days, m months of 30 days, y years of 365 days. Read with HalfLifeValue.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdge", "HalfLifeValue",
                "How many HalfLifeInterval units the half-life of the recency decay lasts. Null means 90 days.");
        }

        private static void CreateGraphRegistryEdgeVersion(Migration migration)
        {
            migration.Create.Table("GraphRegistryEdgeVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("GraphRegistryEdgeId").AsInt32().Nullable()
                .WithColumn("GraphRegistryId").AsInt32().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("KindId").AsInt16().Nullable()
                .WithColumn("FromKey").AsString().Nullable()
                .WithColumn("ToKey").AsString().Nullable()
                .WithColumn("FromNodeKey").AsString().Nullable()
                .WithColumn("ToNodeKey").AsString().Nullable()
                .WithColumn("AmountKey").AsString().Nullable()
                .WithColumn("HalfLifeDays").AsInt32().Nullable()
                .WithColumn("KindPrior").AsDouble().Nullable()
                .WithColumn("HubThreshold").AsInt32().Nullable()
                .WithColumn("MinimumAmount").AsDouble().Nullable()
                .WithColumn("Hard").AsInt16().Nullable()
                .WithColumn("Restricted").AsInt16().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("IconName").AsString().Nullable()
                .WithColumn("FromNodeIcon").AsString().Nullable()
                .WithColumn("ToNodeIcon").AsString().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("EntityAnalysisModelGuid").AsGuid().Nullable()
                .WithColumn("HalfLifeInterval").AsString().Nullable()
                .WithColumn("HalfLifeValue").AsInt32().Nullable();

            migration.Create.Index("IX_GraphRegistryEdgeVersion_GraphRegistryEdgeId")
                .OnTable("GraphRegistryEdgeVersion")
                .OnColumn("GraphRegistryEdgeId").Ascending();

            SchemaComment.OnTable(migration, "GraphRegistryEdgeVersion",
                "Version history of GraphRegistryEdge: a copy of the row as it was before each update.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "GraphRegistryEdgeId",
                "The row this earlier state belongs to, matching GraphRegistryEdge.Id.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "GraphRegistryId", "The parent registry.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "Name",
                "Edge type as shown in the legend and the edge filter, such as Shares device or Pays. Unique within the registry.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "KindId",
                "Kind of edge, as GraphEdgeKind: 1 Identity link (undirected, a key shares an identifier), 2 Money flow (directed, from pays to), 3 Ownership (directed), 4 Resolution (same entity, written by the resolver and never configured), 5 Case (the system In case edge, never configured).");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "FromKey",
                "The ArchiveKey.Key whose value is the from node, usually the account or customer key.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "ToKey",
                "The ArchiveKey.Key whose value is the to node, such as a device id, an IP or a beneficiary account.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "FromNodeKey",
                "The node type the from value is stored under; null means FromKey. Lets a counterparty field such as ToAccountId land on the same node type as AccountId so chains connect.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "ToNodeKey",
                "The node type the to value is stored under; null means ToKey.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "AmountKey",
                "For money flow, the ArchiveKey.Key holding the amount; the field must itself be flagged Report Table on the model.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "HalfLifeDays",
                "Half-life in days of the recency decay applied to the edge weight.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "KindPrior",
                "Prior strength of this edge type in weights and propagation, 0 to 1.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "HubThreshold",
                "Distinct from-nodes above which a to-node is a hub; null means the 99.9th percentile of the degree distribution, recomputed hourly.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "MinimumAmount",
                "Money flow below this amount is not an edge.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "Hard",
                "1 when the link is hard evidence of the same controller (national id, card, bank account, phone) and collapses into one resolved entity; 0 for a soft link (device, IP, address) that stays a weighted edge.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "Restricted",
                "1 when the edge is visible only to roles granted on the registry.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "Active",
                "1 when edges of this kind are built and shown.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "Locked", "1 when the row is read-only.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "IconName",
                "Lucide icon name drawn on the link in the graph and the legend; null draws a plain line.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "FromNodeIcon",
                "Lucide icon name for the node type of the from node; null lets the graph choose one from the node key name.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "ToNodeIcon",
                "Lucide icon name for the node type of the to node; null lets the graph choose one from the node key name.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "Description",
                "The Description the Graph Registry Edge carried at the moment this superseded version was copied out of the live row in GraphRegistryEdge.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "EntityAnalysisModelGuid",
                "The model whose transactions make this edge. Null means every model of the tenant that carries both fields: rows written before this column existed, and the system case edge.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "HalfLifeInterval",
                "Version history copy of GraphRegistryEdge.HalfLifeInterval.");
            SchemaComment.OnColumn(migration, "GraphRegistryEdgeVersion", "HalfLifeValue",
                "Version history copy of GraphRegistryEdge.HalfLifeValue.");
        }

        private static void CreateGraphRegistryRole(Migration migration)
        {
            migration.Create.Table("GraphRegistryRole")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("GraphRegistryGuid").AsGuid().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("RoleRegistryGuid").AsGuid().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable();

            migration.Create.Index("IX_GraphRegistryRole_GraphRegistryGuid_Deleted").OnTable("GraphRegistryRole")
                .OnColumn("GraphRegistryGuid").Ascending().OnColumn("Deleted").Ascending();

            SchemaComment.OnTable(migration, "GraphRegistryRole",
                "Role grants on a GraphRegistry: which roles may see it in the directory, on a case, and may see its restricted edges.");
            SchemaComment.OnColumn(migration, "GraphRegistryRole", "GraphRegistryGuid",
                "The registry granted, matching Guid on GraphRegistry.");
            SchemaComment.OnColumn(migration, "GraphRegistryRole", "RoleRegistryGuid",
                "The role granted, matching Guid on RoleRegistry.");
            SchemaComment.OnColumn(migration, "GraphRegistryRole", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
        }

        private static void CreateGraphRegistryVersion(Migration migration)
        {
            migration.Create.Table("GraphRegistryVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("GraphRegistryId").AsInt32().Nullable()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("Locked").AsInt16().Nullable()
                .WithColumn("ContextKindId").AsInt16().Nullable()
                .WithColumn("DefaultLayoutId").AsInt16().Nullable()
                .WithColumn("DefaultHops").AsInt16().Nullable()
                .WithColumn("DefaultWindowDays").AsInt32().Nullable()
                .WithColumn("RenderCap").AsInt32().Nullable()
                .WithColumn("HubPolicyId").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("InheritedId").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("DefaultWindowInterval").AsString().Nullable()
                .WithColumn("DefaultWindowValue").AsInt32().Nullable();

            migration.Create.Index("IX_GraphRegistryVersion_GraphRegistryId").OnTable("GraphRegistryVersion")
                .OnColumn("GraphRegistryId").Ascending();

            SchemaComment.OnTable(migration, "GraphRegistryVersion",
                "Version history of GraphRegistry: a copy of the row as it was before each update.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "Id",
                "Server-assigned identity of the graph registry.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "GraphRegistryId",
                "The row this earlier state belongs to, matching GraphRegistry.Id.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "TenantRegistryId",
                "The tenant the registry belongs to.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "Name",
                "Display name, unique per tenant (case-insensitive).");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "Active",
                "1 when the registry is in use: its edges are built and it can be shown.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "Locked", "1 when the registry is read-only.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "ContextKindId",
                "Where the registry is shown, as VisualisationContextKind: 1 Directory, 2 Case.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "DefaultLayoutId",
                "Layout the canvas opens with, as GraphLayout: 1 Force, 2 Radial, 3 Flow, 4 Hierarchy.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "DefaultHops",
                "How many hops the neighbourhood opens with, 1 to 3.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "DefaultWindowDays",
                "The time window in days the canvas opens with.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "RenderCap",
                "The most nodes drawn before clusters collapse into one node; at most 150.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "HubPolicyId",
                "How hubs are treated on the canvas, as GraphHubPolicy: 1 Hidden, 2 Collapsed.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "Description",
                "The Description the Graph Registry carried at the moment this superseded version was copied out of the live row in GraphRegistry.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "DefaultWindowInterval",
                "Version history copy of GraphRegistry.DefaultWindowInterval.");
            SchemaComment.OnColumn(migration, "GraphRegistryVersion", "DefaultWindowValue",
                "Version history copy of GraphRegistry.DefaultWindowValue.");
        }

        private static void CreateGraphEdgeEvent(Migration migration)
        {
            migration.Execute.Sql("""
                                  CREATE TABLE "GraphEdgeEvent" (
                                      "Id" bigint GENERATED ALWAYS AS IDENTITY,
                                      "TenantRegistryId" integer NOT NULL,
                                      "GraphEdgeId" bigint NOT NULL,
                                      "ArchiveId" bigint NOT NULL,
                                      "EntityAnalysisModelInstanceEntryGuid" uuid NOT NULL,
                                      "ArchiveKeyVersion" integer NULL,
                                      "OccurredDate" timestamp without time zone NOT NULL,
                                      "Amount" double precision NULL,
                                      "Retracted" smallint NOT NULL DEFAULT 0,
                                      PRIMARY KEY ("OccurredDate", "Id")
                                  ) PARTITION BY RANGE ("OccurredDate");
                                  CREATE INDEX "IX_GraphEdgeEvent_Edge_Time" ON "GraphEdgeEvent" ("GraphEdgeId", "OccurredDate") INCLUDE ("Amount", "ArchiveId", "Retracted");
                                  CREATE INDEX "IX_GraphEdgeEvent_Entry" ON "GraphEdgeEvent" ("EntityAnalysisModelInstanceEntryGuid");
                                  CREATE INDEX "IX_GraphEdgeEvent_Time" ON "GraphEdgeEvent" USING brin ("OccurredDate");
                                  CREATE TABLE "GraphEdgeEventDefault" PARTITION OF "GraphEdgeEvent" DEFAULT;
                                  """);

            migration.Execute.Sql("""
                                  DO $partitions$
                                  DECLARE
                                      month_start date := date_trunc('month', now())::date - interval '13 months';
                                      month_end date;
                                      partition_name text;
                                  BEGIN
                                      WHILE month_start <= date_trunc('month', now())::date + interval '3 months' LOOP
                                          month_end := (month_start + interval '1 month')::date;
                                          partition_name := 'GraphEdgeEvent_' || to_char(month_start, 'YYYYMM');
                                          EXECUTE format('CREATE TABLE IF NOT EXISTS %I PARTITION OF "GraphEdgeEvent" FOR VALUES FROM (%L) TO (%L)', partition_name, month_start, month_end);
                                          month_start := month_end;
                                      END LOOP;
                                  END
                                  $partitions$;
                                  """);

            SchemaComment.OnTable(migration, "GraphEdgeEvent",
                "One row per archived transaction that created or reinforced a GraphEdge: the evidence behind every edge, the source of flow tracing and playback, and the link from the picture to the Journal. Partitioned by month on OccurredDate.");
            SchemaComment.OnColumn(migration, "GraphEdgeEvent", "GraphEdgeId",
                "The edge the event created or reinforced, matching GraphEdge.Id.");
            SchemaComment.OnColumn(migration, "GraphEdgeEvent", "ArchiveId", "The Archive row the event comes from.");
            SchemaComment.OnColumn(migration, "GraphEdgeEvent", "EntityAnalysisModelInstanceEntryGuid",
                "The transaction entry guid, shared with Archive and ArchiveKey.");
            SchemaComment.OnColumn(migration, "GraphEdgeEvent", "ArchiveKeyVersion",
                "ArchiveKey.Version the event was built from, so reprocessing can retract it.");
            SchemaComment.OnColumn(migration, "GraphEdgeEvent", "OccurredDate",
                "Archive.ReferenceDate when present, else CreatedDate (UTC).");
            SchemaComment.OnColumn(migration, "GraphEdgeEvent", "Amount",
                "The amount key value for money flow; null otherwise.");
            SchemaComment.OnColumn(migration, "GraphEdgeEvent", "Retracted",
                "1 when reprocessing replaced the transaction's keys and this event no longer counts.");
        }
    }
}