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

using FluentMigrator;

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026112200000000)]
    public class CreateAskJoobyPromptAdditionTables : Migration
    {
        public override void Up()
        {
            CreateAdditionTable();
            CreateAdditionVersionTable();
            CopyErrata();
            AddRunHash();
            AddNarrativeHash();
        }

        public override void Down()
        {
        }

        private void CreateAdditionTable()
        {
            Create.Table("AskJoobyPromptAddition")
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
                .WithColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            Create.ForeignKey("FK_AskJoobyPromptAddition_TenantRegistryId_TenantRegistry_Id")
                .FromTable("AskJoobyPromptAddition").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            Create.Index("UX_AskJoobyPromptAddition_Guid").OnTable("AskJoobyPromptAddition")
                .OnColumn("Guid").Ascending().WithOptions().Unique();

            Create.Index("IX_AskJoobyPromptAddition_TenantRegistryId_Scope").OnTable("AskJoobyPromptAddition")
                .OnColumn("TenantRegistryId").Ascending()
                .OnColumn("Scope").Ascending();

            Comment("AskJoobyPromptAddition",
                "A piece of standing guidance a tenant has added to what Ask Jooby is told, in the tenant's own words. It is appended to a prompt and never replaces or relaxes anything the platform fixes in code: the scope and write safety rules, the guard, the validator and the shape of its verdict, routing, and the JSON a triage must return. Each row is scoped to every agent, to one agent, to the case narrative or to case triage, and is rendered in Id order. Retiring or deleting a row logically deletes nothing physically; a retired row is simply not rendered, and every save is kept in AskJoobyPromptAdditionVersion. A short hash of the rows in force is recorded on every run so a change in behaviour can be traced to a change in guidance.");

            Comment("AskJoobyPromptAddition", "Guid",
                "The stable external identifier of the addition, used by the application and by Ask Jooby tools instead of the Id.");

            Comment("AskJoobyPromptAddition", "TenantRegistryId",
                "The tenant whose agents are given this addition. An addition never applies to another tenant.");

            Comment("AskJoobyPromptAddition", "Scope",
                "Where the addition is rendered: All for every agent, the system name of one agent such as case-analyst for that agent only, Narrative for the case narrative the platform writes, or Triage for the case triage recommendation. A scope the platform does not know is refused when saving.");

            Comment("AskJoobyPromptAddition", "Body",
                "The guidance itself, written as plain prompt text addressed to the model, up to 2000 characters. It is screened for prompt injection and secrets when saved.");

            Comment("AskJoobyPromptAddition", "Description",
                "Optional free text the user enters to describe what this addition is for and why it was added, up to 500 characters. Shown to administrators and never sent to the model. NULL when the user has not entered one.");

            Comment("AskJoobyPromptAddition", "Active",
                "True while the addition is rendered into prompts; false once it has been retired but is kept for the record.");

            Comment("AskJoobyPromptAddition", "Version",
                "The number of the latest change made to this addition, counting every save, retirement and revert.");

            Comment("AskJoobyPromptAddition", "Deleted",
                "0 while the addition exists, 1 once an administrator has deleted it. The application database role has no DELETE grant, so nothing in this table is ever removed physically.");

            Comment("AskJoobyPromptAddition", "DeletedDate", "When the addition was deleted, in UTC.");

            Comment("AskJoobyPromptAddition", "DeletedUser", "The user who deleted the addition.");
        }

        private void CreateAdditionVersionTable()
        {
            Create.Table("AskJoobyPromptAdditionVersion")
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
                .WithColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString(255).Nullable();

            Create.ForeignKey("FK_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_AskJoobyPromptAddition_Id")
                .FromTable("AskJoobyPromptAdditionVersion").ForeignColumn("AskJoobyPromptAdditionId")
                .ToTable("AskJoobyPromptAddition").PrimaryColumn("Id");

            Create.ForeignKey("FK_AskJoobyPromptAdditionVersion_TenantRegistryId_TenantRegistry_Id")
                .FromTable("AskJoobyPromptAdditionVersion").ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            Create.Index("UX_AskJoobyPromptAdditionVersion_Guid_Version").OnTable("AskJoobyPromptAdditionVersion")
                .OnColumn("Guid").Ascending()
                .OnColumn("Version").Ascending().WithOptions().Unique();

            Create.Index("IX_AskJoobyPromptAdditionVersion_AskJoobyPromptAdditionId_Version")
                .OnTable("AskJoobyPromptAdditionVersion")
                .OnColumn("AskJoobyPromptAdditionId").Ascending()
                .OnColumn("Version").Descending();

            Comment("AskJoobyPromptAdditionVersion",
                "The append only history of every change made to a prompt addition: one row per save, retirement, deletion and revert, holding the whole addition as it stood after the change, with who made it, when, and the optional note they gave. A revert writes a new row that points at the version it restored. The (addition, version) pair is unique, which is what stops two administrators saving over each other silently.");

            Comment("AskJoobyPromptAdditionVersion", "AskJoobyPromptAdditionId",
                "The live addition row this change was made to.");

            Comment("AskJoobyPromptAdditionVersion", "Guid",
                "The identifier of the addition, repeated here so the history of one addition can be read without the live row.");

            Comment("AskJoobyPromptAdditionVersion", "Body",
                "The guidance as it stood after this change.");

            Comment("AskJoobyPromptAdditionVersion", "Description",
                "The Description the addition carried after this change.");

            Comment("AskJoobyPromptAdditionVersion", "Active",
                "Whether the addition was in force after this change.");

            Comment("AskJoobyPromptAdditionVersion", "ActionId",
                "1 save of a new or changed addition, 2 retirement or deletion, 3 revert to the content of an earlier version.");

            Comment("AskJoobyPromptAdditionVersion", "RevertedFromVersion",
                "For a revert, the version number whose content was restored. Null for any other action.");

            Comment("AskJoobyPromptAdditionVersion", "ChangeNote",
                "The reason the administrator gave for the change, up to 500 characters. Optional.");

            Comment("AskJoobyPromptAdditionVersion", "Deleted",
                "0 always for a history row. The column exists for conformity with the rest of the schema; history is never deleted.");
        }

        private void CopyErrata()
        {
            Execute.Sql(@"
                INSERT INTO ""AskJoobyPromptAddition""
                    (""Guid"", ""TenantRegistryId"", ""Scope"", ""Body"", ""Description"", ""Active"", ""Version"",
                     ""CreatedDate"", ""CreatedUser"", ""UpdatedDate"", ""UpdatedUser"", ""Deleted"")
                SELECT md5('jube-seed:AskJoobyPromptAddition:' || e.""Id"")::uuid, (SELECT MIN(""Id"") FROM ""TenantRegistry""),
                       COALESCE(NULLIF(e.""Affects"", ''), 'All'), LEFT(e.""Body"", 2000),
                       'Carried over from the instance wide errata.', e.""Active"", 1,
                       COALESCE(e.""CreatedDate"", now() AT TIME ZONE 'utc'), COALESCE(e.""CreatedUser"", 'Administrator'),
                       COALESCE(e.""CreatedDate"", now() AT TIME ZONE 'utc'), COALESCE(e.""CreatedUser"", 'Administrator'), 0
                FROM ""AskJoobyErrata"" e
                WHERE EXISTS (SELECT 1 FROM ""TenantRegistry"")
                ORDER BY e.""Id"";");

            Execute.Sql(@"
                INSERT INTO ""AskJoobyPromptAdditionVersion""
                    (""AskJoobyPromptAdditionId"", ""Guid"", ""TenantRegistryId"", ""Scope"", ""Body"", ""Description"",
                     ""Active"", ""Version"", ""ActionId"", ""ChangeNote"", ""CreatedDate"", ""CreatedUser"", ""Deleted"")
                SELECT a.""Id"", a.""Guid"", a.""TenantRegistryId"", a.""Scope"", a.""Body"", a.""Description"",
                       a.""Active"", 1, 1, 'Carried over from the instance wide errata.', a.""CreatedDate"",
                       a.""CreatedUser"", 0
                FROM ""AskJoobyPromptAddition"" a;");

            Comment("AskJoobyErrata",
                "Superseded by AskJoobyPromptAddition, which is per tenant, versioned and edited in the application. The rows here were copied into the first tenant when that table was created. Nothing reads this table any more and it is kept for one release so the record of what the instance was told survives.");
        }

        private void AddRunHash()
        {
            Alter.Table("AskJoobyRun").AddColumn("PromptAdditionsHash").AsString(16).Nullable();

            Comment("AskJoobyRun", "PromptAdditionsHash",
                "A short fingerprint of the prompt additions of the tenant that were in force when the turn started, so a change in behaviour can be traced to a change in guidance. Only the top level run of a turn carries one. Null when the tenant had no active additions, and for turns from before this was recorded.");
        }

        private void AddNarrativeHash()
        {
            Alter.Table("CaseNote").AddColumn("PromptAdditionsHash").AsString(16).Nullable();

            Comment("CaseNote", "PromptAdditionsHash",
                "For a case narrative written by Ask Jooby, the short fingerprint of the Narrative scoped prompt additions that were appended to its prompt. Null when there were none, and for every note that is not a generated narrative.");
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
