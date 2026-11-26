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
using Jube.Data.Seeding;

namespace Jube.Migrations.Branches.SeedGuarding
{
    [Migration(20263107765001)]
    public class EnsureExampleModel : Migration
    {
        public override void Up()
        {
            Execute.Sql(SeedAnchors.Sql);
            Execute.Sql(ExampleModelDefinition.Sql);
            Execute.Sql("SELECT pg_temp.seed_bring_in();");
            Execute.Sql(SeedAnchors.Done(nameof(EnsureExampleModel)));
        }

        public override void Down()
        {
        }
    }
}
