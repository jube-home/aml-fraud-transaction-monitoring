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
    [Migration(2026111713000000)]
    public class CreateProcessDefinitionTables : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessDefinition")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("Name").AsString(100).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable();

            Create.Index("UX_ProcessDefinition_Tenant_Kind_Key").OnTable("ProcessDefinition").WithOptions().Unique()
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("KindId").Ascending()
                .OnColumn("DefinitionKey").Ascending();

            Create.Table("ProcessDefinitionVersion")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("ProcessDefinitionId").AsInt32().NotNullable()
                .WithColumn("VersionNumber").AsInt32().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("Content").AsString(int.MaxValue).NotNullable()
                .WithColumn("ContentHash").AsString(64).NotNullable()
                .WithColumn("GuardVersion").AsInt32().NotNullable()
                .WithColumn("HistoryTimeToLiveDays").AsInt32().Nullable()
                .WithColumn("TopicsJson").AsString(int.MaxValue).Nullable()
                .WithColumn("CalledKeysJson").AsString(int.MaxValue).Nullable()
                .WithColumn("DecisionKeysJson").AsString(int.MaxValue).Nullable()
                .WithColumn("RunAsUser").AsString(255).Nullable()
                .WithColumn("RequiredPermissionsJson").AsString(int.MaxValue).Nullable()
                .WithColumn("SubmittedUser").AsString(255).Nullable()
                .WithColumn("SubmittedDate").AsDateTime().Nullable()
                .WithColumn("DecidedUser").AsString(255).Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionReason").AsString(1000).Nullable()
                .WithColumn("DeploymentId").AsString(100).Nullable()
                .WithColumn("EngineDefinitionId").AsString(255).Nullable()
                .WithColumn("DeployedDate").AsDateTime().Nullable()
                .WithColumn("RetiredDate").AsDateTime().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(255).Nullable();

            Create.ForeignKey("FK_ProcessDefinitionVersion_ProcessDefinitionId_ProcessDefinition_Id")
                .FromTable("ProcessDefinitionVersion").ForeignColumn("ProcessDefinitionId")
                .ToTable("ProcessDefinition").PrimaryColumn("Id");

            Create.Index("UX_ProcessDefinitionVersion_Definition_Number").OnTable("ProcessDefinitionVersion")
                .WithOptions().Unique()
                .OnColumn("ProcessDefinitionId").Ascending()
                .OnColumn("VersionNumber").Ascending();

            Create.Index().OnTable("ProcessDefinitionVersion").OnColumn("StatusId").Ascending();

            Comment("ProcessDefinition",
                "A BPMN process or DMN decision table a tenant has put in the catalogue, identified by its kind "
                + "and its process or decision id (DefinitionKey). The catalogue, not the process engine, is the "
                + "source of truth for definitions: the engine holds only what was deployed from here, and a "
                + "rebuilt engine is repopulated from the approved versions. One row per key; every edit is a new "
                + "ProcessDefinitionVersion.");

            Comment("ProcessDefinition", "KindId",
                "1 for a BPMN process, 2 for a DMN decision table.");

            Comment("ProcessDefinitionVersion",
                "One uploaded revision of a definition and where it stands in maker-checker approval. Only a version "
                + "that passed the deployment guard can be stored, and only an approved version is deployed to the "
                + "engine. Approval covers the authority too: RunAsUser is the service account the process's "
                + "service tasks act as, and RequiredPermissions are the permissions a user must hold to start it.");

            Comment("ProcessDefinitionVersion", "StatusId",
                "1 draft, 2 pending approval, 3 approved and deployed, 4 rejected, 5 deleted, 6 superseded by a "
                + "later approved version. A draft or rejected version can be replaced by uploading again; an "
                + "approved version is never edited.");

            Comment("ProcessDefinitionVersion", "ContentHash",
                "SHA-256 of Content as lower case hex. Approval and deployment re-inspect the stored bytes with "
                + "the guard and refuse to continue unless the hash is unchanged, so the bytes approved are the "
                + "bytes deployed.");

            Comment("ProcessDefinitionVersion", "GuardVersion",
                "The version of the deployment guard that accepted this document at upload. Approval re-runs the "
                + "current guard, so a document accepted by an older guard that the current one refuses cannot be "
                + "approved.");

            Comment("ProcessDefinitionVersion", "TopicsJson",
                "JSON array of the external task topics the document uses, as reported by the guard.");

            Comment("ProcessDefinitionVersion", "RunAsUser",
                "The Jube user the process's service tasks run as, fixed at submission and covered by approval. "
                + "Null for a decision table.");

            Comment("ProcessDefinitionVersion", "RequiredPermissionsJson",
                "JSON array of PermissionSpecification ids a user must hold all of to start the process or see its "
                + "instances, in the same way an agent definition lists the permissions it requires.");

            Comment("ProcessDefinitionVersion", "DeploymentId",
                "The engine's id for the deployment made when the version was approved. Null until deployed.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"COMMENT ON TABLE public.\"{table}\" IS '{quoted}'");
        }

        private void Comment(string table, string column, string text)
        {
            var quoted = text.Replace("'", "''");

            Execute.Sql($"""
                         DO $$
                         BEGIN
                           IF EXISTS (SELECT 1 FROM information_schema.columns
                                      WHERE table_schema = 'public' AND table_name = '{table}'
                                        AND column_name = '{column}') THEN
                             EXECUTE format('COMMENT ON COLUMN public."{table}"."{column}" IS %L', '{quoted}');
                           END IF;
                         END $$;
                         """);
        }
    }
}
