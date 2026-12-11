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
    [Migration(9000000000001)]
    public sealed class SyntheticCreateTable : Migration
    {
        public override void Up()
        {
            Create.Table("SyntheticParent")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Name").AsString(64).NotNullable()
                .WithColumn("Active").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("CreatedDate").AsDateTime2().Nullable();

            Create.Table("SyntheticChild")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("SyntheticParentId").AsInt32().NotNullable();

            Create.ForeignKey().FromTable("SyntheticChild").ForeignColumn("SyntheticParentId")
                .ToTable("SyntheticParent").PrimaryColumn("Id");
        }

        public override void Down()
        {
        }
    }
}
