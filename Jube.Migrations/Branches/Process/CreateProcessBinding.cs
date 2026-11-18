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
    [Migration(2026111723000000)]
    public class CreateProcessBinding : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessBinding")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EntityKindId").AsInt16().NotNullable()
                .WithColumn("EntityGuid").AsGuid().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("ModeId").AsInt16().NotNullable()
                .WithColumn("VariableMappingJson").AsString(int.MaxValue).Nullable()
                .WithColumn("ReEntrant").AsBoolean().NotNullable()
                .WithColumn("Enabled").AsBoolean().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString(200).Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString(200).Nullable();

            Create.Index("UX_ProcessBinding_Entity").OnTable("ProcessBinding")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("EntityKindId").Ascending()
                .OnColumn("EntityGuid").Ascending().WithOptions().Unique();

            Alter.Table("ProcessHook").AddColumn("BindingId").AsInt32().Nullable();
            Delete.Column("FormGuid").FromTable("ProcessHook");

            Execute.Sql("COMMENT ON TABLE public.\"ProcessBinding\" IS "
                        + "'A process attached to one case workflow form, macro or status, set up on that entity and "
                        + "elective: nothing happens until a row exists and is enabled. Keyed by the entity''s stable "
                        + "guid, which is the same across its versions, so the versioned entity tables are untouched. "
                        + "Saving a binding maintains one managed hook that does the starting.'");

            Comment("EntityKindId", "1 case workflow form, 2 case workflow macro, 3 case workflow status.");
            Comment("EntityGuid", "The guid of the form, macro or status the process is attached to.");
            Comment("ModeId", "1 starts a process when the entity is used (form submitted, macro run, case moved "
                              + "into the status). 2 is reserved for asking a process to decide.");

            Execute.Sql("COMMENT ON COLUMN public.\"ProcessHook\".\"BindingId\" IS "
                        + "'Set when the hook is managed by a process binding on a form, macro or status; such a hook "
                        + "is changed only by changing the binding.'");
        }

        public override void Down()
        {
        }

        private void Comment(string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"ProcessBinding\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
