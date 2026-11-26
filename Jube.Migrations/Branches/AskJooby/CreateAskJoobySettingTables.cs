/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.
 *
 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using FluentMigrator;

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026111907000000)]
    public class CreateAskJoobySettingTables : Migration
    {
        public const int ReadSettingsId = 87;
        public const int WriteSettingsId = 88;

        public override void Up()
        {
            CreateSettingTable();
            CreateSettingVersionTable();
            AddRunSettingsStamp();
            AddPermissions();
        }

        public override void Down()
        {
        }

        private void CreateSettingTable()
        {
            Create.Table("AskJoobySetting")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().Nullable()
                .WithColumn("Key").AsString(100).NotNullable()
                .WithColumn("Value").AsString(2000).NotNullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(255).Nullable()
                .WithColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            Create.ForeignKey("FK_AskJoobySetting_TenantRegistryId_TenantRegistry_Id")
                .FromTable("AskJoobySetting").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            Execute.Sql("CREATE UNIQUE INDEX \"UX_AskJoobySetting_Tenant_Key\" ON public.\"AskJoobySetting\" "
                        + "((COALESCE(\"TenantRegistryId\", 0)), \"Key\") WHERE \"Deleted\" = 0");

            Create.Index("IX_AskJoobySetting_TenantRegistryId").OnTable("AskJoobySetting")
                .OnColumn("TenantRegistryId").Ascending();

            Comment("AskJoobySetting",
                "An override of one Ask Jooby setting, made in the application rather than in the environment. A row with a null TenantRegistryId overrides the setting for every tenant; a row with a tenant overrides it for that tenant only, and only where the setting allows a tenant to. The value a turn uses is the tenant row, else the global row, else an environment variable that was explicitly set, else the built in default. The meaning, range and default of each key are held in the code catalogue of settings, not in this table. Resetting a setting to its default logically deletes the row; nothing is removed physically.");

            Comment("AskJoobySetting", "TenantRegistryId",
                "The tenant the override applies to, or null when it applies to every tenant.");

            Comment("AskJoobySetting", "Key",
                "The name of the setting, the same as its environment variable, such as AskJoobyRootWallClockSeconds. A key the catalogue does not know is ignored.");

            Comment("AskJoobySetting", "Value",
                "The overriding value as invariant culture text: a whole number, a decimal with a full stop, or True or False. A value outside the range the catalogue allows is ignored and shown as invalid.");

            Comment("AskJoobySetting", "Version",
                "The number of the latest change made to this key for this tenant or globally, counting every set, reset and revert. It continues to increase after a reset, so the history of a key never repeats a number.");

            Comment("AskJoobySetting", "Deleted",
                "0 while the override is in force, 1 once it has been reset to the default. The application database role has no DELETE grant, so nothing in this table is ever removed physically.");

            Comment("AskJoobySetting", "DeletedDate", "When the override was reset, in UTC.");

            Comment("AskJoobySetting", "DeletedUser", "The user who reset the override.");
        }

        private void CreateSettingVersionTable()
        {
            Create.Table("AskJoobySettingVersion")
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
                .WithColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            Create.ForeignKey("FK_AskJoobySettingVersion_AskJoobySettingId_AskJoobySetting_Id")
                .FromTable("AskJoobySettingVersion").ForeignColumn("AskJoobySettingId")
                .ToTable("AskJoobySetting").PrimaryColumn("Id");

            Create.ForeignKey("FK_AskJoobySettingVersion_TenantRegistryId_TenantRegistry_Id")
                .FromTable("AskJoobySettingVersion").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            Execute.Sql("CREATE UNIQUE INDEX \"UX_AskJoobySettingVersion_Tenant_Key_Version\" ON public.\"AskJoobySettingVersion\" "
                        + "((COALESCE(\"TenantRegistryId\", 0)), \"Key\", \"Version\") WHERE \"Deleted\" = 0");

            Create.Index("IX_AskJoobySettingVersion_AskJoobySettingId_Version").OnTable("AskJoobySettingVersion")
                .OnColumn("AskJoobySettingId").Ascending()
                .OnColumn("Version").Descending();

            Comment("AskJoobySettingVersion",
                "The append only history of every change made to an Ask Jooby setting: one row per set, reset and revert, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored, so the history shows both the change and the reason for undoing it. The (tenant, key, version) triple is unique, which is what stops two administrators saving over each other silently.");

            Comment("AskJoobySettingVersion", "AskJoobySettingId",
                "The override row this change was made to. After a reset and a later new override these differ for the same key.");

            Comment("AskJoobySettingVersion", "TenantRegistryId",
                "The tenant the change applied to, or null when it applied to every tenant.");

            Comment("AskJoobySettingVersion", "Value",
                "The value the setting took with this change, null when the change was a reset to the default.");

            Comment("AskJoobySettingVersion", "ActionId",
                "1 set a new value, 2 reset to the default, 3 revert to the value of an earlier version.");

            Comment("AskJoobySettingVersion", "RevertedFromVersion",
                "For a revert, the version number whose value was restored. Null for any other action.");

            Comment("AskJoobySettingVersion", "ChangeNote",
                "The reason the administrator gave for the change, up to 500 characters. Optional.");

            Comment("AskJoobySettingVersion", "Deleted",
                "0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.");
        }

        private void AddRunSettingsStamp()
        {
            Alter.Table("AskJoobyRun").AddColumn("SettingsStamp").AsString(32).Nullable();

            Comment("AskJoobyRun", "SettingsStamp",
                "A short fingerprint of the effective Ask Jooby settings, and the highest override version among them, that the turn started with. Only the top level run of a turn carries one. Two turns with the same stamp ran under identical settings, so a change in how turns behave can be compared before and after a setting was edited. Null for turns from before this was recorded.");
        }

        private void AddPermissions()
        {
            var permissions = new[]
            {
                (ReadSettingsId, "Read Ask Jooby Settings"),
                (WriteSettingsId, "Write Ask Jooby Settings")
            };

            foreach (var (id, name) in permissions)
            {
                Insert.IntoTable("PermissionSpecification").Row(new { Id = id, Name = name });

                Execute.Sql($"""
                            INSERT INTO public."RoleRegistryPermission" ("RoleRegistryId", "PermissionSpecificationId", "Active", "CreatedDate", "CreatedUser", "Version", "Guid")
                            SELECT r."Id", {id}, 1, now() at time zone 'utc', 'Administrator', 1,
                                   md5('jube-seed:RoleRegistryPermission:' || coalesce((SELECT t."Name" FROM public."TenantRegistry" t WHERE t."Id" = r."TenantRegistryId"), '') || '/' || r."Name" || '/' || {id})::uuid
                            FROM public."RoleRegistry" r
                            WHERE r."Name" = 'Administrator' AND (r."Deleted" = 0 OR r."Deleted" IS NULL)
                              AND NOT EXISTS (SELECT 1 FROM public."RoleRegistryPermission" x WHERE x."RoleRegistryId" = r."Id"
                                  AND x."PermissionSpecificationId" = {id} AND (x."Deleted" = 0 OR x."Deleted" IS NULL));
                            """);
            }
        }

        private void Comment(string table, string text)
        {
            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{text.Replace("'", "''")}'");
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
