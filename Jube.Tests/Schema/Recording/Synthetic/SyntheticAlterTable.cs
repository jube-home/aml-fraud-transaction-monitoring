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
    [Migration(9000000000002)]
    public sealed class SyntheticAlterTable : Migration
    {
        public override void Up()
        {
            Alter.Table("SyntheticParent").AddColumn("Extra").AsInt32().Nullable();
            Delete.Column("CreatedDate").FromTable("SyntheticParent");
            Rename.Column("Name").OnTable("SyntheticParent").To("Title");
            Rename.Table("SyntheticChild").To("SyntheticChildRenamed");
            Delete.Table("SyntheticChildRenamed");
        }

        public override void Down()
        {
        }
    }
}
