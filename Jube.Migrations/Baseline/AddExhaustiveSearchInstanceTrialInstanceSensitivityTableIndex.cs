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

using Jube.Migrations.Announcements;
using FluentMigrator;

namespace Jube.Migrations.Baseline
{
    [Migration(20220504092900)]
    public class AddExhaustiveSearchInstanceTrialInstanceSensitivityTableIndex : AnnouncedMigration
    {
        public override void Up()
        {
            Create.Table("ExhaustiveSearchInstanceTrialInstanceSensitivity")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Sensitivity").AsFloat().Nullable()
                .WithColumn("ExhaustiveSearchInstanceVariableId").AsInt32()
                .WithColumn("ExhaustiveSearchInstanceTrialInstanceId").AsInt32().Nullable();

            Create.Index().OnTable("ExhaustiveSearchInstanceTrialInstanceSensitivity")
                .OnColumn("ExhaustiveSearchInstanceTrialInstanceId");
        }

        public override void Down()
        {
            Delete.Table("ExhaustiveSearchInstanceTrialInstanceSensitivity");
        }
    }
}