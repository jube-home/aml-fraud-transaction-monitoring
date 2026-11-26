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

namespace Jube.Migrations.Branches.Observability
{
    [Migration(2026112222000000, TransactionBehavior.None)]
    public class AddRetentionLookupIndexes : Migration
    {
        private static readonly string[] Statements =
        [
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_ClosedDate_Closed" ON public."Case" ("ClosedDate") WHERE "ClosedStatusId" = 3""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_Case_LegalHold" ON public."Case" ("Id") WHERE "LegalHold" = 1""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseNote_AskJoobyConversationId" ON public."CaseNote" ("AskJoobyConversationId") WHERE "AskJoobyConversationId" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseAgentRun_AskJoobyConversationId" ON public."CaseAgentRun" ("AskJoobyConversationId") WHERE "AskJoobyConversationId" IS NOT NULL"""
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
