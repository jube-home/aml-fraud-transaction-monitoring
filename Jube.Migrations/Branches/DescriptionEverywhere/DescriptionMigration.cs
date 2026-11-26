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

namespace Jube.Migrations.Branches.DescriptionEverywhere
{
    using FluentMigrator;

    public abstract class DescriptionMigration : Migration
    {
        protected void AddDescription(string table, string subject, bool hasVersionTable)
        {
            Alter.Table(table).AddColumn("Description").AsString(500).Nullable();

            Execute.Sql(
                $"COMMENT ON COLUMN \"{table}\".\"Description\" IS 'Optional free text the user enters to describe what this {subject} is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.'");

            if (!hasVersionTable)
            {
                return;
            }

            Alter.Table(table + "Version").AddColumn("Description").AsString(500).Nullable();

            Execute.Sql(
                $"COMMENT ON COLUMN \"{table}Version\".\"Description\" IS 'The Description the {subject} carried at the moment this superseded version was copied out of the live row in {table}.'");
        }
    }
}
