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

    public static class ModelSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateEntityRiskRating(migration);
            CreateEntityRiskRatingRequest(migration);
            CreateModelDriftObservation(migration);
            CreateModelGovernanceRecord(migration);
            CreateTransactionInboundQueue(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterActivationWatcher(migration);
            AlterEntityAnalysisAsynchronousQueueBalance(migration);
            AlterEntityAnalysisModel(migration);
            AlterEntityAnalysisModelAbstractionCalculation(migration);
            AlterEntityAnalysisModelAbstractionCalculationVersion(migration);
            AlterEntityAnalysisModelAbstractionRule(migration);
            AlterEntityAnalysisModelAbstractionRuleVersion(migration);
            AlterEntityAnalysisModelActivationRule(migration);
            AlterEntityAnalysisModelActivationRuleVersion(migration);
            AlterEntityAnalysisModelDictionary(migration);
            AlterEntityAnalysisModelDictionaryVersion(migration);
            AlterEntityAnalysisModelEngineSnapshot(migration);
            AlterEntityAnalysisModelGatewayRule(migration);
            AlterEntityAnalysisModelGatewayRuleVersion(migration);
            AlterEntityAnalysisModelHttpAdaptation(migration);
            AlterEntityAnalysisModelHttpAdaptationVersion(migration);
            AlterEntityAnalysisModelInlineFunction(migration);
            AlterEntityAnalysisModelInlineFunctionVersion(migration);
            AlterEntityAnalysisModelInlineScript(migration);
            AlterEntityAnalysisModelInlineScriptVersion(migration);
            AlterEntityAnalysisModelList(migration);
            AlterEntityAnalysisModelListVersion(migration);
            AlterEntityAnalysisModelReprocessingRule(migration);
            AlterEntityAnalysisModelReprocessingRuleInstance(migration);
            AlterEntityAnalysisModelRequestXpath(migration);
            AlterEntityAnalysisModelRequestXpathVersion(migration);
            AlterEntityAnalysisModelSanction(migration);
            AlterEntityAnalysisModelSanctionVersion(migration);
            AlterEntityAnalysisModelSynchronisationNodeStatusEntry(migration);
            AlterEntityAnalysisModelSynchronisationSchedule(migration);
            AlterEntityAnalysisModelTag(migration);
            AlterEntityAnalysisModelTagVersion(migration);
            AlterEntityAnalysisModelTtlCounter(migration);
            AlterEntityAnalysisModelTtlCounterVersion(migration);
            AlterEntityAnalysisModelVersion(migration);
            AlterEntityApproval(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_EntityAnalysisModelSynchronisationSchedule_EntityAnalysisMod")
                .FromTable("EntityAnalysisModelSynchronisationSchedule").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id").OnDelete(Rule.Cascade);
        }

        public static void MakeEntityApprovalUniqueAmongLiveRows(Migration migration)
        {
            migration.Execute.Sql("""DROP INDEX IF EXISTS "IX_EntityApproval_Entity";""");

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX IF NOT EXISTS "IX_EntityApproval_Entity" ON "EntityApproval" ("EntityApprovalKindId", "EntityId", "EntityVersion", "CreatedUser") WHERE "Deleted" = 0;""");
        }

        private static void CreateEntityRiskRating(Migration migration)
        {
            migration.Create.Table("EntityRiskRating")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("KeyName").AsString(128).NotNullable()
                .WithColumn("KeyValue").AsString(256).NotNullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("TierId").AsInt16().NotNullable()
                .WithColumn("Score").AsDouble().Nullable()
                .WithColumn("SourceId").AsInt16().NotNullable()
                .WithColumn("Reason").AsString(500).Nullable()
                .WithColumn("ReviewByDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_EntityRiskRating_ReviewByDate" ON "EntityRiskRating" ("ReviewByDate") WHERE "ReviewByDate" IS NOT NULL""");

            migration.Create.Index("IX_EntityRiskRating_Version").OnTable("EntityRiskRating")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("KeyName").Ascending().OnColumn("KeyValue")
                .Ascending().OnColumn("Version").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "EntityRiskRating",
                "The risk rating of an entity key (for example an account or customer id), as supplied by the institution or set by hand. Append only: each change is a new version and the highest version is the current rating, so the rating history is the table itself.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "TenantRegistryId",
                "The tenant the rating belongs to.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "KeyName",
                "The name of the key field the rating is about, for example Account.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "KeyValue",
                "The value of the key exactly as it is stored against transactions and cases, so ciphertext for an encrypted key.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "Version",
                "Starts at 1 and rises by one with each change; the highest version is current.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "TierId",
                "Enumeration (EntityRiskTier): 1 Low, 2 Medium, 3 High.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "Score",
                "Optional numeric score the institution supplied alongside the tier.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "SourceId",
                "Enumeration (EntityRiskSource): 1 Imported from the institution, 2 Set by hand.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "Reason",
                "Why the rating was set; required when set by hand.");
            SchemaComment.OnColumn(migration, "EntityRiskRating", "ReviewByDate",
                "When the rating is next due a review; a rating past this date is reported as due.");
        }

        private static void CreateEntityRiskRatingRequest(Migration migration)
        {
            migration.Create.Table("EntityRiskRatingRequest")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("KeyName").AsString(128).NotNullable()
                .WithColumn("KeyValue").AsString(256).NotNullable()
                .WithColumn("TierId").AsInt16().NotNullable()
                .WithColumn("Score").AsDouble().Nullable()
                .WithColumn("ReviewByDate").AsDateTime().Nullable()
                .WithColumn("Reason").AsString(500).NotNullable()
                .WithColumn("BasedOnVersion").AsInt32().NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("ResultingVersion").AsInt32().Nullable()
                .WithColumn("RequestedUser").AsString().NotNullable()
                .WithColumn("RequestedDate").AsDateTime().NotNullable()
                .WithColumn("DecidedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionNote").AsString(500).Nullable()
                .WithColumn("SuggestedTierId").AsInt16().Nullable()
                .WithColumn("EvidenceJson").AsCustom("jsonb").Nullable();

            migration.Create.Index("IX_EntityRiskRatingRequest_Guid").OnTable("EntityRiskRatingRequest")
                .OnColumn("Guid").Ascending().WithOptions().Unique();

            migration.Create.Index("IX_EntityRiskRatingRequest_State").OnTable("EntityRiskRatingRequest")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("StateId").Ascending();

            SchemaComment.OnTable(migration, "EntityRiskRatingRequest",
                "A proposed manual change to an entity risk rating. A second person approves it, and only then is a new EntityRiskRating version written. Imports and computed ratings do not need approval.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "TenantRegistryId",
                "The tenant the rating belongs to.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "KeyName",
                "The key field name of the entity, joins EntityRiskRating on KeyName.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "KeyValue",
                "The key value of the entity, joins EntityRiskRating on KeyValue.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "TierId",
                "Enumeration (EntityRiskTier) proposed: 1 Low, 2 Medium, 3 High.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "Score",
                "The score proposed alongside the tier.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "ReviewByDate",
                "UTC. The review date proposed.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "Reason",
                "Why the change is proposed. Required.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "BasedOnVersion",
                "The current rating version when the change was proposed, 0 when none. Approval is refused if the rating has changed since.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "StateId",
                "Enumeration (EntityRiskRequestState): 1 Pending, 2 Approved, 3 Rejected, 4 Retracted.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "ResultingVersion",
                "The EntityRiskRating version written on approval.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "RequestedUser",
                "Who proposed it. Never the approver.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "RequestedDate", "UTC. When it was proposed.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "DecidedUser",
                "Who approved, rejected or retracted it.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "DecidedDate", "UTC. When it was decided.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "DecisionNote",
                "The reason given with the decision.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "SuggestedTierId",
                "Enumeration (EntityRiskTier): 1 Low, 2 Medium, 3 High. The tier the evidence suggested when the change was proposed. Null when nothing was known about the key.");
            SchemaComment.OnColumn(migration, "EntityRiskRatingRequest", "EvidenceJson",
                "The evidence held about the key when the change was proposed, with the factors behind the suggested tier, as shown to the approver.");
        }

        private static void CreateModelDriftObservation(Migration migration)
        {
            migration.Create.Table("ModelDriftObservation")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().NotNullable()
                .WithColumn("SourceId").AsInt16().NotNullable()
                .WithColumn("ScoreName").AsString(500).NotNullable()
                .WithColumn("ObservedDate").AsDateTime().NotNullable()
                .WithColumn("BaselineCount").AsInt32().NotNullable()
                .WithColumn("CurrentCount").AsInt32().NotNullable()
                .WithColumn("Psi").AsDouble().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("ModelKindId").AsInt16().Nullable()
                .WithColumn("ModelGuid").AsGuid().Nullable()
                .WithColumn("ModelVersion").AsInt32().Nullable()
                .WithColumn("FixedBaselineFromDate").AsDateTime().Nullable()
                .WithColumn("FixedBaselineCount").AsInt32().Nullable()
                .WithColumn("FixedPsi").AsDouble().Nullable()
                .WithColumn("FixedStatusId").AsInt16().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ModelDriftObservation_ModelGuid" ON "ModelDriftObservation" ("ModelGuid", "SourceId", "ObservedDate" DESC)""");

            migration.Create.Index("IX_ModelDriftObservation_ObservedDate").OnTable("ModelDriftObservation")
                .OnColumn("ObservedDate").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_ModelDriftObservation_Score" ON "ModelDriftObservation" ("EntityAnalysisModelId", "SourceId", "ScoreName", "ObservedDate" DESC)""");

            SchemaComment.OnTable(migration, "ModelDriftObservation",
                "One drift check of one live score of one model: how far the distribution of the score in the recent window has moved from the distribution in the baseline window before it, measured as the population stability index (PSI).");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "EntityAnalysisModelId",
                "The model whose score was checked, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "SourceId",
                "Enumeration (ModelDriftSource): 1 Exhaustive adaptation score, 2 Advanced Analytics adaptation score, 3 HTTP Adaptation score, 4 Response elevation, 5 Activation rule fired, where the score is 1 for a transaction that matched the rule and 0 for one that did not.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "ScoreName",
                "The name of the model score as archived with each transaction.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "ObservedDate",
                "When the drift check ran (UTC).");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "BaselineCount",
                "How many archived scores made up the baseline window.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "CurrentCount",
                "How many archived scores made up the recent window.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "Psi",
                "Population stability index of the recent window against the baseline, over equal-frequency bins of the baseline. Under 0.1 is stable, 0.1 to 0.25 moderate drift, over 0.25 significant drift.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "StatusId",
                "Enumeration (ModelDriftStatus): 1 Stable, 2 Moderate, 3 Significant.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "ModelKindId",
                "Enumeration (ScoringModelKind): 1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation. The kind of model that produced the score; null when it could not be identified.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "ModelGuid",
                "Guid of the model that produced the score, so that a renamed model keeps its history.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "ModelVersion",
                "The live version of that model when the check ran.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "FixedBaselineFromDate",
                "UTC. Start of the fixed baseline, being the approval of the live version. The fixed baseline runs for the length of the baseline window from here.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "FixedBaselineCount",
                "How many archived scores made up the fixed baseline. Null until a full window has passed since approval.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "FixedPsi",
                "Population stability index of the recent window against the fixed baseline of the live version.");
            SchemaComment.OnColumn(migration, "ModelDriftObservation", "FixedStatusId",
                "Enumeration (ModelDriftStatus) of FixedPsi: 1 Stable, 2 Moderate, 3 Significant.");
        }

        private static void CreateModelGovernanceRecord(Migration migration)
        {
            migration.Create.Table("ModelGovernanceRecord")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("ModelGuid").AsGuid().NotNullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("OwnerUser").AsString(200).NotNullable()
                .WithColumn("IntendedPurpose").AsString(2000).NotNullable()
                .WithColumn("RiskTierId").AsInt16().NotNullable()
                .WithColumn("HumanOversight").AsString(2000).NotNullable()
                .WithColumn("NextReviewDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_ModelGovernanceRecord_Version").OnTable("ModelGovernanceRecord")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("KindId").Ascending().OnColumn("ModelGuid")
                .Ascending().OnColumn("Version").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "ModelGovernanceRecord",
                "The governance statement for one model: who owns it, what it is for, how risky it is and how a person oversees it. Append only: each save is a new version and the highest is current. Feeds the model inventory.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "TenantRegistryId",
                "The tenant the model belongs to.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "KindId",
                "Enumeration (ModelGovernanceKind): 1 Entity analysis model, 2 Exhaustive adaptation, 3 Advanced Analytics trained model, 4 HTTP Adaptation.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "ModelGuid",
                "The Guid of the model the statement is about. Joins EntityAnalysisModel, ExhaustiveSearchInstance, AskJoobyAnalyticsTrainedModel or EntityAnalysisModelHttpAdaptation on Guid according to KindId.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "Version",
                "Starts at 1 and rises with each save; the highest is current.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "OwnerUser",
                "The name of the user accountable for the model, chosen from the users of the tenant who hold Read Write Model.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "IntendedPurpose",
                "What the model is for and the decisions it informs.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "RiskTierId",
                "Enumeration (ModelRiskTier): 1 Low, 2 Medium, 3 High.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "HumanOversight",
                "How a person reviews or can override what the model does.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "NextReviewDate",
                "UTC. When the model is next due a governance review.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "CreatedUser", "Who saved this version.");
            SchemaComment.OnColumn(migration, "ModelGovernanceRecord", "CreatedDate",
                "UTC. When this version was saved.");
        }

        private static void CreateTransactionInboundQueue(Migration migration)
        {
            migration.Create.Table("TransactionInboundQueue")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("EntityAnalysisModelGuid").AsGuid().NotNullable()
                .WithColumn("Payload").AsBinary().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("Attempts").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AvailableDate").AsDateTime().NotNullable()
                .WithColumn("LockedUntil").AsDateTime().Nullable()
                .WithColumn("LockedBy").AsString(100).Nullable()
                .WithColumn("LastError").AsString(500).Nullable()
                .WithColumn("EnqueuedBy").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_TransactionInboundQueue_Claim").OnTable("TransactionInboundQueue")
                .OnColumn("StatusId").Ascending().OnColumn("AvailableDate").Ascending().OnColumn("Id").Ascending();

            SchemaComment.OnTable(migration, "TransactionInboundQueue",
                "The default way to hand transactions to the engine without waiting for the answer: a durable queue in the same database, so no extra infrastructure is needed. A producer inserts a row (through the API or directly); an engine node claims a batch with FOR UPDATE SKIP LOCKED, runs each payload through the model, and deletes the row on success. A node that dies mid-batch simply stops renewing the claim and the rows become available again, so delivery is at least once.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "EntityAnalysisModelGuid",
                "The model that should process the payload. Joins EntityAnalysisModel on Guid.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "Payload",
                "The transaction exactly as the producer sent it, normally JSON bytes.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "StatusId",
                "Enumeration (TransactionInboundQueueStatus): 1 Pending, 2 Processing (claimed by a node), 3 Dead (gave up; kept for an operator to requeue or delete), 4 Completed and 5 Deleted (logical removals with the payload emptied; the retention purge removes them physically under the purge role).");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "Attempts",
                "How many times a node has claimed the row.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "AvailableDate",
                "UTC. Not claimed before this instant; pushed forward with a growing delay after each failure.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "LockedUntil",
                "UTC. While a node holds the row, until when; after this another node may take it.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "LockedBy", "The node that claimed the row.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "LastError",
                "A short plain reason for the last failure or for dead-lettering; never database text.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "EnqueuedBy",
                "The user whose API key enqueued the row.");
            SchemaComment.OnColumn(migration, "TransactionInboundQueue", "CreatedDate",
                "UTC. When the row was enqueued.");
        }

        private static void AlterActivationWatcher(Migration migration)
        {
            migration.Alter.Table("ActivationWatcher")
                .AddColumn("PreviousLatitude").AsDouble().Nullable()
                .AddColumn("PreviousLongitude").AsDouble().Nullable()
                .AddColumn("PreviousCreatedDate").AsDateTime().Nullable()
                .AddColumn("ResponseElevationName").AsString().Nullable();

            SchemaComment.OnColumn(migration, "ActivationWatcher", "PreviousLatitude",
                "Latitude of the previous location the engine saw for the same Key and KeyValue, taken from an in-memory record of every qualifying activation and not only those sampled into this table, so a journey can be drawn even when the earlier activation was not itself recorded. Null when the entity had no known previous location.");
            SchemaComment.OnColumn(migration, "ActivationWatcher", "PreviousLongitude",
                "Longitude of the previous location the engine saw for the same Key and KeyValue. Null when the entity had no known previous location.");
            SchemaComment.OnColumn(migration, "ActivationWatcher", "PreviousCreatedDate",
                "UTC time the engine saw the entity at the previous location. With the previous and current coordinates and CreatedDate it gives the implied travel speed between the two. Null when the entity had no known previous location.");
            SchemaComment.OnColumn(migration, "ActivationWatcher", "ResponseElevationName",
                "The name of the response elevation range, from EntityAnalysisModelResponseElevationRange, that the ResponseElevation of the activation falls inside; null when it falls inside none.");
        }

        private static void AlterEntityAnalysisAsynchronousQueueBalance(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisAsynchronousQueueBalance")
                .AddColumn("Webhook").AsInt32().Nullable()
                .AddColumn("Process").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisAsynchronousQueueBalance", "Webhook",
                "The number of web hook calls waiting in the engine queue when the interval was written, raised by a response elevation range that has a web hook.");
            SchemaComment.OnColumn(migration, "EntityAnalysisAsynchronousQueueBalance", "Process",
                "The number of process starts waiting in the engine queue when the interval was written, raised by an activation rule that starts a process.");
        }

        private static void AlterEntityAnalysisModel(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModel")
                .AddColumn("EnablePayloadJObject").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("EntryPayloadLocationTypeId").AsInt16().Nullable()
                .AddColumn("ApprovalRequirements").AsString().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModel", "ApprovalRequirements",
                "The number of approvals each kind of record of this Model needs before a change to it takes effect, as a JSON object keyed by the approval kind id with a value from 0 to 10, for example {\"3\":2,\"22\":0}. 0 means a change of that kind is approved as it is saved. A kind that is not named takes the ApprovalsRequired setting of the platform. The value is part of the Model, so changing it is itself a change to the Model that waits for approval, and only the approved value is used. Null when no kind departs from the platform setting.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModel", "EnablePayloadJObject",
                "Switch for the request payload document: 1 parses every request into a Newtonsoft JObject that is held on the payload and available to inline scripts, 0 reads only the configured request XPaths in a single streaming pass and builds the JObject only if something asks for it. 0 is faster but only applies while every request XPath, the entry XPath and the reference date XPath are simple dotted or indexed paths; otherwise the model parses as if the switch were 1. Null is treated as 1.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModel", "Description",
                "Optional free text the user enters to describe what this Model is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModel", "EntryPayloadLocationTypeId",
                "The format of the request body and of the response the model answers with: 1 is JSON, 2 is XML. The request paths of the model are JSONPath for 1 and XPath for 2. Everything inside the engine remains JSON for either. Null is treated as 1.");
        }

        private static void AlterEntityAnalysisModelAbstractionCalculation(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelAbstractionCalculation")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionCalculation", "Description",
                "Optional free text the user enters to describe what this Abstraction Calculation is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelAbstractionCalculationVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelAbstractionCalculationVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionCalculationVersion", "Description",
                "The Description the Abstraction Calculation carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelAbstractionCalculation.");
        }

        private static void AlterEntityAnalysisModelAbstractionRule(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelAbstractionRule")
                .AddColumn("IterationOrderId").AsInt16().Nullable().WithDefaultValue(1)
                .AddColumn("SearchFunctionParameters").AsCustom("jsonb").Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRule", "SearchFunctionTypeId",
                "The aggregation computed over the matched historic transactions. 1=Count, 2=Distinct Count, 3=Sum, 4=Average, 5=Median, 6=Kurtosis, 7=Skew, 8=Standard Deviation, 11=Mode, 12=Same Count, 13=Actual Value, 14=Max, 15=Min, 16=Since, 17=Geometric Mean, 18=Harmonic Mean, 19=Trimmed Mean, 20=Winsorised Mean, 21=Exponentially Weighted Mean, 22=Root Mean Square, 23=Variance, 24=Range, 25=Interquartile Range, 26=Percentile, 27=Median Absolute Deviation, 28=Mean Absolute Deviation, 29=Coefficient Of Variation, 30=Entropy, 31=Gini Coefficient, 32=Nth Value, 33=First To Last Change, 34=Largest Step, 35=Count Above, 36=Count Below, 37=Share Above, 38=Sum Above, 39=Longest Run Above, 40=Last Value Z-Score, 41=Last Value Modified Z-Score, 42=Last Value Percentile Rank, 43=Last Value To Mean Ratio, 44=Trend Slope, 45=Autocorrelation, 46=Cursor Result (the number the rule assigned to Cursor.Result during the scan). The numbering is not contiguous: 9 and 10 are not in use. Functions 17 to 45 read their static parameters from SearchFunctionParameters.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRule", "IterationOrderId",
                "Order in which the cache records for the Search Key are presented to the rule cursor, the Offset reduction and the aggregation function. 1=Ascending (oldest first, the default), 2=Descending (most recent first). Null is treated as 1. The fetch itself is unchanged: it is always the most recent records up to the Search Key fetch limit.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRule", "SearchFunctionParameters",
                "Static parameters for the aggregation function selected by SearchFunctionTypeId, as a JSON object of parameter name to number, with 1 or 0 for a true or false parameter, for example {\"trimFraction\": 0.1}. Null or empty uses the default of every parameter. Only functions numbered 17 and above take parameters.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRule", "Description",
                "Optional free text the user enters to describe what this Abstraction Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelAbstractionRuleVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelAbstractionRuleVersion")
                .AddColumn("IterationOrderId").AsInt16().Nullable().WithDefaultValue(1)
                .AddColumn("SearchFunctionParameters").AsCustom("jsonb").Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRuleVersion", "SearchFunctionTypeId",
                "The aggregation computed over the matched historic transactions. 1=Count, 2=Distinct Count, 3=Sum, 4=Average, 5=Median, 6=Kurtosis, 7=Skew, 8=Standard Deviation, 11=Mode, 12=Same Count, 13=Actual Value, 14=Max, 15=Min, 16=Since, 17=Geometric Mean, 18=Harmonic Mean, 19=Trimmed Mean, 20=Winsorised Mean, 21=Exponentially Weighted Mean, 22=Root Mean Square, 23=Variance, 24=Range, 25=Interquartile Range, 26=Percentile, 27=Median Absolute Deviation, 28=Mean Absolute Deviation, 29=Coefficient Of Variation, 30=Entropy, 31=Gini Coefficient, 32=Nth Value, 33=First To Last Change, 34=Largest Step, 35=Count Above, 36=Count Below, 37=Share Above, 38=Sum Above, 39=Longest Run Above, 40=Last Value Z-Score, 41=Last Value Modified Z-Score, 42=Last Value Percentile Rank, 43=Last Value To Mean Ratio, 44=Trend Slope, 45=Autocorrelation, 46=Cursor Result (the number the rule assigned to Cursor.Result during the scan). The numbering is not contiguous: 9 and 10 are not in use. Functions 17 to 45 read their static parameters from SearchFunctionParameters.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRuleVersion", "IterationOrderId",
                "Order in which the cache records for the Search Key are presented to the rule cursor, the Offset reduction and the aggregation function. 1=Ascending (oldest first, the default), 2=Descending (most recent first). Null is treated as 1. The fetch itself is unchanged: it is always the most recent records up to the Search Key fetch limit.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRuleVersion", "SearchFunctionParameters",
                "Static parameters for the aggregation function selected by SearchFunctionTypeId, as a JSON object of parameter name to number, with 1 or 0 for a true or false parameter, for example {\"trimFraction\": 0.1}. Null or empty uses the default of every parameter. Only functions numbered 17 and above take parameters.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelAbstractionRuleVersion", "Description",
                "The Description the Abstraction Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelAbstractionRule.");
        }

        private static void AlterEntityAnalysisModelActivationRule(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelActivationRule")
                .AddColumn("Shadow").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("EnableProcess").AsInt16().Nullable()
                .AddColumn("ProcessDefinitionKey").AsString(64).Nullable()
                .AddColumn("NotificationCarriedToRangeGuid").AsGuid().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRule", "ResponseElevation",
                "The integer response elevation level this rule raises when it matches. It must fall in an active EntityAnalysisModelResponseElevationRange of the model for the elevation to be sent out. Was a floating point number before ranges were introduced; existing values were rounded and given a range each.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRule", "Shadow",
                "Flag (1 true, 0 false). When true the rule is evaluated and every match is recorded in the archive under shadowActivation, but the match has no effect: no response elevation, case, hold, notification, webhook, TTL counter increment, activation watcher entry or rule chaining.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRule", "Description",
                "Optional free text the user enters to describe what this Activation Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRule", "EnableProcess",
                "Flag (1 true, 0 false). When true a match of the rule queues an Activation rule matched process event that starts the process named by ProcessDefinitionKey. The process has no case. A shadow rule never starts a process.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRule", "ProcessDefinitionKey",
                "The definition key of the approved BPMN process started when the rule matches. Required when EnableProcess is true.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRule", "NotificationCarriedToRangeGuid",
                "Guid of the EntityAnalysisModelResponseElevationRange the upgrade from version 1 carried this rule's notification onto. While it is null and EnableNotification is 1 the rule still sends its own notification on each activation, as version 1 did; once set, the range sends it and the rule does not, so the two never both send. Null for every rule made in version 2.");
        }

        private static void AlterEntityAnalysisModelActivationRuleVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelActivationRuleVersion")
                .AddColumn("Shadow").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("EnableProcess").AsInt16().Nullable()
                .AddColumn("ProcessDefinitionKey").AsString(64).Nullable()
                .AddColumn("NotificationCarriedToRangeGuid").AsGuid().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRuleVersion", "Shadow",
                "Flag (1 true, 0 false). Version history of EntityAnalysisModelActivationRule.Shadow.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRuleVersion", "Description",
                "The Description the Activation Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelActivationRule.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRuleVersion", "EnableProcess",
                "Flag (1 true, 0 false). Version history of EntityAnalysisModelActivationRule.EnableProcess.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRuleVersion", "ProcessDefinitionKey",
                "Version history of EntityAnalysisModelActivationRule.ProcessDefinitionKey.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelActivationRuleVersion",
                "NotificationCarriedToRangeGuid",
                "Version history of EntityAnalysisModelActivationRule.NotificationCarriedToRangeGuid.");
        }

        private static void AlterEntityAnalysisModelDictionary(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelDictionary")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelDictionary", "Description",
                "Optional free text the user enters to describe what this Dictionary is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelDictionaryVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelDictionaryVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelDictionaryVersion", "Description",
                "The Description the Dictionary carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelDictionary.");
        }

        private static void AlterEntityAnalysisModelEngineSnapshot(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelEngineSnapshot")
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelEngineSnapshot", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelEngineSnapshot", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelEngineSnapshot", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void AlterEntityAnalysisModelGatewayRule(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelGatewayRule")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelGatewayRule", "Description",
                "Optional free text the user enters to describe what this Gateway Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelGatewayRuleVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelGatewayRuleVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelGatewayRuleVersion", "Description",
                "The Description the Gateway Rule carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelGatewayRule.");
        }

        private static void AlterEntityAnalysisModelHttpAdaptation(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelHttpAdaptation")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("MonitoringThreshold").AsDouble().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelHttpAdaptation", "Description",
                "Optional free text the user enters to describe what this Http Adaptation is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHttpAdaptation", "MonitoringThreshold",
                "The score at or above which this adaptation's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved.");
        }

        private static void AlterEntityAnalysisModelHttpAdaptationVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelHttpAdaptationVersion")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("MonitoringThreshold").AsDouble().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelHttpAdaptationVersion", "Description",
                "The Description the Http Adaptation carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelHttpAdaptation.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelHttpAdaptationVersion", "MonitoringThreshold",
                "The monitoring threshold of this version.");
        }

        private static void AlterEntityAnalysisModelInlineFunction(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelInlineFunction")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelInlineFunction", "Description",
                "Optional free text the user enters to describe what this Inline Function is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelInlineFunctionVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelInlineFunctionVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelInlineFunctionVersion", "Description",
                "The Description the Inline Function carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelInlineFunction.");
        }

        private static void AlterEntityAnalysisModelInlineScript(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelInlineScript")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelInlineScript", "Description",
                "Optional free text the user enters to describe what this Inline Script is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelInlineScriptVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelInlineScriptVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelInlineScriptVersion", "Description",
                "The Description the Inline Script carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelInlineScript.");
        }

        private static void AlterEntityAnalysisModelList(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelList")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelList", "Description",
                "Optional free text the user enters to describe what this List is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelListVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelListVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelListVersion", "Description",
                "The Description the List carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelList.");
        }

        private static void AlterEntityAnalysisModelReprocessingRule(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelReprocessingRule")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRule", "Description",
                "Optional free text the user enters to describe what this Reprocessing Rule is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelReprocessingRuleInstance(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelReprocessingRuleInstance")
                .AddColumn("WindowFromDate").AsDateTime().Nullable()
                .AddColumn("WindowToDate").AsDateTime().Nullable()
                .AddColumn("SnapshotDate").AsDateTime().Nullable()
                .AddColumn("RuleScriptTypeId").AsInt16().Nullable()
                .AddColumn("RuleScript").AsString().Nullable()
                .AddColumn("ReprocessingSample").AsDouble().Nullable()
                .AddColumn("RewrittenCount").AsInt64().Nullable()
                .AddColumn("UnchangedCount").AsInt64().Nullable()
                .AddColumn("NoGatewayMatchCount").AsInt64().Nullable()
                .AddColumn("PartialHistoryCount").AsInt64().Nullable()
                .AddColumn("FailureCategoryId").AsInt16().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "WindowFromDate",
                "UTC-naive reference date. Start of the window the run read: the newest archived reference date of the model less the rule's interval, fixed when the engine claimed the run. Null for a run made before this was recorded or not yet claimed.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "WindowToDate",
                "End of the window the run read: the newest archived reference date of the model when the engine claimed the run.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "SnapshotDate",
                "UTC. Only archive records created at or before this moment were read, so records archived while the run was working are left out.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "RuleScriptTypeId",
                "Which form of the rule the run used. 1=Builder, 2=Coder. A copy taken when the run was claimed.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "RuleScript",
                "The rule text the run tested each record against, as the user wrote it. A copy taken when the run was claimed, so it stays true after the rule is edited.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "ReprocessingSample",
                "Percentage, 0 to 100, of records in the window drawn at random before the rule was tested. A copy taken when the run was claimed.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "RewrittenCount",
                "Matched records whose replay differed from the archived record and were rewritten.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "UnchangedCount",
                "Matched records whose replay equalled the archived record and were left as they were.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "NoGatewayMatchCount",
                "Matched records left as they were because the replay matched no Gateway Rule.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "PartialHistoryCount",
                "Matched records where an abstraction kept its archived value, or was computed over partial history, because the cache no longer covers its window.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelReprocessingRuleInstance", "FailureCategoryId",
                "Why a failed run failed. 1=Unexpected error, 2=Rule could not be loaded, 3=Rule empty or does not parse, 4=Rule does not compile, 5=Compiled rule has no Match function, 6=Interval not valid. Null unless StatusId is 5.");
        }

        private static void AlterEntityAnalysisModelRequestXpath(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelRequestXpath")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelRequestXpath", "DataTypeId",
                "Datatype the value extracted from the request payload is treated as, which governs what rules may predicate on it. 1=String, 2=Integer, 3=Float, 4=Date, 5=Boolean, 6=Latitude, 7=Longitude, 8=IP. Latitude and Longitude are Float in effect; IP is String in effect and is looked up for IP intelligence when a Svirfd entry of the model names it.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelRequestXpath", "Description",
                "Optional free text the user enters to describe what this Request X Path is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelRequestXpathVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelRequestXpathVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelRequestXpathVersion", "DataTypeId",
                "Datatype the value extracted from the request payload is treated as, which governs what rules may predicate on it. 1=String, 2=Integer, 3=Float, 4=Date, 5=Boolean, 6=Latitude, 7=Longitude, 8=IP. Latitude and Longitude are Float in effect; IP is String in effect and is looked up for IP intelligence when a Svirfd entry of the model names it.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelRequestXpathVersion", "Description",
                "The Description the Request X Path carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelRequestXpath.");
        }

        private static void AlterEntityAnalysisModelSanction(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelSanction")
                .AddColumn("MatchAlgorithmId").AsInt16().Nullable()
                .AddColumn("MinimumSimilarity").AsDouble().Nullable()
                .AddColumn("Transliterate").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanction", "MatchAlgorithmId",
                "Enumeration (SanctionMatchAlgorithm): how a screened name is compared with a list entry. 1 Levenshtein edit distance per name part (the default when empty), 2 Jaro-Winkler similarity per name part, 3 Token set: the whole name compared ignoring the order of the parts, each part paired with its closest part and the score reduced for every part left unmatched.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanction", "MinimumSimilarity",
                "For Jaro-Winkler and Token set, the least similarity from 0 to 1 that counts as a match (0.9 when empty). Not used by Levenshtein.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanction", "Transliterate",
                "1 means Cyrillic and Greek script is transliterated to Latin on both the screened name and the list entries before they are compared, so a name written in Cyrillic can match its Latin spelling; 0 or empty compares as written.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanction", "Description",
                "Optional free text the user enters to describe what this Sanction is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelSanctionVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelSanctionVersion")
                .AddColumn("MatchAlgorithmId").AsInt16().Nullable()
                .AddColumn("MinimumSimilarity").AsDouble().Nullable()
                .AddColumn("Transliterate").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanctionVersion", "MatchAlgorithmId",
                "Enumeration (SanctionMatchAlgorithm): how a screened name is compared with a list entry. 1 Levenshtein edit distance per name part (the default when empty), 2 Jaro-Winkler similarity per name part, 3 Token set: the whole name compared ignoring the order of the parts, each part paired with its closest part and the score reduced for every part left unmatched.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanctionVersion", "MinimumSimilarity",
                "For Jaro-Winkler and Token set, the least similarity from 0 to 1 that counts as a match (0.9 when empty). Not used by Levenshtein.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanctionVersion", "Transliterate",
                "1 means Cyrillic and Greek script is transliterated to Latin on both the screened name and the list entries before they are compared, so a name written in Cyrillic can match its Latin spelling; 0 or empty compares as written.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSanctionVersion", "Description",
                "The Description the Sanction carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelSanction.");
        }

        private static void AlterEntityAnalysisModelSynchronisationNodeStatusEntry(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelSynchronisationNodeStatusEntry")
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelSynchronisationNodeStatusEntry", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSynchronisationNodeStatusEntry", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSynchronisationNodeStatusEntry", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void AlterEntityAnalysisModelSynchronisationSchedule(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelSynchronisationSchedule")
                .AddColumn("EntityAnalysisModelId").AsInt32().Nullable();

            migration.Create.Index("IX_EntityAnalysisModelSynchronisationSchedule_ModelId")
                .OnTable("EntityAnalysisModelSynchronisationSchedule")
                .OnColumn("EntityAnalysisModelId").Ascending();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelSynchronisationSchedule", "EntityAnalysisModelId",
                "The single model this schedule row asks the engine to synchronise. Null means every model in the tenant, which is what every row meant before this column existed. A row for one model leaves the other models of the tenant loaded as they are; the row is removed with the model.");
        }

        private static void AlterEntityAnalysisModelTag(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelTag")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelTag", "Description",
                "Optional free text the user enters to describe what this Tag is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelTagVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelTagVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelTagVersion", "Description",
                "The Description the Tag carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelTag.");
        }

        private static void AlterEntityAnalysisModelTtlCounter(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelTtlCounter")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelTtlCounter", "Description",
                "Optional free text the user enters to describe what this Ttl Counter is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void AlterEntityAnalysisModelTtlCounterVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelTtlCounterVersion")
                .AddColumn("Description").AsString(500).Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelTtlCounterVersion", "Description",
                "The Description the Ttl Counter carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelTtlCounter.");
        }

        private static void AlterEntityAnalysisModelVersion(Migration migration)
        {
            migration.Alter.Table("EntityAnalysisModelVersion")
                .AddColumn("EnablePayloadJObject").AsInt16().Nullable()
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("CacheTtlInterval").AsString().Nullable()
                .AddColumn("CacheTtlIntervalValue").AsInt32().Nullable()
                .AddColumn("EnableActivationArchive").AsInt16().Nullable()
                .AddColumn("EntryPayloadLocationTypeId").AsInt16().Nullable()
                .AddColumn("ApprovalRequirements").AsString().Nullable();

            SchemaComment.OnColumn(migration, "EntityAnalysisModelVersion", "EnablePayloadJObject",
                "The EnablePayloadJObject switch of the earlier version of the model.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelVersion", "Description",
                "The Description the Model carried at the moment this superseded version was copied out of the live row in EntityAnalysisModel.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelVersion", "EntryPayloadLocationTypeId",
                "The payload format of the earlier version of the model.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelVersion", "ApprovalRequirements",
                "The approval requirement the Model carried at the moment this superseded version was copied out of the live row in EntityAnalysisModel.");
        }

        private static void AlterEntityApproval(Migration migration)
        {
            migration.Alter.Table("EntityApproval")
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable()
                .AddColumn("ImportId").AsInt32().Nullable()
                .AddColumn("RequiredApprovals").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "EntityApproval", "RequiredApprovals",
                "How many approvals by different people this version needed when the decision was recorded, taken from the model's approval requirement for the kind of record. The version is in effect once that many people have approved it, so a later change to the requirement never withdraws or grants a version that was already decided. 0 marks the row written when a change was saved under a requirement of no approval. Null on a row written before the requirement was recorded, which is read as 1.");
            SchemaComment.OnColumn(migration, "EntityApproval", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "EntityApproval", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "EntityApproval", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
            SchemaComment.OnColumn(migration, "EntityApproval", "ImportId",
                "The Preservation import that logically deleted the approval as the first step of replacing the tenant's approval history, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
        }
    }
}