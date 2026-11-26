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
    [Migration(2026112218000000, TransactionBehavior.None)]
    public class AddPurgeDateIndexes : Migration
    {
        private static readonly string[] Statements =
        [
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CachePayloadRemovalBatch_CreatedDate" ON public."CachePayloadRemovalBatch" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CachePayloadLatestRemovalBatch_CreatedDate" ON public."CachePayloadLatestRemovalBatch" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CacheTtlCounterEntryRemovalBatch_CreatedDate" ON public."CacheTtlCounterEntryRemovalBatch" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_HashCacheAssemblyInstanceJournal_CreatedDate" ON public."HashCacheAssemblyInstanceJournal" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_LocalCacheInstanceKey_CreatedDate" ON public."LocalCacheInstanceKey" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_LocalCacheInstanceLru_CreatedDate" ON public."LocalCacheInstanceLru" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_VisualisationRegistryDatasourceExecutionLog_CreatedDate" ON public."VisualisationRegistryDatasourceExecutionLog" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelSampleExecutionLog_CreatedDate" ON public."EntityAnalysisModelSampleExecutionLog" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelSynchronisationError_CreatedDate" ON public."EntityAnalysisModelSynchronisationError" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessOutbox_CreatedDate" ON public."ProcessOutbox" ("CreatedDate") WHERE "StatusId" = 3""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessEmission_CreatedDate" ON public."ProcessEmission" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_ProcessDecisionLog_CreatedDate" ON public."ProcessDecisionLog" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseEvent_CreatedDate" ON public."CaseEvent" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseStatusTransition_ExitedDate" ON public."CaseStatusTransition" ("ExitedDate") WHERE "ExitedDate" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseChecklistEvent_CreatedDate" ON public."CaseChecklistEvent" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseServiceLevelBreach_BreachedDate" ON public."CaseServiceLevelBreach" ("BreachedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_UserInTenantSwitchLog_SwitchedDate" ON public."UserInTenantSwitchLog" ("SwitchedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_UserNotification_CreatedDate" ON public."UserNotification" ("CreatedDate") WHERE "ResolvedDate" IS NOT NULL OR "DismissedDate" IS NOT NULL""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyRun_CreatedDate" ON public."AskJoobyRun" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyRouting_CreatedDate" ON public."AskJoobyRouting" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyAgentGuardRejection_CreatedDate" ON public."AskJoobyAgentGuardRejection" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_AskJoobyMessage_CreatedDate" ON public."AskJoobyMessage" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelActivationRuleCounterHistory_CreatedDate" ON public."EntityAnalysisModelActivationRuleCounterHistory" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_EntityAnalysisModelEngineSnapshot_CreatedDate" ON public."EntityAnalysisModelEngineSnapshot" ("CreatedDate")""",
            """CREATE INDEX CONCURRENTLY IF NOT EXISTS "IX_CaseKeyJournalTagJob_FinishedDate" ON public."CaseKeyJournalTagJob" ("FinishedDate")""",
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
