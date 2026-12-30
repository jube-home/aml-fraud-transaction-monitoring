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
    using System.Collections.Generic;
    using FluentMigrator;

    public static class PermissionData
    {
        public const int EditRulePermissionId = 26;
        public const int TriggerPermissionId = 73;
        public const int StopPermissionId = 74;
        public const int ModelTestRequestPermissionId = 97;

        public const string EditRuleName = "Read Write Reprocessing Rule";
        public const string TriggerName = "Trigger Reprocessing Run";
        public const string StopName = "Stop or Delete Reprocessing Run";
        public const string ModelTestRequestName = "Send Model Test Request";

        public const string GrantCaseSupervisionToAdministratorsSql = """
                                                                      INSERT INTO "RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId",
                                                                          "Active", "CreatedDate", "CreatedUser", "Version", "Guid")
                                                                      SELECT r."Id", 18, 1, now() at time zone 'utc', 'Administrator', 1,
                                                                             md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM "TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/18')::uuid
                                                                      FROM "RoleRegistry" r
                                                                      WHERE r."Name" = 'Administrator'
                                                                        AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                                                                        AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" x
                                                                                        WHERE x."RoleRegistryId" = r."Id"
                                                                                          AND x."PermissionSpecificationId" = 18);
                                                                      """;

        public const string HoldsEveryVersionOnePermissionSql = """
                                                                NOT EXISTS (SELECT 1 FROM "PermissionSpecification" s
                                                                            WHERE (s."Id" BETWEEN 1 AND 26 OR s."Id" BETWEEN 28 AND 40
                                                                                   OR s."Id" BETWEEN 42 AND 48 OR s."Id" BETWEEN 60 AND 66)
                                                                              AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" h
                                                                                              WHERE h."RoleRegistryId" = r."Id"
                                                                                                AND h."PermissionSpecificationId" = s."Id"
                                                                                                AND coalesce(h."Active", 1) = 1
                                                                                                AND (h."Deleted" = 0 OR h."Deleted" IS NULL)))
                                                                """;

        public static readonly IReadOnlyList<(int Id, string Name)> AddedPermissions =
        [
            (49, "View Graph"),
            (50, "Author Graph"),
            (51, "Resolve Graph Entities and Patterns"),
            (67, "Author Case Workflow SQL"),
            (68, "Release Held Payments"),
            (69, "Author Case Workflow Release Hooks"),
            (70, "Approve Case Suppressions"),
            (71, "Override Case Checklist Gate"),
            (72, "View Svirfd"),
            (75, "File Case Reports"),
            (76, "Approve Case Reports"),
            (77, "View Case Reports"),
            (78, "Request Erasure and Export Subject Data"),
            (79, "Approve Erasure"),
            (80, "Approve Entity Risk Ratings"),
            (81, "Author Process Definitions"),
            (82, "Start Processes"),
            (83, "Complete Process Tasks"),
            (84, "Administer Process Incidents"),
            (85, "Administer Process Hooks"),
            (86, "View Process Monitoring"),
            (87, "Read Ask Jooby Settings"),
            (88, "Write Ask Jooby Settings"),
            (89, "Read Ask Jooby Runs"),
            (90, "Control Ask Jooby Runs"),
            (91, "Read Ask Jooby Conversations"),
            (92, "Request Payment Hold Decision Outside A Case"),
            (93, "Provision Default Visualisations"),
            (94, "Provision Default Processes"),
            (95, "Provision Default Security Roles"),
            (96, "Provision Default Working Calendar")
        ];

        public static void AddPermissions(Migration migration)
        {
            foreach (var (id, name) in AddedPermissions)
            {
                Add(migration, id, name);
            }
        }

        public static void GrantChecklistOverrideToCaseSupervisors(Migration migration)
        {
            migration.Execute.Sql("""
                                  INSERT INTO "RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active",
                                      "CreatedDate", "CreatedUser", "Version", "Guid")
                                  SELECT DISTINCT p."RoleRegistryId", 71, 1, now() at time zone 'utc', 'Administrator', 1,
                                         md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM "TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/71')::uuid
                                  FROM "RoleRegistryPermission" p
                                  JOIN "RoleRegistry" r ON r."Id" = p."RoleRegistryId"
                                  WHERE p."PermissionSpecificationId" = 18
                                    AND p."Active" = 1
                                    AND (p."Deleted" = 0 OR p."Deleted" IS NULL)
                                    AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" x
                                                    WHERE x."RoleRegistryId" = p."RoleRegistryId" AND x."PermissionSpecificationId" = 71);
                                  """);
        }

        public static void GrantCaseSupervisionToAdministrators(Migration migration)
        {
            migration.Execute.Sql(GrantCaseSupervisionToAdministratorsSql);
        }

        public static void SplitReprocessingPermission(Migration migration)
        {
            migration.Update.Table("PermissionSpecification")
                .Set(new { Name = EditRuleName })
                .Where(new { Id = EditRulePermissionId });

            migration.Insert.IntoTable("PermissionSpecification")
                .Row(new { Id = TriggerPermissionId, Name = TriggerName });
            migration.Insert.IntoTable("PermissionSpecification").Row(new { Id = StopPermissionId, Name = StopName });

            migration.Execute.Sql(BuildReprocessingBackfillSql(TriggerPermissionId));
            migration.Execute.Sql(BuildReprocessingBackfillSql(StopPermissionId));
        }

        public static void NameTelemetryPermissionsAsDeleted(Migration migration)
        {
            migration.Update.Table("PermissionSpecification")
                .Set(new { Name = "Deleted - no effect (OpenTelemetry Log Counter is landlord only)" })
                .Where(new { Id = 42 });

            migration.Update.Table("PermissionSpecification")
                .Set(new { Name = "Deleted - no effect (OpenTelemetry Exclude is landlord only)" })
                .Where(new { Id = 43 });
        }

        public static string BuildAdministratorGrantSql(int permissionId)
        {
            return $"""
                    INSERT INTO "RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active", "CreatedDate", "CreatedUser", "Version", "Guid")
                    SELECT r."Id", {permissionId}, 1, now() at time zone 'utc', 'Administrator', 1,
                           md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM "TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/' || {permissionId})::uuid
                    FROM "RoleRegistry" r
                    WHERE (r."Name" = 'Administrator' OR {HoldsEveryVersionOnePermissionSql})
                      AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                      AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" x WHERE x."RoleRegistryId" = r."Id"
                          AND x."PermissionSpecificationId" = {permissionId} AND (x."Deleted" = 0 OR x."Deleted" IS NULL));
                    """;
        }

        public static string BuildReprocessingBackfillSql(int permissionId)
        {
            return $"""
                    INSERT INTO "RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active",
                        "Locked", "CreatedDate", "CreatedUser", "Version", "Guid")
                    SELECT DISTINCT ON (p."RoleRegistryId") p."RoleRegistryId", {permissionId}, p."Active", p."Locked",
                        now() at time zone 'utc', 'Administrator', 1,
                        md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM "TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/' || {permissionId})::uuid
                    FROM "RoleRegistryPermission" p
                    JOIN "RoleRegistry" r ON r."Id" = p."RoleRegistryId"
                    WHERE p."PermissionSpecificationId" = {EditRulePermissionId}
                      AND (p."Deleted" = 0 OR p."Deleted" IS NULL)
                      AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" x
                                      WHERE x."RoleRegistryId" = p."RoleRegistryId"
                                        AND x."PermissionSpecificationId" = {permissionId}
                                        AND (x."Deleted" = 0 OR x."Deleted" IS NULL))
                    ORDER BY p."RoleRegistryId", p."Active" DESC NULLS LAST, p."Id";

                    INSERT INTO "RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active",
                        "CreatedDate", "CreatedUser", "Version", "Guid")
                    SELECT r."Id", {permissionId}, 1, now() at time zone 'utc', 'Administrator', 1,
                        md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM "TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/' || {permissionId})::uuid
                    FROM "RoleRegistry" r
                    WHERE r."Name" = 'Administrator' AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                      AND NOT EXISTS (SELECT 1 FROM "RoleRegistryPermission" x
                                      WHERE x."RoleRegistryId" = r."Id"
                                        AND x."PermissionSpecificationId" = {permissionId}
                                        AND (x."Deleted" = 0 OR x."Deleted" IS NULL));
                    """;
        }

        private static void Add(Migration migration, int id, string name)
        {
            migration.Insert.IntoTable("PermissionSpecification").Row(new { Id = id, Name = name });
            migration.Execute.Sql(BuildAdministratorGrantSql(id));
        }
    }
}