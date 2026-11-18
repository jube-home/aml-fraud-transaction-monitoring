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
    [Migration(2026111733000000)]
    public class CreateProcessOffer : Migration
    {
        public override void Up()
        {
            Create.Table("ProcessOffer")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EntityKindId").AsInt16().NotNullable()
                .WithColumn("EntityGuid").AsGuid().NotNullable()
                .WithColumn("DefinitionKey").AsString(64).NotNullable()
                .WithColumn("SortOrder").AsInt32().NotNullable()
                .WithColumn("CreatedUser").AsString(200).Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable();

            Create.Index("UX_ProcessOffer_Entity_DefinitionKey").OnTable("ProcessOffer")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("EntityKindId").Ascending()
                .OnColumn("EntityGuid").Ascending().OnColumn("DefinitionKey").Ascending().WithOptions().Unique();

            Alter.Table("ProcessInstance").AddColumn("StartedVia").AsString(50).Nullable();

            Execute.Sql("COMMENT ON TABLE public.\"ProcessOffer\" IS "
                        + "'A process offered to people working a case in one case workflow status, or in a case workflow "
                        + "as the default for every status that offers nothing of its own. The offered processes are the "
                        + "only ones that can be started by hand on a case in that status. Keyed by the stable guid of the "
                        + "status or workflow. When nothing is offered for a case, none can be started by hand unless the "
                        + "ProcessOfferAnyWhenNoneConfigured setting is True.'");

            Comment("ProcessOffer", "Guid", "The stable identifier of the offer.");
            Comment("ProcessOffer", "TenantRegistryId", "The tenant the offer belongs to.");
            Comment("ProcessOffer", "EntityKindId", "What the offer is attached to: 3 a case workflow status, 4 a case workflow (the default for statuses that offer nothing).");
            Comment("ProcessOffer", "EntityGuid", "The guid of the status or case workflow the process is offered on.");
            Comment("ProcessOffer", "DefinitionKey", "The key of the approved BPMN process offered, the same key a process definition carries.");
            Comment("ProcessOffer", "SortOrder", "The position of the process in the list shown to people, lowest first.");
            Comment("ProcessOffer", "CreatedUser", "The user who saved the list of offers this row belongs to.");
            Comment("ProcessOffer", "CreatedDate", "When the offer was saved.");
            Comment("ProcessInstance", "StartedVia", "How the instance was started by a person: ui, api or ask-jooby. Null for a start made by a hook, a binding or a demonstration seed.");
        }

        public override void Down()
        {
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
