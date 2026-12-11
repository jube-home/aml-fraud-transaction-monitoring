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

namespace Jube.Test.Schema.Fold.Synthetic
{
    [Migration(9100000000003)]
    public sealed class SyntheticGuardThird : Migration
    {
        public override void Up()
        {
            if (!Schema.Table("AbsentTable").Exists())
            {
                Create.Table("CreatedBecauseAbsent").WithColumn("Id").AsInt32().NotNullable();
            }

            if (Schema.Table("GuardedTable").Column("Name").Exists())
            {
                Create.Table("CreatedBecauseColumnExists").WithColumn("Id").AsInt32().NotNullable();
            }

            if (Schema.Table("GuardedTable").Column("Nope").Exists())
            {
                Create.Table("NotCreatedColumnAbsent").WithColumn("Id").AsInt32().NotNullable();
            }

            if (Schema.Table("GuardedTable").Index("IX_GuardedTable_Name").Exists())
            {
                Create.Table("CreatedBecauseIndexExists").WithColumn("Id").AsInt32().NotNullable();
            }

            if (Schema.Table("GuardedTable").Constraint("PK_GuardedTable").Exists())
            {
                Create.Table("CreatedBecauseConstraintExists").WithColumn("Id").AsInt32().NotNullable();
            }
        }

        public override void Down()
        {
        }
    }
}
