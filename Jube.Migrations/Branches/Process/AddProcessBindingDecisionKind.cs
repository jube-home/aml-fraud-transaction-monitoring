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
    [Migration(2026111725000000)]
    public class AddProcessBindingDecisionKind : Migration
    {
        public override void Up()
        {
            Alter.Table("ProcessBinding").AddColumn("DecisionKindId").AsInt16().NotNullable().WithDefaultValue(0);

            Execute.Sql("UPDATE public.\"ProcessBinding\" SET \"DecisionKindId\" = 1 WHERE \"EntityKindId\" = 4");

            Delete.Index("UX_ProcessBinding_Entity").OnTable("ProcessBinding");

            Create.Index("UX_ProcessBinding_Entity").OnTable("ProcessBinding")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("EntityKindId").Ascending()
                .OnColumn("EntityGuid").Ascending().OnColumn("DecisionKindId").Ascending().WithOptions().Unique();

            Execute.Sql("COMMENT ON COLUMN public.\"ProcessBinding\".\"DecisionKindId\" IS "
                        + "'0 for a process started when the entity is used. Otherwise the decision a process takes "
                        + "in place of the action: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 "
                        + "payment hold refusal, 6 form, 7 macro, as in CaseDecisionRequest.KindId. One binding per "
                        + "entity and decision.'");
        }

        public override void Down()
        {
        }
    }
}
