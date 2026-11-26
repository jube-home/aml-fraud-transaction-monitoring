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

namespace Jube.Migrations.Branches.VueVapor
{
    [Migration(2026112411180000, TransactionBehavior.None)]
    public class AddRetentionIndexesForBranchTables : Migration
    {
        private static readonly string[] Statements =
        [
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessInstance_EndedDate_Ended" ON public."ProcessInstance" ("EndedDate") WHERE "EndedDate" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessStepLedger_FinishedDate" ON public."ProcessStepLedger" ("FinishedDate") WHERE "FinishedDate" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessTaskEmail_CreatedDate" ON public."ProcessTaskEmail" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessTaskCompletion_AcknowledgedDate" ON public."ProcessTaskCompletion" ("AcknowledgedDate") WHERE "AcknowledgedDate" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_SanctionRescreenRun_StartDate" ON public."SanctionRescreenRun" ("StartDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_SanctionRescreenHit_CreatedDate" ON public."SanctionRescreenHit" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ModelDriftObservation_ObservedDate" ON public."ModelDriftObservation" ("ObservedDate")"""
        ];

        public override void Up()
        {
            foreach (var statement in Statements)
            {
                Execute.Sql(statement);
            }
        }

        public override void Down()
        {
        }
    }
}
