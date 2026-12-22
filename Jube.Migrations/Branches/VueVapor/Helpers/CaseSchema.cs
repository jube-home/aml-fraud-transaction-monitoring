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
    using System.Data;
    using FluentMigrator;

    public static class CaseSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseAnalystAssessment(migration);
            CreateCaseLink(migration);
            CreateCaseQaReview(migration);
            CreateCaseRiskAssessment(migration);
            CreateCaseSearchFilter(migration);
            CreateCaseServiceLevelBreach(migration);
            CreateCaseSimilarityComponent(migration);
            CreateCaseSimilarityComponentFrequency(migration);
            CreateCaseStatusTransition(migration);
            CreateCaseView(migration);
            CreateUserNotification(migration);
            CreateUserPreference(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterCase(migration);
            AlterCaseEvent(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_CaseRiskAssessment_CaseId_Case_Id").FromTable("CaseRiskAssessment")
                .ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id").OnDelete(Rule.Cascade);

            migration.Create.ForeignKey("FK_CaseSearchFilter_CaseWorkflowId_CaseWorkflow_Id")
                .FromTable("CaseSearchFilter").ForeignColumn("CaseWorkflowId")
                .ToTable("CaseWorkflow").PrimaryColumn("Id").OnDelete(Rule.Cascade);

            migration.Create.ForeignKey("FK_CaseStatusTransition_CaseId_Case_Id").FromTable("CaseStatusTransition")
                .ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id").OnDelete(Rule.Cascade);

            migration.Create.ForeignKey("FK_CaseView_CaseId_Case_Id").FromTable("CaseView").ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id").OnDelete(Rule.Cascade);
        }

        private static void CreateCaseAnalystAssessment(Migration migration)
        {
            migration.Create.Table("CaseAnalystAssessment")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("LikelihoodId").AsInt16().NotNullable()
                .WithColumn("Reason").AsString(1000).NotNullable()
                .WithColumn("ComputedSequence").AsInt32().Nullable()
                .WithColumn("ComputedLikelihoodProbability").AsDouble().Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("WithdrawnUser").AsString().Nullable()
                .WithColumn("WithdrawnDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseAnalystAssessment_Case" ON "CaseAnalystAssessment" ("CaseId", "Id" DESC)""");

            migration.Create.Index("IX_CaseAnalystAssessment_Guid").OnTable("CaseAnalystAssessment").OnColumn("Guid")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseAnalystAssessment",
                "An analyst's own view of how likely a case is to be confirmed, kept beside the computed likelihood. It never replaces the computed value and never feeds the ranking. Append only; the latest row of a case that is not withdrawn is current.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "TenantRegistryId",
                "The tenant the case belongs to.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "CaseId", "The case assessed.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "LikelihoodId",
                "Enumeration (CaseAnalystLikelihood): the analyst's view. 1 Low, 2 Medium, 3 High.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "Reason", "Why the analyst holds this view.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "ComputedSequence",
                "The Sequence of the CaseRiskAssessment in force when the view was recorded. Empty when the case had not been assessed.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "ComputedLikelihoodProbability",
                "The computed likelihood in force when the view was recorded, 0 to 1, so the two can be compared later.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "CreatedUser",
                "The analyst who recorded the view.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "WithdrawnUser",
                "The analyst who withdrew the view; always its author.");
            SchemaComment.OnColumn(migration, "CaseAnalystAssessment", "WithdrawnDate",
                "When the view was withdrawn. Empty while it stands.");
        }

        private static void CreateCaseLink(Migration migration)
        {
            migration.Create.Table("CaseLink")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseIdLow").AsInt32().NotNullable()
                .WithColumn("CaseIdHigh").AsInt32().NotNullable()
                .WithColumn("Reason").AsString(500).Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_CaseLink_High").OnTable("CaseLink").OnColumn("CaseIdHigh").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_CaseLink_Pair" ON "CaseLink" ("CaseIdLow", "CaseIdHigh") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "CaseLink",
                "An analyst-made link saying two cases are related, for example two accounts of one scam. Symmetrical: stored once with the lower case id first.");
            SchemaComment.OnColumn(migration, "CaseLink", "CaseIdLow", "The lower of the two linked case ids.");
            SchemaComment.OnColumn(migration, "CaseLink", "CaseIdHigh", "The higher of the two linked case ids.");
            SchemaComment.OnColumn(migration, "CaseLink", "Reason", "Optional free text on why the cases are linked.");
            SchemaComment.OnColumn(migration, "CaseLink", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "CaseLink", "DeletedDate", "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "CaseLink", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void CreateCaseQaReview(Migration migration)
        {
            migration.Create.Table("CaseQaReview")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("ReviewerUser").AsString().NotNullable()
                .WithColumn("AnalystVerdictId").AsInt16().NotNullable()
                .WithColumn("AgentVerdictId").AsInt16().Nullable()
                .WithColumn("CaseAgentRunGuid").AsGuid().Nullable()
                .WithColumn("Comment").AsString(1000).Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Execute.Sql("""CREATE INDEX "IX_CaseQaReview_Case" ON "CaseQaReview" ("CaseId", "Id" DESC)""");

            migration.Create.Index("IX_CaseQaReview_Guid").OnTable("CaseQaReview").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseQaReview",
                "A quality review of a closed case that was picked for sampling: a second person judges how the case was handled and, when the triage agent made a recommendation, how good that recommendation was. Append only; the latest review of a case is current.");
            SchemaComment.OnColumn(migration, "CaseQaReview", "TenantRegistryId", "The tenant the case belongs to.");
            SchemaComment.OnColumn(migration, "CaseQaReview", "CaseId", "The case reviewed.");
            SchemaComment.OnColumn(migration, "CaseQaReview", "ReviewerUser",
                "The reviewer, who is never the user who closed the case.");
            SchemaComment.OnColumn(migration, "CaseQaReview", "AnalystVerdictId",
                "Enumeration (CaseQaVerdict): how the analyst handled the case. 1 Pass, 2 Fail, 3 Not applicable.");
            SchemaComment.OnColumn(migration, "CaseQaReview", "AgentVerdictId",
                "Enumeration (CaseQaVerdict): how good the triage agent recommendation was. Empty when there was none.");
            SchemaComment.OnColumn(migration, "CaseQaReview", "CaseAgentRunGuid",
                "The triage recommendation judged, when AgentVerdictId is given. Joins CaseAgentRun on Guid.");
            SchemaComment.OnColumn(migration, "CaseQaReview", "Comment", "Optional free text from the reviewer.");
        }

        private static void CreateCaseRiskAssessment(Migration migration)
        {
            migration.Create.Table("CaseRiskAssessment")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("Sequence").AsInt32().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("TriggerId").AsInt16().NotNullable()
                .WithColumn("MethodId").AsInt16().NotNullable()
                .WithColumn("MethodVersion").AsInt32().Nullable()
                .WithColumn("BaseRate").AsDouble().Nullable()
                .WithColumn("LikelihoodProbability").AsDouble().NotNullable()
                .WithColumn("LikelihoodBandId").AsInt16().NotNullable()
                .WithColumn("EvidenceCount").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ContributionsJson").AsCustom("jsonb").Nullable()
                .WithColumn("ImpactId").AsInt16().NotNullable()
                .WithColumn("ImpactComponentsJson").AsCustom("jsonb").Nullable()
                .WithColumn("LaneId").AsInt16().NotNullable()
                .WithColumn("LaneReason").AsString().Nullable()
                .WithColumn("NextDeadlineDate").AsDateTime().Nullable()
                .WithColumn("DeadlineBreached").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ExpectedHarm").AsDouble().NotNullable()
                .WithColumn("Priority").AsInt32().NotNullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_CaseRiskAssessment_CaseId_Sequence_Desc" ON "CaseRiskAssessment" ("CaseId", "Sequence" DESC)""");

            migration.Create.Index("IX_CaseRiskAssessment_CreatedDate").OnTable("CaseRiskAssessment")
                .OnColumn("CreatedDate").Ascending();

            SchemaComment.OnTable(migration, "CaseRiskAssessment",
                "An immutable record of one computed risk assessment of a Case: how likely it is to be confirmed a true positive, how bad it would be if real, how urgent it is, and the Priority those three produce. A new row is written each time the risk is recomputed and no row is ever changed, so the latest row is what the Cases page shows and the earlier rows are the case risk history. Likelihood, impact and urgency are stored separately and Priority is never meaningful without them.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "Id",
                "Server-assigned identity of the assessment.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "CaseId",
                "The Case assessed; the assessments are removed with the case.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "Sequence",
                "One-based position of this assessment in the case's history. The highest sequence for a case is its current assessment.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "CreatedDate",
                "When the assessment was computed (UTC).");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "TriggerId",
                "What caused the recompute. 1 Initial, 2 Activation attached, 3 Linked key changed, 4 Neighbour tagged, 5 Diary or lane threshold, 6 Payment hold, 7 Finding recorded, 8 Typology changed, 9 Risk model changed, 10 Scheduled sweep, 11 Entity rating changed.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "MethodId",
                "How the likelihood was produced. 1 Cold start (calibrated evidence combination, not yet verified against outcomes), 2 Learned (a trained and promoted combiner).");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "MethodVersion",
                "Version of the learned combiner that produced the likelihood; null for cold start.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "BaseRate",
                "Share of closed cases in this Case Workflow confirmed true positive, the starting point the evidence moved the likelihood away from; null when the workflow has no closed cases yet.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "LikelihoodProbability",
                "Probability, between 0 and 1, that the case will be confirmed a true positive.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "LikelihoodBandId",
                "Band of the likelihood. 1 Unlikely (below 25 percent), 2 Possible (25 to below 50), 3 Likely (50 to below 75), 4 Very likely (75 percent or more).");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "EvidenceCount",
                "How many comparable closed cases stand behind the likelihood; zero means the figure is a cold-start estimate that has not been checked against outcomes.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "ContributionsJson",
                "Every piece of evidence that moved the likelihood, as a list with family, label, source, log-odds contribution after shrinkage and whether it was discounted for sharing inputs. The contributions sum exactly to the log-odds distance from the base rate.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "ImpactId",
                "Severity if the case is real. 1 Minimal, 2 Low, 3 Moderate, 4 High, 5 Severe. Never depends on the likelihood.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "ImpactComponentsJson",
                "The components that produced the impact: typology severity, money band, exposure uplift and breadth uplift, each with its value and source.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "LaneId",
                "Urgency lane, which orders cases before Priority does. 1 Live money, 2 Mandatory, 3 Deadline near, 4 Standard.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "LaneReason",
                "Plain statement of why the case is in its lane, for example which diary or rule put it there.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "NextDeadlineDate",
                "The next obligation the case must meet (UTC), such as a regulatory diary; null when there is none.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "DeadlineBreached",
                "1 when the next deadline has already passed, which keeps the case in the Deadline near lane; otherwise 0.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "ExpectedHarm",
                "Likelihood multiplied by the weight of the impact band; the quantity Priority is scaled from.");
            SchemaComment.OnColumn(migration, "CaseRiskAssessment", "Priority",
                "Expected harm scaled to 0 to 100 for display and sorting within a lane. Always shown with its likelihood, impact and lane.");
        }

        private static void CreateCaseSearchFilter(Migration migration)
        {
            migration.Create.Table("CaseSearchFilter")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("CaseWorkflowId").AsInt32().NotNullable()
                .WithColumn("Name").AsString(256).NotNullable()
                .WithColumn("FilterJson").AsCustom("jsonb").Nullable()
                .WithColumn("SelectJson").AsCustom("jsonb").Nullable()
                .WithColumn("SharedRoleRegistryGuid").AsGuid().Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_CaseSearchFilter_CaseWorkflowId").OnTable("CaseSearchFilter")
                .OnColumn("CaseWorkflowId").Ascending();

            migration.Create.Index("IX_CaseSearchFilter_CreatedUser").OnTable("CaseSearchFilter")
                .OnColumn("CreatedUser").Ascending();

            migration.Create.Index("IX_CaseSearchFilter_Guid").OnTable("CaseSearchFilter").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_CaseSearchFilter_Owner_Workflow_Name" ON "CaseSearchFilter" ("CreatedUser", "CaseWorkflowId", (lower("Name"::text))) WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "CaseSearchFilter",
                "A search saved by one user for the Cases page: the query-builder selection and filter they composed against one Case Workflow. It is private to its owner unless shared with a role, is never versioned or put through maker-checker (unlike a Case Workflow Filter, which an administrator defines for everyone), and holds only the builder JSON: the SQL is compiled again from it on every run, so it can never reach more cases than the user and the Case Workflow roles already allow.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "Id",
                "Server-assigned identity of the saved search.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "Guid",
                "Public identifier of the saved search, used in the address and by the agent tools.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "CaseWorkflowId",
                "The Case Workflow the search is composed against; the search is removed with the workflow.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "Name",
                "The owner's name for the search, unique for that owner within the Case Workflow ignoring case.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "FilterJson",
                "The query-builder condition tree, as the Case Filter Builder emits it. The SQL is compiled from this on every run and is never stored.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "SelectJson",
                "The query-builder column selection and ordering, as the Case Filter Builder emits it. This is what lets a saved search work as a report.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "SharedRoleRegistryGuid",
                "When set, every user holding that role can also run the search; only the owner can change or delete it. Null means private to the owner.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "CreatedUser",
                "The user that owns the saved search.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "CreatedDate",
                "When the saved search was created (UTC).");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "UpdatedUser",
                "The user that last changed the saved search.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "UpdatedDate",
                "When the saved search was last changed (UTC).");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "Version",
                "Optimistic-concurrency version, raised by one on every change.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "CaseSearchFilter", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void CreateCaseServiceLevelBreach(Migration migration)
        {
            migration.Create.Table("CaseServiceLevelBreach")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("DimensionId").AsInt16().NotNullable()
                .WithColumn("BreachedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_CaseServiceLevelBreach_BreachedDate").OnTable("CaseServiceLevelBreach")
                .OnColumn("BreachedDate").Ascending();

            migration.Create.Index("IX_CaseServiceLevelBreach_CaseDimension").OnTable("CaseServiceLevelBreach")
                .OnColumn("CaseId").Ascending().OnColumn("DimensionId").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseServiceLevelBreach",
                "One row per case and service level dimension that has been found in breach, so the breach is recorded and notified once however many sweeps see it.");
            SchemaComment.OnColumn(migration, "CaseServiceLevelBreach", "CaseId",
                "The case that breached, matching Case.Id.");
            SchemaComment.OnColumn(migration, "CaseServiceLevelBreach", "DimensionId",
                "Enumeration (ServiceLevelDimension): 1 First view, 2 Ownership, 3 Resolution, 4 Status dwell.");
            SchemaComment.OnColumn(migration, "CaseServiceLevelBreach", "BreachedDate",
                "When the sweep first found the breach (UTC).");
        }

        private static void CreateCaseSimilarityComponent(Migration migration)
        {
            migration.Create.Table("CaseSimilarityComponent")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseWorkflowGuid").AsGuid().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("Component").AsString(300).NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_CaseSimilarityComponent_Case").OnTable("CaseSimilarityComponent")
                .OnColumn("CaseId").Ascending().OnColumn("KindId").Ascending().OnColumn("Component").Ascending()
                .WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseSimilarityComponent_Lookup" ON "CaseSimilarityComponent" ("CaseWorkflowGuid", "KindId", "Component") INCLUDE ("CaseId") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "CaseSimilarityComponent",
                "One fact about a case used to find similar cases in the same case workflow. The set of rows for a case is its similarity vector. Rebuilt by the similarity sweep while the case is open and left as it stood once the case is closed. Informational only: nothing here affects ranking.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponent", "CaseId", "The case the fact describes.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponent", "CaseWorkflowGuid",
                "The case workflow the case belongs to. Cases are only compared within one workflow.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponent", "KindId",
                "Enumeration (CaseSimilarityKind), the kind of fact: 1 Rule, 2 Model, 3 Tag, 4 Entity, 5 Category, 6 Measure, 7 Feature, 8 Band.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponent", "Component",
                "The fact itself. Rule, model and tag names are stored as they are. Entity and Category facts are the field name and a keyed hash of the value, never the value. Measure, Feature and Band facts are a name and a size band.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponent", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponent", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponent", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void CreateCaseSimilarityComponentFrequency(Migration migration)
        {
            migration.Create.Table("CaseSimilarityComponentFrequency")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseWorkflowGuid").AsGuid().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("Component").AsString(300).NotNullable()
                .WithColumn("CaseCount").AsInt32().NotNullable();

            migration.Create.Index("IX_CaseSimilarityComponentFrequency_Component")
                .OnTable("CaseSimilarityComponentFrequency")
                .OnColumn("CaseWorkflowGuid").Ascending().OnColumn("KindId").Ascending().OnColumn("Component")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseSimilarityComponentFrequency",
                "How many cases of a case workflow carry each similarity component, kept in step with CaseSimilarityComponent by the similarity sweep. A fact many cases share weighs little when cases are compared; a rare one weighs a lot.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponentFrequency", "CaseWorkflowGuid",
                "The case workflow the count belongs to.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponentFrequency", "KindId",
                "The kind of fact, as on CaseSimilarityComponent. Kind 0 with an empty component is the number of cases of the workflow that have a similarity vector.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponentFrequency", "Component",
                "The fact, as on CaseSimilarityComponent.");
            SchemaComment.OnColumn(migration, "CaseSimilarityComponentFrequency", "CaseCount",
                "The number of cases of the workflow carrying the fact.");
        }

        private static void CreateCaseStatusTransition(Migration migration)
        {
            migration.Create.Table("CaseStatusTransition")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseWorkflowGuid").AsGuid().NotNullable()
                .WithColumn("CaseWorkflowStatusGuid").AsGuid().NotNullable()
                .WithColumn("PreviousCaseWorkflowStatusGuid").AsGuid().Nullable()
                .WithColumn("EnterReasonId").AsInt16().NotNullable()
                .WithColumn("EnteredDate").AsDateTime().NotNullable()
                .WithColumn("EnteredUser").AsString().Nullable()
                .WithColumn("ExitReasonId").AsInt16().Nullable()
                .WithColumn("ExitedDate").AsDateTime().Nullable()
                .WithColumn("ExitedUser").AsString().Nullable()
                .WithColumn("DurationSeconds").AsInt32().Nullable();

            migration.Create.Index("IX_CaseStatusTransition_CaseId_EnteredDate").OnTable("CaseStatusTransition")
                .OnColumn("CaseId").Ascending().OnColumn("EnteredDate").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_CaseStatusTransition_CaseId_Open" ON "CaseStatusTransition" ("CaseId") WHERE "ExitedDate" IS NULL""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseStatusTransition_ExitedDate" ON "CaseStatusTransition" ("ExitedDate") WHERE "ExitedDate" IS NOT NULL""");

            migration.Create.Index("IX_CaseStatusTransition_Workflow_Status_Entered").OnTable("CaseStatusTransition")
                .OnColumn("CaseWorkflowGuid").Ascending().OnColumn("CaseWorkflowStatusGuid").Ascending()
                .OnColumn("EnteredDate").Ascending();

            SchemaComment.OnTable(migration, "CaseStatusTransition",
                "One row for each stay of a case in a Case Workflow Status: when it entered the status, why, who moved it, and when and why it left, with the time spent. The row still open (no exit) is the status the case is in now; at most one row per case is open. It is what makes service levels measurable, as the time taken to move between statuses cannot be recovered from the case itself, and it feeds the cumulative flow, bottleneck and status dwell analysis. Written when a case is created, changes status, is escalated, is closed or is reopened.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "Id", "Server-assigned identity of the stay.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "CaseId",
                "The case; the stays are removed with the case.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "CaseWorkflowGuid",
                "The Case Workflow of the case, repeated here so stays can be analysed per workflow without joining the case.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "CaseWorkflowStatusGuid",
                "The Case Workflow Status the case entered and stayed in.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "PreviousCaseWorkflowStatusGuid",
                "The status the case came from; null when the case was created in this status.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "EnterReasonId",
                "Why the case entered the status. 1 Created, 2 Status changed (by a person or an agent), 3 Reopened (a closed case was reopened into this status), 4 Escalated (the engine moved it to a higher priority status when another activation fired).");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "EnteredDate",
                "When the case entered the status (UTC).");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "EnteredUser",
                "The user who moved the case into the status; null when the engine did.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "ExitReasonId",
                "Why the case left the status. 1 Moved to another status, 2 Closed. Null while the case is still in the status.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "ExitedDate",
                "When the case left the status (UTC); null while it is still there.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "ExitedUser",
                "The user who moved or closed the case out of the status; null when the engine did or the case is still there.");
            SchemaComment.OnColumn(migration, "CaseStatusTransition", "DurationSeconds",
                "Seconds spent in the status, set when the case leaves it; null while the case is still there.");
        }

        private static void CreateCaseView(Migration migration)
        {
            migration.Create.Table("CaseView")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("User").AsString().NotNullable()
                .WithColumn("LastViewedDate").AsDateTime().NotNullable()
                .WithColumn("LastViewedCaseEventId").AsInt32().Nullable()
                .WithColumn("LastViewedRiskSequence").AsInt32().Nullable();

            migration.Create.Index("IX_CaseView_CaseId_User").OnTable("CaseView")
                .OnColumn("CaseId").Ascending().OnColumn("User").Ascending().WithOptions().Unique();

            migration.Create.Index("IX_CaseView_User").OnTable("CaseView").OnColumn("User").Ascending();

            SchemaComment.OnTable(migration, "CaseView",
                "The last time each user looked at each Case, and what they saw: the newest case event and the risk assessment in force. It is what lets the Cases page say what has changed on a case since the user last looked, which is how a case that has come back to someone reads as new work and not noise. One row per user and case; peeking or opening a case refreshes it.");
            SchemaComment.OnColumn(migration, "CaseView", "Id", "Server-assigned identity of the view record.");
            SchemaComment.OnColumn(migration, "CaseView", "CaseId",
                "The Case that was viewed; the record is removed with the case.");
            SchemaComment.OnColumn(migration, "CaseView", "User", "The user who viewed the case.");
            SchemaComment.OnColumn(migration, "CaseView", "LastViewedDate",
                "When the user last looked at the case (UTC).");
            SchemaComment.OnColumn(migration, "CaseView", "LastViewedCaseEventId",
                "Identity of the newest case event that existed when the user last looked; events with a higher identity are what is new to them. Null when the case had no events.");
            SchemaComment.OnColumn(migration, "CaseView", "LastViewedRiskSequence",
                "Sequence of the risk assessment in force when the user last looked; a higher current sequence means the risk has been recomputed since. Null when the case had no assessment.");
        }

        private static void CreateUserNotification(Migration migration)
        {
            migration.Create.Table("UserNotification")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("RecipientUser").AsString().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("PriorityId").AsInt16().NotNullable()
                .WithColumn("CaseId").AsInt32().Nullable()
                .WithColumn("ArgumentsJson").AsCustom("jsonb").Nullable()
                .WithColumn("ActorUser").AsString().Nullable()
                .WithColumn("DedupeKey").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("ReadDate").AsDateTime().Nullable()
                .WithColumn("ResolvedDate").AsDateTime().Nullable()
                .WithColumn("DismissedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_UserNotification_CreatedDate" ON "UserNotification" ("CreatedDate") WHERE "ResolvedDate" IS NOT NULL OR "DismissedDate" IS NOT NULL""");

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_UserNotification_Dedupe" ON "UserNotification" ("TenantRegistryId", "RecipientUser", "DedupeKey") WHERE "ResolvedDate" IS NULL AND "DismissedDate" IS NULL""");

            migration.Create.Index("IX_UserNotification_Guid").OnTable("UserNotification").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            migration.Create.Index("IX_UserNotification_Recipient").OnTable("UserNotification")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("RecipientUser").Ascending().OnColumn("ResolvedDate")
                .Ascending().OnColumn("DismissedDate").Ascending();

            SchemaComment.OnTable(migration, "UserNotification",
                "An in-app notification for one user. Persisted by the platform (for example when a case breaches a service level) and read by the notification bell. A user only ever reads their own rows.");
            SchemaComment.OnColumn(migration, "UserNotification", "Guid",
                "The identifier the client uses; the database id never leaves the server.");
            SchemaComment.OnColumn(migration, "UserNotification", "RecipientUser",
                "The user name the notification is for, matching UserRegistry.Name and Case.LockedUser.");
            SchemaComment.OnColumn(migration, "UserNotification", "KindId",
                "Enumeration (NotificationKind) of what happened: 1 Case service level breached, 2 Sanction rescreen hits, 3 Case digest, 4 Model drift, 5 Entity risk review due, 6 Case report awaiting approval, 7 Case report decided, 8 Case report feedback, 9 Process task waiting, 10 Decision settled, 11 Process task overdue, 12 Case taken over, 13 Sanction exemption awaiting approval, 14 Model governance reviews overdue.");
            SchemaComment.OnColumn(migration, "UserNotification", "PriorityId",
                "Enumeration (NotificationPriority): 1 Low, 2 Normal, 3 High.");
            SchemaComment.OnColumn(migration, "UserNotification", "CaseId",
                "The case the notification is about, when it is about one. Rows for a case the recipient can no longer see are not returned.");
            SchemaComment.OnColumn(migration, "UserNotification", "ArgumentsJson",
                "Structured facts the client renders into text, for example the service level dimension. The server stores no prose.");
            SchemaComment.OnColumn(migration, "UserNotification", "ActorUser",
                "The user who caused the notification, null when the platform did.");
            SchemaComment.OnColumn(migration, "UserNotification", "DedupeKey",
                "Makes publishing idempotent: only one unresolved, undismissed row per recipient and key exists.");
            SchemaComment.OnColumn(migration, "UserNotification", "ReadDate",
                "When the recipient opened the notification. Null while unread.");
            SchemaComment.OnColumn(migration, "UserNotification", "ResolvedDate",
                "When the notification stopped being relevant. Resolved rows drop out of the active list.");
            SchemaComment.OnColumn(migration, "UserNotification", "DismissedDate",
                "When the recipient cleared the notification.");
        }

        private static void CreateUserPreference(Migration migration)
        {
            migration.Create.Table("UserPreference")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("UserName").AsString().NotNullable()
                .WithColumn("Key").AsString().NotNullable()
                .WithColumn("Json").AsCustom("jsonb").Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_UserPreference_TenantRegistryId_UserName_Key").OnTable("UserPreference")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("UserName").Ascending().OnColumn("Key").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "UserPreference",
                "One small named setting of the interface kept for one signed in user, such as the commands pinned to their keyboard slots. Each user reads and writes only their own rows, and a row is replaced in place when the setting is saved again.");
            SchemaComment.OnColumn(migration, "UserPreference", "Id",
                "Server-assigned identifier of the preference row.");
            SchemaComment.OnColumn(migration, "UserPreference", "TenantRegistryId",
                "The tenant the user belonged to when the preference was saved. A user never sees a preference saved under another tenant.");
            SchemaComment.OnColumn(migration, "UserPreference", "UserName",
                "The name of the signed in user who owns the preference, assigned by the server and never taken from the request.");
            SchemaComment.OnColumn(migration, "UserPreference", "Key",
                "The name of the setting. Only the keys the application knows are accepted, currently collapsedCards for the cards and form groups the user has collapsed, hotkeySlots for the commands pinned to keyboard slots and paletteRecents for the commands most recently run from the command palette.");
            SchemaComment.OnColumn(migration, "UserPreference", "Json",
                "The value of the setting as JSON, at most 20,000 characters. Postgres may reorder the keys of an object when it stores it.");
            SchemaComment.OnColumn(migration, "UserPreference", "CreatedDate",
                "When the preference was first saved, in UTC.");
            SchemaComment.OnColumn(migration, "UserPreference", "UpdatedDate",
                "When the preference was last saved, in UTC.");
        }

        private static void AlterCase(Migration migration)
        {
            migration.Alter.Table("Case")
                .AddColumn("EntityAnalysisModelActivationRuleGuid").AsGuid().Nullable()
                .AddColumn("RiskCheckedDate").AsDateTime().Nullable()
                .AddColumn("DiaryTypeId").AsInt16().NotNullable().WithDefaultValue(1)
                .AddColumn("RiskRecheckTriggerId").AsInt16().Nullable()
                .AddColumn("QaSampleStatusId").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("QaSampleDate").AsDateTime().Nullable()
                .AddColumn("ChecklistReconciledDate").AsDateTime().Nullable()
                .AddColumn("ChecklistStaleDate").AsDateTime().Nullable()
                .AddColumn("RiskLaneId").AsInt16().Nullable()
                .AddColumn("RiskPriority").AsInt32().Nullable()
                .AddColumn("RiskLikelihoodProbability").AsDouble().Nullable()
                .AddColumn("RiskNextDeadlineDate").AsDateTime().Nullable()
                .AddColumn("RiskValue").AsDouble().Nullable()
                .AddColumn("RiskSequence").AsInt32().Nullable()
                .AddColumn("ClosedReasonId").AsInt16().Nullable()
                .AddColumn("ClosedReasonNote").AsString(1000).Nullable()
                .AddColumn("LegalHold").AsInt16().Nullable()
                .AddColumn("LegalHoldReason").AsString(500).Nullable()
                .AddColumn("LegalHoldUser").AsString().Nullable()
                .AddColumn("LegalHoldDate").AsDateTime().Nullable()
                .AddColumn("SimilarityCheckedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_Case_CaseKeyValue_Trgm" ON "Case" USING gin ("CaseKeyValue" gin_trgm_ops)""");

            migration.Create.Index("IX_Case_CaseWorkflowGuid_ActivationRuleGuid").OnTable("Case")
                .OnColumn("CaseWorkflowGuid").Ascending().OnColumn("EntityAnalysisModelActivationRuleGuid").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_Case_RiskCheckedDate_Open" ON "Case" ("RiskCheckedDate" NULLS FIRST) WHERE "ClosedStatusId" IN (0, 1)""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_Case_SimilarityDue" ON "Case" ("SimilarityCheckedDate" NULLS FIRST, "Id") WHERE "SimilarityCheckedDate" IS NULL OR COALESCE("ClosedStatusId", 0) IN (0, 1) OR "ClosedDate" > "SimilarityCheckedDate";""");

            SchemaComment.OnColumn(migration, "Case", "EntityAnalysisModelActivationRuleGuid",
                "The activation rule whose firing created the case, so that the precision of that rule against closed cases can be measured when the case risk is assessed. Null for cases created before this column existed and for cases not created by an activation rule.");
            SchemaComment.OnColumn(migration, "Case", "RiskCheckedDate",
                "When the case risk worker last evaluated this case (UTC), whether or not that evaluation changed anything and so wrote a new assessment. Null means the case has not been evaluated since it was created or changed, which is what makes the worker pick it up first. Closed cases are never evaluated again.");
            SchemaComment.OnColumn(migration, "Case", "DiaryTypeId",
                "What the diary on an open case is for, read only while Diary is 1. 1 Review, an ordinary reminder; 2 Customer response, a deadline for the customer to answer; 3 Regulatory deadline, a mandatory clock that puts the case in the Mandatory lane; 4 Payment hold, a held payment that decides at the diary date and puts the case in the Live money lane.");
            SchemaComment.OnColumn(migration, "Case", "RiskRecheckTriggerId",
                "Why the case ranking must be recomputed ahead of the next sweep, using the same codes as CaseRiskAssessment.TriggerId: 5 Diary or lane threshold, 9 Risk model changed. Set by whatever asks for the recompute and cleared by the case risk worker when it has assessed the case. Null means no recompute is waiting.");
            SchemaComment.OnColumn(migration, "Case", "QaSampleStatusId",
                "Whether the case was picked at random for a quality review. 0 not yet decided, 1 decided against, 2 picked. The decision is made once, the first time the case is assessed while it is low priority, so the sampled share stays at the configured rate. A picked case is ordered ahead of ordinary cases until it closes.");
            SchemaComment.OnColumn(migration, "Case", "QaSampleDate",
                "When the case was picked for a quality review. Null when it was not.");
            SchemaComment.OnColumn(migration, "Case", "ChecklistReconciledDate",
                "The UTC time at which the last reconcile of the checklist of the case began, not ended, so that an event arriving while it ran leaves the case stale. Null means the checklist has never been reconciled and is reconciled on the next read.");
            SchemaComment.OnColumn(migration, "Case", "ChecklistStaleDate",
                "Set to the current UTC time whenever something happens to the case that could change which checklist items are shown: any case timeline event other than the checklist's own, and a new activation attached to an existing case. The case is stale, and its checklist is reconciled the next time it is read, when this is later than ChecklistReconciledDate. Only a timestamp is written on the hot path; no show condition runs.");
            SchemaComment.OnColumn(migration, "Case", "RiskLaneId",
                "The lane of the latest risk assessment of the case, copied from CaseRiskAssessment when an assessment is written so that the Cases page can order and filter by it from an index. CaseRiskAssessment remains the history.");
            SchemaComment.OnColumn(migration, "Case", "RiskPriority",
                "The Priority of the latest risk assessment, copied as RiskLaneId is.");
            SchemaComment.OnColumn(migration, "Case", "RiskLikelihoodProbability",
                "The likelihood probability of the latest risk assessment, copied as RiskLaneId is.");
            SchemaComment.OnColumn(migration, "Case", "RiskNextDeadlineDate",
                "The next deadline of the latest risk assessment (UTC), copied as RiskLaneId is.");
            SchemaComment.OnColumn(migration, "Case", "RiskValue",
                "The money value the latest risk assessment weighed, from its impact components, copied as RiskLaneId is.");
            SchemaComment.OnColumn(migration, "Case", "RiskSequence",
                "The Sequence of the CaseRiskAssessment row the Risk columns were copied from; null until the case has been assessed.");
            SchemaComment.OnColumn(migration, "Case", "ClosedReasonId",
                "Enumeration (CaseCloseReason) of why the case was closed, chosen by the analyst at close: 1 False positive known customer activity, 2 False positive rule too broad, 3 Duplicate of another case, 4 Insufficient evidence, 5 Suspicion confirmed and reported, 6 Fraud confirmed loss prevented, 7 Customer contacted and explained, 8 Other. Null when the case is open or was closed without a reason. Cleared when the case is reopened.");
            SchemaComment.OnColumn(migration, "Case", "ClosedReasonNote",
                "Optional free text the analyst entered with the close reason. Null when the case is open. Cleared when the case is reopened.");
            SchemaComment.OnColumn(migration, "Case", "LegalHold",
                "Flag (1 true, 0 false). While 1 the retention purge never removes the archived transaction the case was raised from, whatever its age.");
            SchemaComment.OnColumn(migration, "Case", "LegalHoldReason",
                "Why the case is under legal hold, required when the hold is set.");
            SchemaComment.OnColumn(migration, "Case", "LegalHoldUser", "Who last set or cleared the legal hold.");
            SchemaComment.OnColumn(migration, "Case", "LegalHoldDate",
                "When the legal hold was last set or cleared (UTC).");
            SchemaComment.OnColumn(migration, "Case", "SimilarityCheckedDate",
                "When the similarity sweep last rebuilt the similarity vector of the case, in UTC. Null means it has never been built. An open case is rebuilt again once this is old; a closed case is rebuilt once after it closes and then left alone.");
        }

        private static void AlterCaseEvent(Migration migration)
        {
            SchemaComment.OnColumn(migration, "CaseEvent", "CaseEventTypeId",
                "What happened to the case. 1=Automatic Unlock, 2=Skim Case, 3=Automatic Lock, 4=Full Case Fetch, 5=Closed, 6=Manual Lock, 7=Diary (set, or its type changed; After holds the diary type), 8=Workflow Change, 9=Status Change, 10=Diary Date Change, 11=Rating Change, 12=Suspend Closed, 13=Suspend Open, 14=Allocate Lock, 15=Process Expired Case, 16=Peek (the case summary was read without taking the lock), 17=Automatic Escalation (the escalation rule of the status moved the case on), 18=Lock Broken (a supervisor released the lock; Before holds the user who held it and After the reason when one was given), 19=Diary Cleared (Before holds the diary type that was cleared), 20=QA Sampled (the case was picked at random for a quality review; After holds the sample rate), 21=Checklist Item Shown, 22=Checklist Item Hidden, 23=Checklist Item Checked, 24=Checklist Item Unchecked, 25=Checklist Gate Blocked, 26=Checklist Gate Overridden, 27=Checklist Gate Bypassed, 28=Checklist Item SLA Breached (for 21 to 28 Before holds the item name and After the Id of the CaseChecklistEvent row with the detail)., 29=Triage Recommended (the triage agent recommended an outcome; After holds the CaseStatusOutcome id, 0 being inconclusive), 30=Triage Accepted (an analyst accepted the recommendation; Before holds the outcome id), 31=Triage Overridden (an analyst overrode it; Before holds the outcome id and After the reason)., 32=Legal Hold Placed (a supervisor placed the case under legal hold; After holds the reason), 33=Legal Hold Lifted (a supervisor lifted it)., 34=Analyst Assessment Recorded (an analyst recorded their own view of the likelihood; Before holds the CaseAnalystLikelihood id of the view that stood, After the new one), 35=Analyst Assessment Withdrawn (its author withdrew it; Before holds its CaseAnalystLikelihood id)., 36=Case Linked (the case was linked to another case; After holds the other case and the reason), 37=Case Unlinked (the link to another case was removed; Before holds the other case). Anything else renders as Unknown. Before and After carry the old and new values for the change the event records. The time to first view of a case is measured from creation to the first event of type 2, 4 or 16, and the time to ownership to the first event of type 2, 3, 6 or 14.");
        }
    }
}