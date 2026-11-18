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
    [Migration(2026111727000000)]
    public class UpdateProcessActionBindingComments : Migration
    {
        public override void Up()
        {
            Comment("CaseDecisionRequest", "KindId", "What was asked for: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note.");
            Comment("ProcessBinding", "EntityKindId", "1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow, 5 case workflow action (the category a note is filed under).");
            Comment("ProcessBinding", "DecisionKindId", "0 for a process started when the entity is used. Otherwise the decision a process takes in place of the action: 1 close, 2 status move, 3 reopen, 4 payment hold release, 5 payment hold refusal, 6 form, 7 macro, 8 note, as in CaseDecisionRequest.KindId. One binding per entity and decision.");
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
