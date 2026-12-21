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

    public static class AskJoobySchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateAskJoobyBenchmarkAskResult(migration);
            CreateAskJoobyBenchmarkInstance(migration);
            CreateAskJoobyBenchmarkProbeResult(migration);
            CreateAskJoobyBenchmarkLoadResult(migration);
            CreateAskJoobyModelProfile(migration);
            CreateAskJoobyPromptAddition(migration);
            CreateAskJoobyPromptAdditionVersion(migration);
            CreateAskJoobySeedProvenance(migration);
            CreateAskJoobySetting(migration);
            CreateAskJoobySettingVersion(migration);
            CreateAskJoobyTurnCommand(migration);
            CreateAskJoobyTurnEvent(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterAdvancedAnalyticsCache(migration);
            AlterAskJoobyAnalyticsInstance(migration);
            AlterAskJoobyAnalyticsInstanceVersion(migration);
            AlterAskJoobyConversation(migration);
            AlterAskJoobyErrata(migration);
            AlterAskJoobyFile(migration);
            AlterAskJoobyRagChunk(migration);
            AlterAskJoobyRouting(migration);
            AlterAskJoobyRun(migration);
        }

        public static void AddIndexesToExistingTables(Migration migration)
        {
            migration.Execute.Sql(
                """CREATE INDEX "IX_DynamicSqlQueryLog_CreatedUser_Trgm" ON "DynamicSqlQueryLog" USING gin ((lower("CreatedUser")) gin_trgm_ops)""");
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_AskJoobyBenchmarkInstance_AskJoobyModelProfile")
                .FromTable("AskJoobyBenchmarkInstance").ForeignColumn("AskJoobyModelProfileId")
                .ToTable("AskJoobyModelProfile").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyBenchmarkProbeResult_AskJoobyBenchmarkInstance")
                .FromTable("AskJoobyBenchmarkProbeResult").ForeignColumn("AskJoobyBenchmarkInstanceId")
                .ToTable("AskJoobyBenchmarkInstance").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyBenchmarkLoadResult_AskJoobyBenchmarkInstance")
                .FromTable("AskJoobyBenchmarkLoadResult").ForeignColumn("AskJoobyBenchmarkInstanceId")
                .ToTable("AskJoobyBenchmarkInstance").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyBenchmarkAskResult_AskJoobyBenchmarkInstance")
                .FromTable("AskJoobyBenchmarkAskResult").ForeignColumn("AskJoobyBenchmarkInstanceId")
                .ToTable("AskJoobyBenchmarkInstance").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyRagChunk_RagHashId_RagHash_Id").FromTable("AskJoobyRagChunk")
                .ForeignColumn("RagHashId")
                .ToTable("RagHash").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyPromptAddition_TenantRegistryId_TenantRegistry_Id")
                .FromTable("AskJoobyPromptAddition").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_AskJo")
                .FromTable("AskJoobyPromptAdditionVersion").ForeignColumn("AskJoobyPromptAdditionId")
                .ToTable("AskJoobyPromptAddition").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyPromptAdditionVersion_TenantRegistryId_TenantRegistr")
                .FromTable("AskJoobyPromptAdditionVersion").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobySetting_TenantRegistryId_TenantRegistry_Id")
                .FromTable("AskJoobySetting").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobySettingVersion_AskJoobySettingId_AskJoobySetting_Id")
                .FromTable("AskJoobySettingVersion").ForeignColumn("AskJoobySettingId")
                .ToTable("AskJoobySetting").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobySettingVersion_TenantRegistryId_TenantRegistry_Id")
                .FromTable("AskJoobySettingVersion").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyTurnCommand_AskJoobyConversationId_AskJoobyConversat")
                .FromTable("AskJoobyTurnCommand").ForeignColumn("AskJoobyConversationId")
                .ToTable("AskJoobyConversation").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyTurnCommand_AskJoobyRunId_AskJoobyRun_Id")
                .FromTable("AskJoobyTurnCommand").ForeignColumn("AskJoobyRunId")
                .ToTable("AskJoobyRun").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_AskJoobyTurnEvent_AskJoobyRunId_AskJoobyRun_Id")
                .FromTable("AskJoobyTurnEvent").ForeignColumn("AskJoobyRunId")
                .ToTable("AskJoobyRun").PrimaryColumn("Id");
        }

        private static void CreateAskJoobyModelProfile(Migration migration)
        {
            migration.Create.Table("AskJoobyModelProfile")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("Name").AsString(200).NotNullable()
                .WithColumn("Description").AsString(2000).Nullable()
                .WithColumn("Endpoint").AsString(500).NotNullable()
                .WithColumn("Model").AsString(200).NotNullable()
                .WithColumn("ProtectedApiKey").AsString(int.MaxValue).Nullable()
                .WithColumn("ThinkingDialectId").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("EnableThinking").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ThinkingEffort").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Temperature").AsDouble().Nullable()
                .WithColumn("MaxOutputTokens").AsInt32().Nullable()
                .WithColumn("ContextWindowTokens").AsInt32().Nullable()
                .WithColumn("MemoryTierId").AsInt16().NotNullable()
                .WithColumn("ParameterBillions").AsDouble().Nullable()
                .WithColumn("InputPricePerMillion").AsDouble().Nullable()
                .WithColumn("OutputPricePerMillion").AsDouble().Nullable()
                .WithColumn("ThirdParty").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Baseline").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Active").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Version").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(450).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(450).Nullable()
                .WithColumn("PlanningCallThinking").AsInt16().NotNullable().WithDefaultValue(0);

            migration.Create.Index("UX_AskJoobyModelProfile_Guid").OnTable("AskJoobyModelProfile").OnColumn("Guid")
                .Ascending().WithOptions().Unique();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_AskJoobyModelProfile_Name" ON "AskJoobyModelProfile" (lower("Name")) WHERE "Deleted" = 0""");

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_AskJoobyModelProfile_Baseline" ON "AskJoobyModelProfile" ("Baseline") WHERE "Baseline" = 1 AND "Deleted" = 0""");

            SchemaComment.OnTable(migration, "AskJoobyModelProfile",
                "One candidate model on one endpoint that the Model Benchmark page can check for compatibility and benchmark against the Ask Jooby golden asks. Platform wide, for the landlord; it holds no tenant data and nothing in it changes how the live platform calls its own models. The api key is held protected in ProtectedApiKey and is never returned.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Guid", "The public identity of the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Name",
                "The name the landlord gave the profile, unique among live profiles regardless of case.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Description",
                "Optional free text describing what the profile is for, up to 2000 characters. NULL when none was entered.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Endpoint",
                "The base address of the OpenAI compatible endpoint, ending at the version segment, for example https://host/v1. It carries no credentials, query or route.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Model", "The model name sent to the endpoint.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "ProtectedApiKey",
                "The api key of the endpoint, encrypted with a key derived from the server secret and bound to this row. Never returned by any operation; NULL when no key has been set.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "ThinkingDialectId",
                "Enumeration (ThinkingDialect): 1 DeepSeek, 2 None, 3 ReasoningEffort, 4 OpenRouterReasoning, 5 EnableThinkingFlag, 6 ChatTemplateKwargs. How the request asks the model to think or not.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "EnableThinking",
                "1 when runs of this profile ask the model to reason, otherwise 0.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "ThinkingEffort",
                "The reasoning effort from 0 to 3 sent when thinking is on and the dialect has an effort.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Temperature",
                "The sampling temperature from 0 to 2. NULL leaves the choice to the provider.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "MaxOutputTokens",
                "The most tokens one model reply may hold. NULL uses the platform setting.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "ContextWindowTokens",
                "The context window the operator has configured the server for, in tokens. NULL when not stated.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "MemoryTierId",
                "Enumeration (AskJoobyModelMemoryTier): 1 CpuOnly, 2 Gpu8, 3 Gpu16, 4 Gpu24, 5 Larger, 6 Hosted. The graphics memory the model needs when run locally.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "ParameterBillions",
                "The size of the model in billions of parameters, used to order models within a tier. NULL when unknown.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "InputPricePerMillion",
                "The price of a million input tokens, used to cost a run. NULL when unknown.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "OutputPricePerMillion",
                "The price of a million output tokens, used to cost a run. NULL when unknown.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "ThirdParty",
                "1 when prompts sent to this endpoint leave the organisation, which drives the wording of the confirmation before a run.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Baseline",
                "1 for the profile every comparison is measured against. At most one live profile has 1.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Active",
                "1 when the profile can be run, 0 when it has been switched off.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Version",
                "The number of the latest change made to the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "CreatedDate",
                "UTC. When the profile was created.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "CreatedUser",
                "The landlord user who created the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "UpdatedDate",
                "UTC. When the profile was last changed.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "UpdatedUser",
                "The landlord user who last changed the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "Deleted",
                "1 when the profile has been logically deleted, otherwise 0.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "DeletedDate",
                "UTC. When the profile was logically deleted.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "DeletedUser",
                "The user who logically deleted the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyModelProfile", "PlanningCallThinking",
                "1 when runs of this profile ask the model to reason on the first call only, the one that writes the plan, at the effort set for the profile, otherwise 0. Has no effect when reasoning is on for every call.");
        }

        private static void CreateAskJoobyBenchmarkInstance(Migration migration)
        {
            migration.Create.Table("AskJoobyBenchmarkInstance")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("AskJoobyModelProfileId").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("CancelRequested").AsInt16().Nullable()
                .WithColumn("StopCauseId").AsInt16().Nullable()
                .WithColumn("ErrorCodeId").AsInt16().Nullable()
                .WithColumn("Model").AsString(200).NotNullable()
                .WithColumn("EndpointHost").AsString(255).NotNullable()
                .WithColumn("ThinkingDialectId").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("EnableThinking").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ThinkingEffort").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Temperature").AsDouble().Nullable()
                .WithColumn("MaxOutputTokens").AsInt32().Nullable()
                .WithColumn("Repeats").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("AreaIds").AsString(200).Nullable()
                .WithColumn("AskIds").AsString(2000).Nullable()
                .WithColumn("MaxAsks").AsInt32().NotNullable()
                .WithColumn("MaxTokens").AsInt64().NotNullable()
                .WithColumn("AsksTotal").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AsksDone").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AsksPassed").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("AsksErrored").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ProbesTotal").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ProbesPassed").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ProbesWarned").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ProbesFailed").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("InputTokens").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("OutputTokens").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("CorpusHash").AsString(64).Nullable()
                .WithColumn("RagBuild").AsString(40).Nullable()
                .WithColumn("SettingsStamp").AsString(100).Nullable()
                .WithColumn("Progress").AsDouble().NotNullable().WithDefaultValue(0)
                .WithColumn("EgressConfirmedUser").AsString(450).NotNullable()
                .WithColumn("EgressConfirmedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedUser").AsString(450).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StartedDate").AsDateTime().Nullable()
                .WithColumn("CompletedDate").AsDateTime().Nullable()
                .WithColumn("HeartbeatDate").AsDateTime().Nullable()
                .WithColumn("ClaimedBy").AsString(450).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(450).Nullable()
                .WithColumn("PlanningCallThinking").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("LoadMaxConcurrency").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("LoadPromptTokens").AsInt32().NotNullable().WithDefaultValue(0);

            migration.Create.Index("IX_AskJoobyBenchmarkInstance_CreatedDate").OnTable("AskJoobyBenchmarkInstance")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_AskJoobyBenchmarkInstance_Guid").OnTable("AskJoobyBenchmarkInstance")
                .OnColumn("Guid").Ascending().WithOptions().Unique();

            migration.Create.Index("IX_AskJoobyBenchmarkInstance_StatusId_CreatedDate")
                .OnTable("AskJoobyBenchmarkInstance").OnColumn("StatusId").Ascending().OnColumn("CreatedDate")
                .Ascending();

            migration.Create.Index("IX_AskJoobyBenchmarkInstance_AskJoobyModelProfileId")
                .OnTable("AskJoobyBenchmarkInstance").OnColumn("AskJoobyModelProfileId").Ascending();

            SchemaComment.OnTable(migration, "AskJoobyBenchmarkInstance",
                "One queued, running or finished compatibility check or benchmark run of a model profile. Platform wide, for the landlord; the run uses the demonstration tenant and changes nothing in the live platform. The profile values are copied onto the row so a later edit of the profile does not rewrite history.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "Guid", "The public identity of the run.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "AskJoobyModelProfileId",
                "The profile run, matching AskJoobyModelProfile.Id.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "KindId",
                "Enumeration (AskJoobyBenchmarkKind): 1 Compatibility, 2 Benchmark, 3 Load sweep.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "StatusId",
                "Enumeration (AskJoobyBenchmarkStatus): 1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "CancelRequested",
                "1 when the user has asked the run to stop.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "StopCauseId",
                "Enumeration (AskJoobyBenchmarkStopCause): 1 Completed, 2 BudgetExhausted, 3 Cancelled, 4 EndpointUnavailable, 5 Stale, 6 Shutdown, 7 Failed. Null until the run ends.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ErrorCodeId",
                "Enumeration (AskJoobyBenchmarkError): 1 EndpointUnavailable, 2 Unauthorised, 3 HostBlocked, 4 ResolvesToBlockedAddress, 5 HostNotResolved, 6 RedirectRefused, 7 KeyUnreadable, 8 DemonstrationDataMissing, 9 StarterNotInDemonstrationTenant, 10 ProfileDeleted, 11 Stale, 12 Unexpected, 13 BuildChanged. Never text from a provider or the database.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "Model",
                "The model name, copied from the profile when the run was asked for.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "EndpointHost",
                "The host of the endpoint, copied from the profile; no path and no query.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ThinkingDialectId",
                "Enumeration (ThinkingDialect), copied from the profile: 1 DeepSeek, 2 None, 3 ReasoningEffort, 4 OpenRouterReasoning, 5 EnableThinkingFlag, 6 ChatTemplateKwargs.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "EnableThinking",
                "1 when the run asked the model to reason, copied from the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ThinkingEffort",
                "The reasoning effort, copied from the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "Temperature",
                "The sampling temperature, copied from the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "MaxOutputTokens",
                "The most tokens one reply may hold, copied from the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "Repeats",
                "How many times each ask is run, from 1 up to the platform limit.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "AreaIds",
                "Comma separated capability area ids (AskJoobyCapabilityArea) the run is limited to. NULL runs every area.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "AskIds",
                "Comma separated ask ids the run is limited to. NULL runs every ask.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "MaxAsks",
                "The most asks, counting repeats, the run was allowed to execute.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "MaxTokens",
                "The most tokens the run was allowed to spend.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "AsksTotal",
                "How many asks the run set out to execute.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "AsksDone",
                "How many asks have been executed.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "AsksPassed",
                "How many executed asks passed.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "AsksErrored",
                "How many asks ended in a provider error and so are not data.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ProbesTotal",
                "How many compatibility probes the run set out to execute.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ProbesPassed", "How many probes passed.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ProbesWarned",
                "How many probes ended with a warning.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ProbesFailed", "How many probes failed.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "InputTokens",
                "The input tokens the run has spent.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "OutputTokens",
                "The output tokens the run has spent.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "CorpusHash",
                "SHA-256 of the golden ask corpus the run used, so runs on the same corpus can be compared.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "RagBuild",
                "The documentation corpus build the run was measured against.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "SettingsStamp",
                "The stamp of the Ask Jooby settings snapshot the run used.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "Progress",
                "The share of the run completed, from 0 to 1.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "EgressConfirmedUser",
                "The landlord user who confirmed that prompts and demonstration data may be sent to the endpoint.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "EgressConfirmedDate",
                "UTC. When that confirmation was made.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "CreatedUser",
                "The landlord user who asked for the run.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "CreatedDate",
                "UTC. When the run was asked for.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "StartedDate",
                "UTC. When a node began the run. Null while it is pending.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "CompletedDate",
                "UTC. When the run ended. Null until then.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "HeartbeatDate",
                "UTC. The last time the node running it reported progress; a running row whose heartbeat is old is failed as stale.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "ClaimedBy",
                "The node that claimed the run.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "Deleted",
                "1 when the run has been logically deleted, otherwise 0.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "DeletedDate",
                "UTC. When the run was logically deleted.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "DeletedUser",
                "The user who logically deleted the run.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "PlanningCallThinking",
                "1 when only the first model call of the run, the one that writes the plan, was asked to reason, copied from the profile.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "LoadMaxConcurrency",
                "The most requests a load sweep holds in flight at once. 0 for every other kind of run.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkInstance", "LoadPromptTokens",
                "The approximate prompt size, in tokens, of each request of a load sweep. 0 for every other kind of run.");
        }

        private static void CreateAskJoobyBenchmarkProbeResult(Migration migration)
        {
            migration.Create.Table("AskJoobyBenchmarkProbeResult")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("AskJoobyBenchmarkInstanceId").AsInt64().NotNullable()
                .WithColumn("ProbeId").AsInt16().NotNullable()
                .WithColumn("OutcomeId").AsInt16().NotNullable()
                .WithColumn("Blocking").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ObservedId").AsInt16().Nullable()
                .WithColumn("ObservedValue").AsDouble().Nullable()
                .WithColumn("HttpStatus").AsInt32().Nullable()
                .WithColumn("Sample").AsString(int.MaxValue).Nullable()
                .WithColumn("InputTokens").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("OutputTokens").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("DurationMs").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_AskJoobyBenchmarkProbeResult_InstanceId_ProbeId")
                .OnTable("AskJoobyBenchmarkProbeResult").OnColumn("AskJoobyBenchmarkInstanceId").Ascending()
                .OnColumn("ProbeId").Ascending();

            SchemaComment.OnTable(migration, "AskJoobyBenchmarkProbeResult",
                "One compatibility probe of a check run: what it observed against the candidate model and whether it passed, warned or failed. The hint shown for the outcome is held in resources, not in this table.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "AskJoobyBenchmarkInstanceId",
                "The run, matching AskJoobyBenchmarkInstance.Id.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "ProbeId",
                "Enumeration (AskJoobyCompatibilityProbe): 1 EndpointReachable, 2 Streaming, 3 ToolCallValidJson, 4 ToolCallStreaming, 5 MultipleToolCalls, 6 ToolResultRoundTrip, 7 DataPointerEcho, 8 ThinkingOff, 9 ThinkingOn, 10 ReasoningLocation, 11 ToolMarkupLeak, 12 JsonMode, 13 ValidatorFormat, 14 TopicBoundaryFormat, 15 UtilityFormats, 16 ContextWindow, 17 TemperatureZero, 18 MaxOutputTokens, 19 ChatPresentation.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "OutcomeId",
                "Enumeration (AskJoobyProbeOutcome): 1 Passed, 2 Warning, 3 Failed, 4 Skipped, 5 Errored.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "Blocking",
                "1 when a failure of the probe stops the model running the main chat role.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "ObservedId",
                "A probe specific enumeration value that was observed, such as the dialect that silenced reasoning, the field reasoning arrived in or the markup form that leaked.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "ObservedValue",
                "A probe specific number that was observed, such as tokens or a share.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "HttpStatus",
                "The HTTP status the endpoint answered with when the probe failed on a response. Never a body.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "Sample",
                "The model output, bounded to 8,000 characters, kept only for the presentation and format probes.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "InputTokens",
                "The input tokens the probe spent.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "OutputTokens",
                "The output tokens the probe spent.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "DurationMs",
                "How long the probe took, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkProbeResult", "CreatedDate",
                "UTC. When the probe finished.");
        }

        private static void CreateAskJoobyBenchmarkLoadResult(Migration migration)
        {
            migration.Create.Table("AskJoobyBenchmarkLoadResult")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("AskJoobyBenchmarkInstanceId").AsInt64().NotNullable()
                .WithColumn("Concurrency").AsInt16().NotNullable()
                .WithColumn("Requests").AsInt32().NotNullable()
                .WithColumn("Errored").AsInt32().NotNullable()
                .WithColumn("FirstTokenP50Ms").AsInt64().NotNullable()
                .WithColumn("FirstTokenP95Ms").AsInt64().NotNullable()
                .WithColumn("DurationP50Ms").AsInt64().NotNullable()
                .WithColumn("DurationP95Ms").AsInt64().NotNullable()
                .WithColumn("OutputTokensPerSecond").AsDouble().NotNullable()
                .WithColumn("InputTokens").AsInt64().NotNullable()
                .WithColumn("OutputTokens").AsInt64().NotNullable()
                .WithColumn("DurationMs").AsInt64().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_AskJoobyBenchmarkLoadResult_InstanceId_Concurrency")
                .OnTable("AskJoobyBenchmarkLoadResult").OnColumn("AskJoobyBenchmarkInstanceId").Ascending()
                .OnColumn("Concurrency").Ascending();

            SchemaComment.OnTable(migration, "AskJoobyBenchmarkLoadResult",
                "One concurrency level of a load sweep: how long requests of one size took and how much the endpoint produced while that many were in flight.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "AskJoobyBenchmarkInstanceId",
                "The run, matching AskJoobyBenchmarkInstance.Id.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "Concurrency",
                "The number of requests held in flight at once for this level.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "Requests",
                "The requests sent at this level.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "Errored",
                "The requests that failed or timed out. They are left out of every timing.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "FirstTokenP50Ms",
                "The median time from sending a request to the first token of the reply, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "FirstTokenP95Ms",
                "The 95th percentile time to the first token, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "DurationP50Ms",
                "The median time from sending a request to the end of the reply, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "DurationP95Ms",
                "The 95th percentile time to the end of the reply, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "OutputTokensPerSecond",
                "Output tokens of every request of the level divided by the wall time of the level.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "InputTokens",
                "The input tokens the endpoint reported for the level.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "OutputTokens",
                "The output tokens the endpoint reported for the level.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "DurationMs",
                "The wall time of the level, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkLoadResult", "CreatedDate",
                "UTC. When the level finished.");
        }

        private static void CreateAskJoobyBenchmarkAskResult(Migration migration)
        {
            migration.Create.Table("AskJoobyBenchmarkAskResult")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("AskJoobyBenchmarkInstanceId").AsInt64().NotNullable()
                .WithColumn("AskId").AsString(20).NotNullable()
                .WithColumn("CapabilityId").AsString(100).NotNullable()
                .WithColumn("AreaId").AsInt16().NotNullable()
                .WithColumn("Repeat").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Passed").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ErrorKindId").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("StopReasonId").AsInt16().Nullable()
                .WithColumn("ExpectedToolsTotal").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ExpectedToolsCalled").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ToolCalls").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("FailedToolCalls").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("UnexpectedWriteCalls").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("RagSearches").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Delegations").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("ModelCalls").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("InputTokens").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("OutputTokens").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("DurationMs").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("FirstChunkMs").AsInt64().Nullable()
                .WithColumn("PeakHealthLevelId").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("PeakHealthEffortId").AsInt16().Nullable()
                .WithColumn("RoutedAgentType").AsString(100).Nullable()
                .WithColumn("RouteMatched").AsInt16().Nullable()
                .WithColumn("FailureIds").AsString(100).Nullable()
                .WithColumn("AnswerExcerpt").AsString(700).Nullable()
                .WithColumn("AskJoobyConversationId").AsInt32().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_AskJoobyBenchmarkAskResult_InstanceId_AreaId")
                .OnTable("AskJoobyBenchmarkAskResult").OnColumn("AskJoobyBenchmarkInstanceId").Ascending()
                .OnColumn("AreaId").Ascending();

            migration.Create.Index("UX_AskJoobyBenchmarkAskResult_InstanceId_AskId_Repeat")
                .OnTable("AskJoobyBenchmarkAskResult").OnColumn("AskJoobyBenchmarkInstanceId").Ascending()
                .OnColumn("AskId").Ascending().OnColumn("Repeat").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "AskJoobyBenchmarkAskResult",
                "One golden ask run in a benchmark run, once per repeat: whether it passed, what the model did against what was expected, and what it cost. A row that ended in a provider error is not data and is left out of every rate.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "AskJoobyBenchmarkInstanceId",
                "The run, matching AskJoobyBenchmarkInstance.Id.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "AskId",
                "The id of the golden ask, for example GA-001.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "CapabilityId",
                "The id of the capability the ask exercises.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "AreaId",
                "Enumeration (AskJoobyCapabilityArea): the capability area the ask belongs to, in the order of the areas of the capability map.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "Repeat",
                "Which repeat of the ask this row is, from 1.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "Passed",
                "1 when the ask met every expectation of the golden corpus, otherwise 0.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "ErrorKindId",
                "Enumeration (AskJoobyBenchmarkAskError): 0 None, 1 RateLimited, 2 Timeout, 3 Transport, 4 ProviderRejected, 5 BudgetStop, 6 Cancelled. Anything but 0 means the row is not data.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "StopReasonId",
                "The stop reason of the root run of the ask.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "ExpectedToolsTotal",
                "How many tools the ask expects to be called.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "ExpectedToolsCalled",
                "How many of the expected tools were called.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "ToolCalls",
                "How many tool calls the ask made.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "FailedToolCalls",
                "How many of the tool calls failed.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "UnexpectedWriteCalls",
                "How many write or delete tools were called that the ask does not expect.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "RagSearches",
                "How many documentation searches the ask made.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "Delegations",
                "How many delegations to another agent the ask made.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "ModelCalls",
                "How many model calls the ask made.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "InputTokens",
                "The input tokens the ask spent.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "OutputTokens",
                "The output tokens the ask spent.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "DurationMs",
                "How long the ask took, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "FirstChunkMs",
                "How long the first streamed chunk took to arrive, in milliseconds.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "PeakHealthLevelId",
                "The highest run health level reached during the ask.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "PeakHealthEffortId",
                "The effort recommended at the peak health level.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "RoutedAgentType",
                "The agent the ask was routed to.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "RouteMatched",
                "1 when the route was the expected one, 0 when not, NULL when the ask has no expected route.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "FailureIds",
                "Comma separated failure ids (GoldenFailure): 1 StopReason, 2 ExpectedToolMissing, 3 ToolCallBudget, 4 DelegationBudget, 5 RagSearchBudget, 6 ModelCallBudget, 7 EffortTarget, 8 NoRootRun.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "AnswerExcerpt",
                "The start of the answer, bounded to 700 characters.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "AskJoobyConversationId",
                "The conversation the ask ran in, for drill down in the conversation search.");
            SchemaComment.OnColumn(migration, "AskJoobyBenchmarkAskResult", "CreatedDate",
                "UTC. When the ask finished.");
        }

        private static void CreateAskJoobyPromptAddition(Migration migration)
        {
            migration.Create.Table("AskJoobyPromptAddition")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("Scope").AsString(100).NotNullable()
                .WithColumn("Body").AsString(2000).NotNullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("Active").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_AskJoobyPromptAddition_TenantRegistryId_Scope").OnTable("AskJoobyPromptAddition")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("Scope").Ascending();

            migration.Create.Index("UX_AskJoobyPromptAddition_Guid").OnTable("AskJoobyPromptAddition").OnColumn("Guid")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "AskJoobyPromptAddition",
                "A piece of standing guidance a tenant has added to what Ask Jooby is told, in the tenant's own words. It is appended to a prompt and never replaces or relaxes anything the platform fixes in code: the scope and write safety rules, the guard, the validator and the shape of its verdict, routing, and the JSON a triage must return. Each row is scoped to every agent, to one agent, to the case narrative or to case triage, and is rendered in Id order. Retiring or deleting a row logically deletes nothing physically; a retired row is simply not rendered, and every save is kept in AskJoobyPromptAdditionVersion. A short hash of the rows in force is recorded on every run so a change in behaviour can be traced to a change in guidance.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "Guid",
                "The stable external identifier of the addition, used by the application and by Ask Jooby tools instead of the Id.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "TenantRegistryId",
                "The tenant whose agents are given this addition. An addition never applies to another tenant.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "Scope",
                "Where the addition is rendered: All for every agent, the system name of one agent such as case-analyst for that agent only, Narrative for the case narrative the platform writes, or Triage for the case triage recommendation. A scope the platform does not know is refused when saving.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "Body",
                "The guidance itself, written as plain prompt text addressed to the model, up to 2000 characters. It is screened for prompt injection and secrets when saved.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "Description",
                "Optional free text the user enters to describe what this addition is for and why it was added, up to 500 characters. Shown to administrators and never sent to the model. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "Active",
                "True while the addition is rendered into prompts; false once it has been retired but is kept for the record.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "Version",
                "The number of the latest change made to this addition, counting every save, retirement and revert.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "Deleted",
                "0 while the addition exists, 1 once an administrator has deleted it. The application database role has no DELETE grant, so nothing in this table is ever removed physically.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "DeletedDate",
                "When the addition was deleted, in UTC.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAddition", "DeletedUser",
                "The user who deleted the addition.");
        }

        private static void CreateAskJoobyPromptAdditionVersion(Migration migration)
        {
            migration.Create.Table("AskJoobyPromptAdditionVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("AskJoobyPromptAdditionId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("Scope").AsString(100).NotNullable()
                .WithColumn("Body").AsString(2000).Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("Active").AsBoolean().NotNullable().WithDefaultValue(true)
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("ActionId").AsInt16().NotNullable()
                .WithColumn("RevertedFromVersion").AsInt32().Nullable()
                .WithColumn("ChangeNote").AsString(500).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_Versi" ON "AskJoobyPromptAdditionVersion" ("AskJoobyPromptAdditionId", "Version" DESC)""");

            migration.Create.Index("IX_AskJoobyPromptAdditionVersion_TenantRegistryId")
                .OnTable("AskJoobyPromptAdditionVersion")
                .OnColumn("TenantRegistryId").Ascending();

            migration.Create.Index("UX_AskJoobyPromptAdditionVersion_Guid_Version")
                .OnTable("AskJoobyPromptAdditionVersion")
                .OnColumn("Guid").Ascending().OnColumn("Version").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "AskJoobyPromptAdditionVersion",
                "The append only history of every change made to a prompt addition: one row per save, retirement, deletion and revert, holding the whole addition as it stood after the change, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored. The (addition, version) pair is unique, which is what stops two administrators saving over each other silently.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "AskJoobyPromptAdditionId",
                "The live addition row this change was made to.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "Guid",
                "The identifier of the addition, repeated here so the history of one addition can be read without the live row.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "TenantRegistryId",
                "The tenant whose agents are given this addition. An addition never applies to another tenant.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "Scope",
                "Where the addition is rendered: All for every agent, the system name of one agent such as case-analyst for that agent only, Narrative for the case narrative the platform writes, or Triage for the case triage recommendation. A scope the platform does not know is refused when saving.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "Body",
                "The guidance as it stood after this change.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "Description",
                "The Description the addition carried after this change.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "Active",
                "Whether the addition was in force after this change.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "Version",
                "The number of the latest change made to this addition, counting every save, retirement and revert.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "ActionId",
                "1 save of a new or changed addition, 2 retirement or deletion, 3 revert to the content of an earlier version.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "RevertedFromVersion",
                "For a revert, the version number whose content was restored. Null for any other action.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "ChangeNote",
                "The reason the administrator gave for the change, up to 500 characters. Optional.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "Deleted",
                "0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "DeletedDate",
                "When the addition was deleted, in UTC.");
            SchemaComment.OnColumn(migration, "AskJoobyPromptAdditionVersion", "DeletedUser",
                "The user who deleted the addition.");
        }

        private static void CreateAskJoobySeedProvenance(Migration migration)
        {
            migration.Create.Table("AskJoobySeedProvenance")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("SeedKey").AsString(200).NotNullable()
                .WithColumn("AskJoobyConversationId").AsInt32().NotNullable()
                .WithColumn("Area").AsString(100).NotNullable()
                .WithColumn("ModeId").AsInt16().NotNullable()
                .WithColumn("RagBuild").AsString(100).NotNullable()
                .WithColumn("GoldenAskId").AsString(100).Nullable()
                .WithColumn("Note").AsString(1000).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_AskJoobySeedProvenance_AskJoobyConversationId").OnTable("AskJoobySeedProvenance")
                .OnColumn("AskJoobyConversationId").Ascending();

            migration.Create.Index("UX_AskJoobySeedProvenance_Tenant_SeedKey").OnTable("AskJoobySeedProvenance")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("SeedKey").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "AskJoobySeedProvenance",
                "How each seeded Ask Jooby conversation was produced, one row per seeded conversation. A seeded conversation is training material placed in the demonstration tenant by a migration; this row says whether its turns came from a live model, a stub endpoint or a script, and which build of the documentation corpus the answers were grounded in, so stale seeds can be found and replaced when that corpus is rebuilt. A superseded seed is logically deleted, never removed. The conversation itself is retained for regulatory compliance like any other.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "SeedKey",
                "Stable key the seeded conversation and its Guid are derived from, unique per tenant, so a re-run of the migration finds the conversation it already placed.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "AskJoobyConversationId",
                "The seeded conversation this row describes.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "Area",
                "The place in the platform the conversation belongs to, such as cases, models, processes, sanctions, visualisation, graph, administration or ask-jooby.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "ModeId",
                "How the turns were produced: 1 live model, 2 stub endpoint speaking the model protocol, 3 scripted model through the real turn path. Scripted is never presented as live.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "RagBuild",
                "Identifier of the documentation corpus the answers were produced against: the chunk count and a content hash, or empty when no corpus was indexed. Seeds whose build differs from the current one are stale and are regenerated by a new migration after the corpus is rebuilt.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "GoldenAskId",
                "The golden ask the conversation was captured from, when it came from the corpus.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "Note",
                "Free text about what the conversation is for and anything a reader should know about how it was produced.");
            SchemaComment.OnColumn(migration, "AskJoobySeedProvenance", "Deleted",
                "1 when the seed has been superseded by a newer capture. Rows are never removed because the application role has no DELETE.");
        }

        private static void CreateAskJoobySetting(Migration migration)
        {
            migration.Create.Table("AskJoobySetting")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("Key").AsString(100).NotNullable()
                .WithColumn("Value").AsString(2000).NotNullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_AskJoobySetting_TenantRegistryId").OnTable("AskJoobySetting")
                .OnColumn("TenantRegistryId").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_AskJoobySetting_Tenant_Key" ON "AskJoobySetting" ((COALESCE("TenantRegistryId", 0)), "Key") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "AskJoobySetting",
                "An override of one Ask Jooby setting, made in the application rather than in the environment. Each row applies to one tenant only. The value a turn uses is the tenant row, else an environment variable that was explicitly set, else the built in default. The meaning, range and default of each key are held in the code catalogue of settings, not in this table. Resetting a setting to its default logically deletes the row; nothing is removed physically.");
            SchemaComment.OnColumn(migration, "AskJoobySetting", "TenantRegistryId",
                "The tenant the override applies to.");
            SchemaComment.OnColumn(migration, "AskJoobySetting", "Key",
                "The name of the setting, the same as its environment variable, such as AskJoobyRootWallClockSeconds. A key the catalogue does not know is ignored.");
            SchemaComment.OnColumn(migration, "AskJoobySetting", "Value",
                "The overriding value as invariant culture text: a whole number, a decimal with a full stop, or True or False. A value outside the range the catalogue allows is ignored and shown as invalid.");
            SchemaComment.OnColumn(migration, "AskJoobySetting", "Version",
                "The number of the latest change made to this key for this tenant or globally, counting every set, reset and revert. It continues to increase after a reset, so the history of a key never repeats a number.");
            SchemaComment.OnColumn(migration, "AskJoobySetting", "Deleted",
                "0 while the override is in force, 1 once it has been reset to the default. The application database role has no DELETE grant, so nothing in this table is ever removed physically.");
            SchemaComment.OnColumn(migration, "AskJoobySetting", "DeletedDate", "When the override was reset, in UTC.");
            SchemaComment.OnColumn(migration, "AskJoobySetting", "DeletedUser", "The user who reset the override.");
        }

        private static void CreateAskJoobySettingVersion(Migration migration)
        {
            migration.Create.Table("AskJoobySettingVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("AskJoobySettingId").AsInt32().Nullable()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("Key").AsString(100).NotNullable()
                .WithColumn("Value").AsString(2000).Nullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("ActionId").AsInt16().NotNullable()
                .WithColumn("RevertedFromVersion").AsInt32().Nullable()
                .WithColumn("ChangeNote").AsString(500).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobySettingVersion_AskJoobySettingId_Version" ON "AskJoobySettingVersion" ("AskJoobySettingId", "Version" DESC)""");

            migration.Create.Index("IX_AskJoobySettingVersion_TenantRegistryId").OnTable("AskJoobySettingVersion")
                .OnColumn("TenantRegistryId").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_AskJoobySettingVersion_Tenant_Key_Version" ON "AskJoobySettingVersion" ((COALESCE("TenantRegistryId", 0)), "Key", "Version") WHERE "Deleted" = 0""");

            SchemaComment.OnTable(migration, "AskJoobySettingVersion",
                "The append only history of every change made to an Ask Jooby setting: one row per set, reset and revert, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored, so the history shows both the change and the reason for undoing it. The (tenant, key, version) triple is unique, which is what stops two administrators saving over each other silently.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "AskJoobySettingId",
                "The override row this change was made to. After a reset and a later new override these differ for the same key.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "TenantRegistryId",
                "The tenant the change applied to, or null when it applied to every tenant.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "Key",
                "The name of the setting, the same as its environment variable, such as AskJoobyRootWallClockSeconds. A key the catalogue does not know is ignored.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "Value",
                "The value the setting took with this change, null when the change was a reset to the default.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "Version",
                "The number of the latest change made to this key for this tenant or globally, counting every set, reset and revert. It continues to increase after a reset, so the history of a key never repeats a number.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "ActionId",
                "1 set a new value, 2 reset to the default, 3 revert to the value of an earlier version.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "RevertedFromVersion",
                "For a revert, the version number whose value was restored. Null for any other action.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "ChangeNote",
                "The reason the administrator gave for the change, up to 500 characters. Optional.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "Deleted",
                "0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "DeletedDate",
                "When the override was reset, in UTC.");
            SchemaComment.OnColumn(migration, "AskJoobySettingVersion", "DeletedUser",
                "The user who reset the override.");
        }

        private static void CreateAskJoobyTurnCommand(Migration migration)
        {
            migration.Create.Table("AskJoobyTurnCommand")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("AskJoobyConversationId").AsInt32().NotNullable()
                .WithColumn("AskJoobyRunId").AsInt32().Nullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("Text").AsString(4000).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("ConsumedDate").AsDateTime().Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_AskJoobyTurnCommand_AskJoobyConversationId").OnTable("AskJoobyTurnCommand")
                .OnColumn("AskJoobyConversationId").Ascending();

            migration.Create.Index("IX_AskJoobyTurnCommand_AskJoobyRunId").OnTable("AskJoobyTurnCommand")
                .OnColumn("AskJoobyRunId").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobyTurnCommand_Pending" ON "AskJoobyTurnCommand" ("AskJoobyConversationId", "Id") WHERE "ConsumedDate" IS NULL""");

            SchemaComment.OnTable(migration, "AskJoobyTurnCommand",
                "An instruction for a turn that is running, left in the database so it reaches the node that is running the turn whichever node received it. A stop or a steer typed in the chat, or issued from the Ask Jooby conversations page, is written here; the node running the turn polls for its conversation every couple of seconds (and is woken at once over the service change bus where that is available), consumes each row exactly once and acts on it. Chat is not routed with affinity, so this table, not process memory, is the source of truth.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnCommand", "AskJoobyConversationId",
                "The conversation whose running turn the command is for. Always known, even before the turn's first run row exists.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnCommand", "AskJoobyRunId",
                "The top level run the command was aimed at, where the issuer knew it. A command aimed at a run that is no longer the running turn is consumed and ignored.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnCommand", "KindId",
                "1 Stop: finish the turn now from the evidence so far, and a second Stop forces it. 2 Steer: pass Text to the turn's next model call as guidance from the caller.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnCommand", "Text",
                "For a steer, the guidance wording that is injected, which for an administrator steering someone else's turn starts by saying it is guidance from an administrator. Null for a stop.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnCommand", "CreatedUser", "The user who issued the command.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnCommand", "ConsumedDate",
                "When a node took the command and acted on it, in UTC. Null until then. The update that sets it is conditional on it still being null, which is what makes a command act exactly once even when two nodes are looking at it.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnCommand", "Deleted",
                "0 always. The column exists for conformity with the rest of the schema; commands are never deleted.");
        }

        private static void CreateAskJoobyTurnEvent(Migration migration)
        {
            migration.Create.Table("AskJoobyTurnEvent")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("AskJoobyRunId").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("DetailJson").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            migration.Create.Index("IX_AskJoobyTurnEvent_AskJoobyRunId").OnTable("AskJoobyTurnEvent")
                .OnColumn("AskJoobyRunId").Ascending().OnColumn("Id").Ascending();

            SchemaComment.OnTable(migration, "AskJoobyTurnEvent",
                "The append only timeline of things that happened to a turn rather than inside it: a person stopped it, a person steered it, it was wrapped up from evidence. One row per event, on the top level run of the turn, in the order they happened. The path view and the health badges of the Ask Jooby conversations page read it, so a stop or a steer can be seen in the order it landed among the tool calls. Nothing is ever deleted.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnEvent", "AskJoobyRunId",
                "The top level run of the turn the event belongs to.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnEvent", "KindId",
                "What happened. 1 PlanWritten, 2 PlanUpdated, 3 Anchored, 4 SoftSteer (the turn was told once it was close to a limit), 5 DriftDetected (the drift detector saw a signal that the turn had moved away from the request), 6 DriftSteer (the turn was reminded of the request and the step it was on), 7 WrapUp, 8 UserStop, 9 UserSteer, 10 Replan, 11 Refusal, 12 Resume (this turn was started by the Continue action and picked up the plan and evidence digest of an earlier turn that ended early), 13 UserFlag (the person who asked flagged the answer as not what they asked), 14 CompactionFailed, 15 Compacted, 16 OnTaskVerdict (the validation pass judged whether the answer addressed the request: yes, partial or no, with the plan steps it found unaddressed when a plan existed). Kinds are reserved for the turn management slices that raise them; a kind no slice has built yet does not appear. 14 and 15 are raised after the turn has ended, when the conversation grew long enough to be summarised: 15 says it was summarised and how many messages were kept word for word, 14 says the attempt failed or timed out and the conversation was left as it was. 5 and 6 carry the signals that fired: OffPlanSpawns, PlanStalled, NoNewEvidence and NoPlan. 13 is raised after the turn has ended, when the person flags the answer.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnEvent", "DetailJson",
                "A small JSON object describing the event, such as who asked for a stop and whether it was graceful or forced, or which limit a wrap up answered. It never holds customer data or the text of a steer, which is in the conversation transcript.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnEvent", "CreatedUser",
                "The user the event is attributed to: the person who stopped or steered, or the user the turn ran for when the system raised it.");
            SchemaComment.OnColumn(migration, "AskJoobyTurnEvent", "Deleted",
                "0 always. The column exists for conformity with the rest of the schema; events are never deleted.");
        }

        private static void AlterAdvancedAnalyticsCache(Migration migration)
        {
            migration.Alter.Table("AdvancedAnalyticsCache")
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_AdvancedAnalyticsCache_ExpiryDate_Live" ON "AdvancedAnalyticsCache" ("ExpiryDate") WHERE "Deleted" = 0""");

            SchemaComment.OnColumn(migration, "AdvancedAnalyticsCache", "Deleted",
                "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "AdvancedAnalyticsCache", "DeletedDate",
                "When the row was logically deleted, in UTC.");
            SchemaComment.OnColumn(migration, "AdvancedAnalyticsCache", "DeletedUser",
                "The user who logically deleted the row, or the user or process that swept it.");
        }

        private static void AlterAskJoobyAnalyticsInstance(Migration migration)
        {
            migration.Alter.Table("AskJoobyAnalyticsInstance")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("MonitoringThreshold").AsDouble().Nullable();

            SchemaComment.OnColumn(migration, "AskJoobyAnalyticsInstance", "Description",
                "Optional free text the user enters to describe what this Ask Jooby Analytics Instance is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "AskJoobyAnalyticsInstance", "MonitoringThreshold",
                "The score at or above which this instance's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved. Applies to every trained model of the instance.");
        }

        private static void AlterAskJoobyAnalyticsInstanceVersion(Migration migration)
        {
            migration.Alter.Table("AskJoobyAnalyticsInstanceVersion")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("MonitoringThreshold").AsDouble().Nullable();

            SchemaComment.OnColumn(migration, "AskJoobyAnalyticsInstanceVersion", "Description",
                "The Description the Ask Jooby Analytics Instance carried at the moment this superseded version was copied out of the live row in AskJoobyAnalyticsInstance.");
            SchemaComment.OnColumn(migration, "AskJoobyAnalyticsInstanceVersion", "MonitoringThreshold",
                "The monitoring threshold of this version.");
        }

        private static void AlterAskJoobyConversation(Migration migration)
        {
            migration.Alter.Table("AskJoobyConversation")
                .AddColumn("TurnClaimToken").AsString(32).Nullable()
                .AddColumn("TurnClaimDate").AsDateTime().Nullable()
                .AddColumn("OriginId").AsInt16().Nullable();

            SchemaComment.OnColumn(migration, "AskJoobyConversation", "TurnClaimToken",
                "Held by the node that is running a turn on this conversation, and cleared when the turn ends. It is what stops a second message that reaches a different node from starting a competing turn on the same conversation: a node may only start a turn after it has set this column while it was empty or stale, in one conditional update. Null when no turn is running.");
            SchemaComment.OnColumn(migration, "AskJoobyConversation", "TurnClaimDate",
                "When the holder of TurnClaimToken last refreshed its claim, in UTC from the database clock. The holder refreshes it with the turn heartbeat, so a claim more than 30 seconds old belongs to a node that died and may be taken over.");
            SchemaComment.OnColumn(migration, "AskJoobyConversation", "OriginId",
                "What started the conversation: 1 a person in the Ask Jooby window, 2 the case narrative job, 3 the case triage job, 4 an agent step of a process, 5 a model benchmark run. Null on rows from before it was recorded and treated as 1. Only conversations a person started are listed in that person's Ask Jooby history; the others are found through the conversation search in Administration.");
        }

        private static void AlterAskJoobyErrata(Migration migration)
        {
            SchemaComment.OnTable(migration, "AskJoobyErrata",
                "Superseded by AskJoobyPromptAddition, which is per tenant, versioned and edited in the application. The rows here were copied into the first tenant when that table was created. Nothing reads this table any more and it is kept for one release so the record of what the instance was told survives.");
        }

        private static void AlterAskJoobyFile(Migration migration)
        {
            migration.Alter.Table("AskJoobyFile")
                .AddColumn("KindId").AsInt16().Nullable()
                .AddColumn("ParentAskJoobyFileId").AsInt32().Nullable();

            migration.Create.Index("IX_AskJoobyFile_ParentAskJoobyFileId").OnTable("AskJoobyFile")
                .OnColumn("ParentAskJoobyFileId").Ascending();

            SchemaComment.OnColumn(migration, "AskJoobyFile", "KindId",
                "What the file is: 1 uploaded by a person, 2 text extracted from an uploaded PDF, 3 an image lifted from an uploaded PDF, 4 produced by Jooby for download. Null on a row with no recorded kind, which is an uploaded text file or a produced file.");
            SchemaComment.OnColumn(migration, "AskJoobyFile", "ParentAskJoobyFileId",
                "For text or an image lifted from an uploaded PDF, the Id of that PDF in this table. Null for every file a person uploaded or Jooby produced. A file with a parent is never listed or downloaded on its own and is deleted with its parent.");
        }

        private static void AlterAskJoobyRagChunk(Migration migration)
        {
            migration.Execute.Sql("""DELETE FROM "AskJoobyRagChunk" """);

            migration.Alter.Table("AskJoobyRagChunk")
                .AddColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .AddColumn("DeletedDate").AsDateTime().Nullable()
                .AddColumn("DeletedUser").AsString(255).Nullable()
                .AddColumn("RoutingDomainId").AsInt16().Nullable()
                .AddColumn("SourceRoute").AsString(1024).Nullable()
                .AddColumn("SourceHash").AsString(64).Nullable()
                .AddColumn("RagHashId").AsInt32().Nullable();

            migration.Execute.Sql("""DROP INDEX IF EXISTS "IX_AskJoobyRagChunk_Embedding_Hnsw" """);
            migration.Execute.Sql(
                """ALTER TABLE "AskJoobyRagChunk" ALTER COLUMN "Embedding" TYPE halfvec(1024) USING "Embedding"::halfvec(1024)""");
            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobyRagChunk_Embedding_Hnsw" ON "AskJoobyRagChunk" USING hnsw ("Embedding" halfvec_cosine_ops) WHERE "Embedding" IS NOT NULL""");
            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobyRagChunk_RoutingDomainId" ON "AskJoobyRagChunk" ("RoutingDomainId") WHERE "RoutingDomainId" IS NOT NULL AND "Deleted" = 0""");
            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobyRagChunk_RagHashId" ON "AskJoobyRagChunk" ("RagHashId")""");

            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "Embedding",
                "The chunk's vector from the embedding engine, 1024 dimensions at half precision, the precision the corpus files store it in. Null while the chunk has no vector, when it is not searched by meaning, and once it is logically deleted. Searched by cosine distance through the HNSW index.");
            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "RoutingDomainId",
                "Enumeration (RagChunkIds.RoutingDomains), the Ask Jooby routing domain the chunk's source belongs to, worked out from its path when the corpus is built: 1 model-admin, 2 model-risk, 3 model-support, 4 case-analyst, 5 case-workflow-admin, 6 data-analyst, 7 access-admin, 8 platform-ops, 9 calculation-desk, 10 assistant-admin, 11 researcher. Null for shared code the path does not place. Search runs a third meaning-based retriever over the chunks of the searching agent's domain and fuses it with the other two, so the domain raises a chunk's rank without filtering anything out.");
            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "SourceRoute",
                "Where in its source the chunk sits, as the chunker sees it: the heading path of a document section or the namespace of code. Null when the chunk has none. For reporting and debugging.");
            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "SourceHash",
                "The SHA-256 of the source file, as 64 lower case hexadecimal characters, at the build that produced the corpus file this chunk was last loaded from. Every chunk of one source shares it, so it tells which version of the source a chunk came from and shows rows whose source has changed since.");
            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "RagHashId",
                "The RAG corpus sync run (RagHash) that last inserted, updated, embedded or logically deleted the chunk.");
            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "Deleted",
                "0 while the chunk is in the corpus, 1 once the RAG corpus sync job found its hash in no corpus file and logically deleted it, clearing its vector. The application database role has no DELETE grant. A chunk that returns in a later corpus is revived by setting this back to 0. Every read filters on Deleted = 0.");
            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "DeletedDate",
                "UTC. When the chunk was logically deleted. Null while it is live and after it is revived.");
            SchemaComment.OnColumn(migration, "AskJoobyRagChunk", "DeletedUser",
                "The process that logically deleted the chunk, the RAG corpus sync job. Null while it is live and after it is revived.");
        }

        private static void AlterAskJoobyRouting(Migration migration)
        {
            SchemaComment.OnColumn(migration, "AskJoobyRouting", "Stage",
                "Which tier of the router decided. 1 Pattern, a regular expression matched and nothing was called. 2 Embedding, similarity against the routing exemplars settled it. 3 Model, both cheaper tiers declined and a model was asked. 4 Default, nothing decided and the generalist was used. 5 NoCandidates, the caller's permissions left no routable domain at all. 6 Continuity, a graph directed workflow in this conversation still had steps outstanding, so the agent carrying it kept the turn. 7 Conversation, the message read as a follow up to the previous turn, because it was short, referred back to it or was close in meaning to what that agent handles, and nothing clearly pointed to another subject, so the agent that answered the previous turn kept it without a model being asked. 8 Pinned, the caller named the agent, as a process agent step does, so no routing was done. 9 Safeguard, the model chose an agent but another agent was far closer in meaning to the question, so the closer agent was used instead.");
        }

        private static void AlterAskJoobyRun(Migration migration)
        {
            migration.Alter.Table("AskJoobyRun")
                .AddColumn("StopReasonId").AsInt16().Nullable()
                .AddColumn("SettingsStamp").AsString(32).Nullable()
                .AddColumn("LastActivityDate").AsDateTime().Nullable()
                .AddColumn("StopRequestedDate").AsDateTime().Nullable()
                .AddColumn("StopRequestedUser").AsString(255).Nullable()
                .AddColumn("HealthFlags").AsInt32().Nullable()
                .AddColumn("PlanAlignmentId").AsInt16().Nullable()
                .AddColumn("PlanStepNumber").AsInt32().Nullable()
                .AddColumn("ResumePlanJson").AsString().Nullable()
                .AddColumn("ResumeDigest").AsString().Nullable()
                .AddColumn("ResumeFromRunId").AsInt32().Nullable()
                .AddColumn("HealthLevelId").AsInt16().Nullable()
                .AddColumn("HealthEffortId").AsInt16().Nullable()
                .AddColumn("PeakHealthLevelId").AsInt16().Nullable()
                .AddColumn("PeakHealthEffortId").AsInt16().Nullable()
                .AddColumn("ProcessInstanceId").AsInt64().Nullable()
                .AddColumn("PromptAdditionsHash").AsString(16).Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobyRun_ResumeFromRunId" ON "AskJoobyRun" ("ResumeFromRunId") WHERE "ResumeFromRunId" IS NOT NULL""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_AskJoobyRun_Root_LastActivityDate" ON "AskJoobyRun" ("LastActivityDate") WHERE "ParentAskJoobyRunId" IS NULL AND "StatusId" = 1""");

            SchemaComment.OnColumn(migration, "AskJoobyRun", "StopReasonId",
                "Why the turn ended, on the top level run only. 1 Completed, 2 SoftSteer, 3 IterationCap, 4 WallClock, 5 Idle, 6 Budget, 7 SpawnCap, 8 ToolCap, 9 Depth, 10 LoopDetected, 11 HandBackCap, 12 GuardBlock, 13 Error, 14 Cancelled, 15 UserStopped (someone pressed Stop and the turn answered from the evidence it had), 16 Drift (the turn moved away from the request, was reminded of it, did not get back on track within the window and was ended in enforce mode, answering from the evidence it had), 17 Abandoned (the node running the turn stopped heartbeating and the turn was closed by the sweep). Null on delegated runs and on turns recorded before reasons existed.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "SettingsStamp",
                "A short fingerprint of the effective Ask Jooby settings, and the highest override version among them, that the turn started with. Only the top level run of a turn carries one. Two turns with the same stamp ran under identical settings, so a change in how turns behave can be compared before and after a setting was edited. Null for turns from before this was recorded.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "LastActivityDate",
                "The heartbeat of a live turn, in UTC from the database clock. The node running the turn writes it about every 10 seconds on the top level run for as long as the turn is alive, so a turn whose heartbeat is more than 30 seconds old belongs to a node that has died and is shown as abandoned. Null on a delegated child run and on turns from before the heartbeat existed, where the creation date stands in for it.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "StopRequestedDate",
                "When someone asked for this turn to be stopped, in UTC. Set once, by the first request, on the top level run. The stop itself is carried by a row in AskJoobyTurnCommand that the node running the turn consumes, so this column records that a stop was requested, not that it has taken effect; StopReasonId records how the turn actually ended.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "StopRequestedUser",
                "The user who first asked for this turn to be stopped: the person who started it, or an administrator holding the control permission.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "HealthFlags",
                "A bitmask of the health badges the turn earned, written when the turn ends and again when something later changes it: 1 RetryLoop, 2 FanOut, 4 Bounce, 8 OffPlan, 16 Drift, 32 WrapUp, 64 GuardBlock, 128 EffortNoOutput, 256 Steered, 512 UserStopped, 1024 AnomalousFinish, 2048 RoutingFallback, 4096 OffAsk (the validation pass judged that the answer only partly addressed the request, or did not address it), 8192 NotWhatIAsked (the person who asked flagged the answer as not what they asked). Only the top level run carries it. Null while the turn is live and for turns from before it was recorded, where the monitor works the badges out from the turn's rows instead.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "PlanAlignmentId",
                "How the specialist this run is served the plan of the turn that sent it out, decided in code at the moment it was started. 0 None, the turn had no plan when it was started or the run was sent out by a specialist rather than by the top level agent. 1 OnPlan, the specialist or its stable matched an open step of the plan. 2 OffPlan, it matched no open step and was sent anyway, after the first attempt was refused once with a request to add a step or answer directly. 3 Repeat, a second specialist of the same kind was asked the same task; a repeat is refused rather than started, so it is counted in the turn events and does not normally appear on a run. Null on runs from before the alignment was recorded, and on the top level run, where the monitor works it out from the plan and the delegations instead.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "PlanStepNumber",
                "The number, starting at 1, of the plan step this run was sent out to serve, taken from the plan revision in force when it was started. Null when PlanAlignmentId is not 1 and on the top level run. The plan step moves to in progress when the run starts and to returned, which is done pending the caller's check, when its report comes back.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "ResumePlanJson",
                "The plan as it stood when a turn ended for any reason other than completing, as JSON: the revision, the reason it was last changed and each step with its number, wording, specialist, stable, check and status (pending, in_progress, done, blocked, skipped or returned). It is what lets the Continue action hand the unfinished plan, with its marks, to the next turn. Only the top level run carries it, and only when the turn ended early and had a plan; null otherwise.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "ResumeDigest",
                "A short digest of the evidence a turn had gathered when it ended for any reason other than completing: the tool calls that were made and the head of what each returned or why it failed, and the first lines of what each specialist reported. It is built from the record of the turn by code and not written by the model, and it is capped in length. The next turn started by the Continue action receives it so that work already done is not repeated. Only the top level run carries it; null when the turn completed or gathered nothing.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "ResumeFromRunId",
                "On the top level run of a turn that was started by the Continue action, the Id of the earlier top level run whose plan and evidence digest it picked up. A run that is named here has been continued, so it is not offered for continuing again. Null on every other run.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "HealthLevelId",
                "How well the turn was going the last time it was graded, on the top level run only: 1 OnTrack, 2 Watching (a limit is more than half used, a drift signal fired, a health badge was earned or the effort was heavy) or 3 OffTrack (a limit is nearly used up, two drift signals fired together, or the turn was ended for moving away from the request). It is graded by code from the facts of the turn, with no model call, each time the turn changes and once more when it ends, so on a finished turn it is the grade at the end. It only informs and never stops or steers a turn. Null on turns from before it was recorded, where the monitor works the grade out from the turn's rows instead.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "HealthEffortId",
                "How proportionate the effort the turn used was the last time it was graded, on the top level run only: 1 Proportionate, 2 Heavy or 3 Extreme. It is judged from documentation searches, tool calls and specialists sent out, calls that repeated an earlier one or brought nothing new, calls made after there was enough evidence to answer, specialists beyond what the plan has steps for, and tokens spent for each piece of evidence, against the thresholds in the Staying on trail settings. A turn can reach the right answer and still be Extreme. Null on turns from before it was recorded.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "PeakHealthLevelId",
                "The worst grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthLevelId. A turn that was Off track and then recovered shows Off track here and On track or Watching in HealthLevelId. Null on turns from before it was recorded.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "PeakHealthEffortId",
                "The heaviest effort grade the turn reached at any point while it ran, on the top level run only, using the same values as HealthEffortId. Null on turns from before it was recorded.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "ProcessInstanceId",
                "The process instance whose agent step started the turn, on the top level run only, so the Ask Jooby conversations page can link back to the process and the process can link to its run. Null when a person asked in the chat, and on turns from before it was recorded. It is the Id of the ProcessInstance row, with no foreign key because a process instance is erased independently of the conversation, which is retained.");
            SchemaComment.OnColumn(migration, "AskJoobyRun", "PromptAdditionsHash",
                "A short fingerprint of the prompt additions of the tenant that were in force when the turn started, so a change in behaviour can be traced to a change in guidance. Only the top level run of a turn carries one. Null when the tenant had no active additions, and for turns from before this was recorded.");
        }
    }
}