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

    public static class CaseAgentSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseAgentReplay(migration);
            CreateCaseAgentReplayResult(migration);
            CreateCaseAgentReplayResultNote(migration);
            CreateCaseAgentRun(migration);
        }

        private static void CreateCaseAgentReplay(Migration migration)
        {
            migration.Create.Table("CaseAgentReplay")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("PromptText").AsString(4000).Nullable()
                .WithColumn("AgentDefinitionHash").AsString(64).NotNullable()
                .WithColumn("ModelName").AsString(200).Nullable()
                .WithColumn("FromDate").AsDateTime().NotNullable()
                .WithColumn("ToDate").AsDateTime().NotNullable()
                .WithColumn("MaximumCases").AsInt32().NotNullable()
                .WithColumn("AsOfMinutes").AsInt32().NotNullable()
                .WithColumn("CaseWorkflowGuid").AsGuid().Nullable()
                .WithColumn("CasesSelected").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CasesScored").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Error").AsString(500).Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StartedDate").AsDateTime().Nullable()
                .WithColumn("CompletedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_CaseAgentReplay_Guid").OnTable("CaseAgentReplay").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseAgentReplay",
                "A replay of the triage prompt over closed cases: for each case the model is shown only the facts that existed shortly after the case was created, with no tools, and its recommendation is compared with the outcome people actually reached. It measures a prompt and model, not the live tool-using agent.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "TenantRegistryId",
                "The tenant whose cases are replayed.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "StatusId",
                "Enumeration (CaseAgentReplayStatus): 1 Pending, 2 Running, 3 Completed, 4 Failed.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "PromptText",
                "The prompt under test, or empty for the built-in replay prompt.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "AgentDefinitionHash",
                "SHA-256 of the prompt used, so replays can be compared by definition.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "ModelName", "The model id the provider reported.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "FromDate",
                "UTC. Cases closed at or after this instant are replayed.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "ToDate",
                "UTC. Cases closed before this instant are replayed.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "MaximumCases",
                "The most cases replayed, newest closed first.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "AsOfMinutes",
                "How many minutes after a case was created the facts are cut off. Nothing later is shown to the model.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "CaseWorkflowGuid",
                "Only cases of this workflow, when given.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "CasesSelected",
                "How many closed cases the replay chose.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "CasesScored",
                "How many of them the model answered usably.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "Error",
                "A plain reason a failed replay failed; never database text.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "StartedDate",
                "When the job began the replay (UTC). Null while it is pending.");
            SchemaComment.OnColumn(migration, "CaseAgentReplay", "CompletedDate",
                "When the replay finished or failed (UTC). Null until then.");
        }

        private static void CreateCaseAgentReplayResult(Migration migration)
        {
            migration.Create.Table("CaseAgentReplayResult")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("ReplayGuid").AsGuid().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("HumanOutcomeId").AsInt16().NotNullable()
                .WithColumn("RecommendedOutcomeId").AsInt16().Nullable()
                .WithColumn("AsOfDate").AsDateTime().NotNullable()
                .WithColumn("Rationale").AsString(4000).Nullable()
                .WithColumn("Evidence").AsString(4000).Nullable()
                .WithColumn("DispositionId").AsInt16().Nullable()
                .WithColumn("DispositionUser").AsString().Nullable()
                .WithColumn("DispositionDate").AsDateTime().Nullable();

            migration.Create.Index("IX_CaseAgentReplayResult_Case").OnTable("CaseAgentReplayResult")
                .OnColumn("ReplayGuid").Ascending().OnColumn("CaseId").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseAgentReplayResult",
                "The model's recommendation for one closed case in a replay, beside the outcome people reached.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "ReplayGuid",
                "The replay. Joins CaseAgentReplay on Guid.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "CaseId", "The closed case.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "HumanOutcomeId",
                "Enumeration (CaseStatusOutcome) of the status the case closed in: 1 Confirmed, 2 Not confirmed.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "RecommendedOutcomeId",
                "Enumeration (CaseStatusOutcome) the model recommended: 1 Confirmed, 2 Not confirmed, 0 inconclusive; empty when the answer was unusable.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "AsOfDate",
                "UTC. The cut-off of the facts shown to the model.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "Rationale",
                "What the model wrote to explain its recommendation, word for word; empty when the answer was unusable or the replay ran before reasons were kept.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "Evidence",
                "A JSON array of the short citations the model gave of the facts it relied on; empty when it gave none.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "DispositionId",
                "Enumeration (CaseAgentReplayDisposition), the finding of a person who audited this result: 1 The agent was right, 2 The analyst was right, 3 Unclear; empty until somebody has audited it.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "DispositionUser",
                "The user who last set the disposition.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResult", "DispositionDate",
                "UTC. When the disposition was last set.");
        }

        private static void CreateCaseAgentReplayResultNote(Migration migration)
        {
            migration.Create.Table("CaseAgentReplayResultNote")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseAgentReplayResultId").AsInt64().NotNullable()
                .WithColumn("Note").AsString(2000).NotNullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_CaseAgentReplayResultNote_Result").OnTable("CaseAgentReplayResultNote")
                .OnColumn("CaseAgentReplayResultId").Ascending().OnColumn("Id").Ascending();

            SchemaComment.OnTable(migration, "CaseAgentReplayResultNote",
                "A note written by a person auditing one result of a replay. A result has any number of notes; a note is never changed or removed.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResultNote", "CaseAgentReplayResultId",
                "The audited result. Joins CaseAgentReplayResult on Id.");
            SchemaComment.OnColumn(migration, "CaseAgentReplayResultNote", "Note", "The note, as written.");
        }

        private static void CreateCaseAgentRun(Migration migration)
        {
            migration.Create.Table("CaseAgentRun")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("RecommendedOutcomeId").AsInt16().NotNullable()
                .WithColumn("Rationale").AsString(4000).NotNullable()
                .WithColumn("Evidence").AsString(8000).Nullable()
                .WithColumn("FactsHash").AsString(64).NotNullable()
                .WithColumn("AskJoobyConversationId").AsInt32().Nullable()
                .WithColumn("ModelName").AsString(200).Nullable()
                .WithColumn("AgentDefinitionHash").AsString(64).NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("OverrideReason").AsString(500).Nullable()
                .WithColumn("DecidedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseAgentRun_AskJoobyConversationId" ON "CaseAgentRun" ("AskJoobyConversationId") WHERE "AskJoobyConversationId" IS NOT NULL""");

            migration.Execute.Sql("""CREATE INDEX "IX_CaseAgentRun_Case" ON "CaseAgentRun" ("CaseId", "Id" DESC)""");

            migration.Create.Index("IX_CaseAgentRun_Guid").OnTable("CaseAgentRun").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseAgentRun",
                "A recommendation made headlessly and read-only by the case triage agent for one open case. The agent only recommends; an analyst accepts it or overrides it with a reason, and nothing here closes a case.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "TenantRegistryId", "The tenant the case belongs to.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "CaseId", "The case the recommendation is about.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "RecommendedOutcomeId",
                "Enumeration (CaseStatusOutcome) the agent recommends: 1 Confirmed, 2 Not confirmed, 0 inconclusive.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "Rationale", "The agent's reasoning in plain prose.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "Evidence",
                "JSON array of short citations of the facts the agent relied on.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "FactsHash",
                "Hash of the case facts at the time; a new run is only made when the facts change.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "AskJoobyConversationId",
                "The AskJooby conversation that holds the agent's full working, for audit.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "ModelName",
                "The model id the provider reported for the run, kept as governance evidence.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "AgentDefinitionHash",
                "SHA-256 of the triage prompt the run used, so runs can be compared by definition.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "StateId",
                "Enumeration (CaseAgentRunState): 1 Pending, 2 Accepted, 3 Overridden, 4 Superseded by a newer run.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "OverrideReason",
                "The analyst's reason for overriding the recommendation.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "DecidedUser",
                "The analyst who accepted or overrode the recommendation.");
            SchemaComment.OnColumn(migration, "CaseAgentRun", "DecidedDate",
                "When the recommendation was accepted or overridden.");
        }
    }
}