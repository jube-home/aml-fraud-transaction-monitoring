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
    [Migration(2026111724000000)]
    public class UpdateProcessBindingComments : Migration
    {
        public override void Up()
        {
            Execute.Sql("COMMENT ON TABLE public.\"ProcessBinding\" IS "
                        + "'A process attached to one case workflow form, macro or status, or a process that decides "
                        + "closing the cases of a case workflow, set up on that entity and elective: nothing happens "
                        + "until a row exists and is enabled. Keyed by the entity''s stable guid, which is the same "
                        + "across its versions, so the versioned entity tables are untouched. A form, macro or status "
                        + "binding maintains one managed hook that does the starting; a case workflow binding has no "
                        + "hook and is consulted when a case is closed.'");

            Comment("EntityKindId", "1 case workflow form, 2 case workflow macro, 3 case workflow status, 4 case workflow (closing its cases is decided by the process).");
            Comment("EntityGuid", "The guid of the form, macro, status or case workflow the process is attached to.");
            Comment("ModeId", "1 starts a process when the entity is used (form submitted, macro run, case moved "
                              + "into the status). 2 asks a process to decide: closing a case of the workflow becomes a "
                              + "decision request that the process applies or rejects.");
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
