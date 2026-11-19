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

namespace Jube.Migrations.Branches.ProcessScenarioWalkFixes
{
    using FluentMigrator;

    [Migration(2026111900000001)]
    public class AddTaskDefinitionKeyToProcessTaskCompletion : Migration
    {
        public override void Up()
        {
            Alter.Table("ProcessTaskCompletion")
                .AddColumn("TaskDefinitionKey").AsString(255).Nullable();

            Execute.Sql("COMMENT ON COLUMN public.\"ProcessTaskCompletion\".\"TaskDefinitionKey\" IS " +
                        "'The id of the step in the process diagram that the person completed. A step that requires a different person refuses someone who completed any other step of the instance, but not someone who completed this same step on an earlier turn of a rework loop. Null on rows written before the column existed, which are treated as other steps.'");
        }

        public override void Down()
        {
        }
    }
}
