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

namespace Jube.Migrations.Branches.ActivationRuleProcess
{
    using FluentMigrator;

    [Migration(2026112201200000)]
    public class AddQueueBalanceProcess : Migration
    {
        public override void Up()
        {
            Alter.Table("EntityAnalysisAsynchronousQueueBalance")
                .AddColumn("Process").AsInt32().Nullable();

            Execute.Sql("""
                        COMMENT ON COLUMN public."EntityAnalysisAsynchronousQueueBalance"."Process" IS 'The number of process starts waiting in the engine queue when the interval was written, raised by an activation rule that starts a process.';
                        """);
        }

        public override void Down()
        {
        }
    }
}
