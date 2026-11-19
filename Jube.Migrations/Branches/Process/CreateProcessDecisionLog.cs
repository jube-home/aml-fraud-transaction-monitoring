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

using FluentMigrator;

namespace Jube.Migrations.Branches.Process
{
    [Migration(2026111901000000)]
    public class CreateProcessDecisionLog : Migration
    {
        public override void Up()
        {
            CreateTable();
            CreateIndexes();
            CommentTable();
        }

        public override void Down()
        {
        }

        private void CreateTable()
        {
            Create.Table("ProcessDecisionLog")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().Nullable()
                .WithColumn("CaseKeyValue").AsString(400).Nullable()
                .WithColumn("ProcessInstanceId").AsInt64().Nullable()
                .WithColumn("EngineInstanceId").AsString(64).Nullable()
                .WithColumn("StepKey").AsString(100).Nullable()
                .WithColumn("DecisionKey").AsString(100).NotNullable()
                .WithColumn("DefinitionVersion").AsInt32().NotNullable()
                .WithColumn("InputsJson").AsCustom("jsonb").NotNullable()
                .WithColumn("OutputsJson").AsCustom("jsonb").NotNullable()
                .WithColumn("MatchedRuleIdsJson").AsCustom("jsonb").NotNullable()
                .WithColumn("EvaluatedUser").AsString(255).Nullable()
                .WithColumn("EvaluatedDate").AsDateTime().NotNullable()
                .WithColumn("EngineDecisionInstanceId").AsString(64).Nullable()
                .WithColumn("EngineDeletedDate").AsDateTime().Nullable()
                .WithColumn("EngineDeleteAttempts").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("EngineDeleteReason").AsString(64).Nullable()
                .WithColumn("EngineDeleteLastAttemptDate").AsDateTime().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsByte().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();
        }

        private void CreateIndexes()
        {
            Create.Index("IX_ProcessDecisionLog_Tenant_Case").OnTable("ProcessDecisionLog")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("CaseId").Ascending()
                .OnColumn("Id").Descending();

            Create.Index("IX_ProcessDecisionLog_Tenant_Instance").OnTable("ProcessDecisionLog")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("ProcessInstanceId").Ascending();

            Execute.Sql("CREATE UNIQUE INDEX \"UX_ProcessDecisionLog_Tenant_EngineDecisionInstance\" "
                        + "ON public.\"ProcessDecisionLog\" (\"TenantRegistryId\", \"EngineDecisionInstanceId\") "
                        + "WHERE \"EngineDecisionInstanceId\" IS NOT NULL");

            Execute.Sql("CREATE INDEX \"IX_ProcessDecisionLog_EngineHistoryPending\" "
                        + "ON public.\"ProcessDecisionLog\" (\"Id\") "
                        + "WHERE \"EngineDecisionInstanceId\" IS NOT NULL AND \"EngineDeletedDate\" IS NULL");
        }

        private void CommentTable()
        {
            Comment("ProcessDecisionLog",
                "The record of every decision table evaluation made for a case, kept by Jube so that the engine does "
                + "not have to keep it. Jube writes one row for each evaluation, a decision task inside a process or "
                + "a standalone evaluation, with the inputs, the outputs and the rules that matched, and then deletes "
                + "the engine's own history of the evaluation, because the engine history carries case values and "
                + "cannot be found by case when a data subject asks for erasure. Erasing a case deletes its rows. "
                + "Tenant scoped; read on the case page by anyone who can see the case.");

            Comment("ProcessDecisionLog", "CaseId",
                "The case the evaluation was about, taken from the business key of the process instance or supplied "
                + "by the caller of a standalone evaluation. Empty only when the evaluation could not be tied to a case.");

            Comment("ProcessDecisionLog", "CaseKeyValue",
                "The key value of the case when the row was written, so that an erasure of the subject finds the row "
                + "even when the case row itself is gone.");

            Comment("ProcessDecisionLog", "ProcessInstanceId",
                "The Jube process instance that made the evaluation. Empty for a standalone evaluation.");

            Comment("ProcessDecisionLog", "EngineInstanceId",
                "The engine's own id of that process instance. Empty for a standalone evaluation.");

            Comment("ProcessDecisionLog", "StepKey",
                "The id of the decision task in the diagram that made the evaluation. Empty for a standalone evaluation.");

            Comment("ProcessDecisionLog", "DecisionKey",
                "The key of the decision definition that was evaluated.");

            Comment("ProcessDecisionLog", "DefinitionVersion",
                "The version of the decision definition at the time of the evaluation, as the engine numbered it.");

            Comment("ProcessDecisionLog", "InputsJson",
                "The inputs of the evaluation as a json array of clause name, type and value.");

            Comment("ProcessDecisionLog", "OutputsJson",
                "The outputs of the evaluation as a json array of rule id, variable name, type and value.");

            Comment("ProcessDecisionLog", "MatchedRuleIdsJson",
                "The ids of the rules of the decision table that matched, as a json array of text.");

            Comment("ProcessDecisionLog", "EvaluatedUser",
                "The user the process ran as when the decision was evaluated.");

            Comment("ProcessDecisionLog", "EvaluatedDate",
                "When the engine evaluated the decision, in UTC.");

            Comment("ProcessDecisionLog", "EngineDecisionInstanceId",
                "The id of the engine's history record of this evaluation, which Jube deletes once the row is written. "
                + "Also the key that stops one evaluation being recorded twice. Empty for a standalone evaluation "
                + "that Jube made itself, because the engine does not return the id.");

            Comment("ProcessDecisionLog", "EngineDeletedDate",
                "When the engine's history record was deleted. Empty while the deletion is outstanding, which the "
                + "process status page reports as a problem to act on.");

            Comment("ProcessDecisionLog", "EngineDeleteAttempts",
                "How many times the deletion of the engine's history record has been tried.");

            Comment("ProcessDecisionLog", "Deleted",
                "1 when the row has been logically deleted; Jube never physically deletes it. Every query filters it. "
                + "Only the erasure of a data subject, running as the purge role, removes rows physically.");

            Comment("ProcessDecisionLog", "EngineDeleteLastAttemptDate",
                "When the deletion of the engine's history record was last tried, in UTC, which the back-off between "
                + "attempts is measured from.");

            Comment("ProcessDecisionLog", "EngineDeleteReason",
                "Why the last attempt to delete the engine's history record failed, as a short code; never error text.");
        }

        private void Comment(string table, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{quoted}'");
        }

        private void Comment(string table, string column, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{quoted}'");
        }
    }
}
