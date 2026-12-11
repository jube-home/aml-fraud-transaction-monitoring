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

namespace Jube.Test.Schema.Recording.Synthetic
{
    [Migration(9000000000003)]
    public sealed class SyntheticIndexes : Migration
    {
        public override void Up()
        {
            Create.Index("IX_SyntheticParent_Title").OnTable("SyntheticParent").OnColumn("Title").Ascending();

            Create.Index("UX_SyntheticParent_Title").OnTable("SyntheticParent").OnColumn("Title").Ascending()
                .WithOptions().Unique();

            Execute.Sql(
                "CREATE UNIQUE INDEX IF NOT EXISTS \"UX_SyntheticParent_Partial\" ON \"SyntheticParent\" (\"Title\") WHERE \"Active\" = 1;");

            Execute.Sql(
                "CREATE INDEX IF NOT EXISTS \"IX_SyntheticParent_Expression\" ON \"SyntheticParent\" (lower(\"Title\"));");
        }

        public override void Down()
        {
        }
    }
}
