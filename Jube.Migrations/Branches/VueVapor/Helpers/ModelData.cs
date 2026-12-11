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

using Jube.Data.Query;

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using DynamicEnvironment;
    using FluentMigrator;

    public static class ModelData
    {
        private const string ApprovedBy = "Administrator";

        public static void EnablePayloadAndSetItsLocation(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "EntityAnalysisModel" SET "EnablePayloadJObject" = 1, "EntryPayloadLocationTypeId" = 1;
                                  UPDATE "EntityAnalysisModelVersion" SET "EnablePayloadJObject" = 1, "EntryPayloadLocationTypeId" = 1;
                                  """);
        }

        public static void SwitchOffShadowAndProcessWhereUnset(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "EntityAnalysisModelActivationRule" SET "Shadow" = 0 WHERE "Shadow" IS NULL;
                                  UPDATE "EntityAnalysisModelActivationRuleVersion" SET "Shadow" = 0 WHERE "Shadow" IS NULL;
                                  UPDATE "EntityAnalysisModelActivationRule" SET "EnableProcess" = 0 WHERE "EnableProcess" IS NULL;
                                  UPDATE "EntityAnalysisModelActivationRuleVersion" SET "EnableProcess" = 0 WHERE "EnableProcess" IS NULL;
                                  """);
        }

        public static void CorrectTheGmailDictionaryExpression(Migration migration)
        {
            migration.Execute.Sql("""
                                  UPDATE "DictionaryEvalExpression" SET "Expression" = 'value.EndsWith("gmail.com")'
                                  WHERE "Name" = 'IsGmailEmail' AND "Expression" = '!value.EndsWith("gmail.com")';
                                  """);
        }

        public static void ApproveExistingOverrides(Migration migration)
        {
            migration.Execute.Sql(BuildOverrideApprovalSql());
        }

        public static void RecordTheRequirementOnExistingApprovals(Migration migration,
            DynamicEnvironment dynamicEnvironment)
        {
            migration.Execute.WithConnection((connection, transaction) =>
            {
                using var command = connection.CreateCommand();
                command.Transaction = transaction;
                command.CommandText = BuildRequirementSql(
                    ResolveVersionOneRequirement(dynamicEnvironment.AppSettings(ApprovalRequirements.Setting)));
                command.ExecuteNonQuery();
            });
        }

        public static int ResolveVersionOneRequirement(string? configured)
        {
            return int.TryParse(configured, out var parsed) && parsed >= ApprovalRequirements.Default
                ? parsed
                : ApprovalRequirements.Default;
        }

        public static string BuildRequirementSql(int approvalsRequired)
        {
            return $"""
                    update "EntityApproval" set "RequiredApprovals" = {approvalsRequired}
                    where "RequiredApprovals" is null and "StateId" = 1;

                    """;
        }

        public static string BuildOverrideApprovalSql()
        {
            return BuildKindSql(22, "EntityAnalysisModelOverride") +
                   BuildKindSql(23, "EntityAnalysisModelActivationRuleOverride");
        }

        private static string BuildKindSql(int kind, string table)
        {
            return $"""
                    insert into "EntityApproval" ("TenantRegistryId","EntityApprovalKindId","EntityId",
                        "EntityVersion","StateId","CreatedDate","CreatedUser","Guid","RequiredApprovals")
                    select m."TenantRegistryId", {kind}, r."Id", coalesce(r."Version", 1), 1,
                        now() at time zone 'utc', '{ApprovedBy}',
                        md5('jube-seed:EntityApproval:{kind}/' || coalesce(r."Guid"::text, r."Id"::text) || '/' || coalesce(r."Version", 1) || '/1')::uuid,
                        1
                    from "{table}" r
                    join "EntityAnalysisModel" m on m."Guid" = r."EntityAnalysisModelGuid" and coalesce(m."Deleted", 0) = 0
                    where coalesce(r."Deleted", 0) = 0
                      and m."TenantRegistryId" is not null
                      and not exists (
                          select 1 from "EntityApproval" a
                          where a."EntityApprovalKindId" = {kind}
                            and a."EntityId" = r."Id"
                            and a."EntityVersion" = coalesce(r."Version", 1)
                            and a."Deleted" = 0);

                    """;
        }
    }
}
