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
    [Migration(2026111720000000)]
    public class AddProcessHookFormGuid : Migration
    {
        public override void Up()
        {
            Alter.Table("ProcessHook").AddColumn("FormGuid").AsGuid().Nullable();

            Execute.Sql("COMMENT ON COLUMN public.\"ProcessHook\".\"FormGuid\" IS "
                        + "'The case workflow form this hook belongs to, by the form''s stable guid, which is the "
                        + "same across the form''s versions. When set the hook fires only for a submission of that "
                        + "form, starting one process for each submission; this is how a form runs a process. Null "
                        + "for an ordinary event hook.'");
        }

        public override void Down()
        {
        }
    }
}
