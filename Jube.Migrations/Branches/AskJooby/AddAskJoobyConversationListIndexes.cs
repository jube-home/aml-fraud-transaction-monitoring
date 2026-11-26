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

namespace Jube.Migrations.Branches.AskJooby
{
    [Migration(2026112313100000, TransactionBehavior.None)]
    public class AddAskJoobyConversationListIndexes : Migration
    {
        private static readonly string[] Statements =
        [
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyConversation_Owner_Activity" ON public."AskJoobyConversation" ("TenantRegistryId", lower("CreatedUser"), (COALESCE("UpdatedDate", "CreatedDate", TIMESTAMP 'epoch')) DESC, "Id" DESC) WHERE ("Deleted" = 0 OR "Deleted" IS NULL) AND ("OriginId" IS NULL OR "OriginId" = 1)""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyConversation_Tenant_Id" ON public."AskJoobyConversation" ("TenantRegistryId", "Id" DESC)"""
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
