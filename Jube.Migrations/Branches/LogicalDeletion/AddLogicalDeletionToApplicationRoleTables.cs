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

namespace Jube.Migrations.Branches.LogicalDeletion
{
    [Migration(2026111903000000)]
    public class AddLogicalDeletionToApplicationRoleTables : Migration
    {
        private static readonly string[] Tables =
        [
            "EntityApproval", "ArchiveKey", "CaseLink", "CaseSearchFilter", "CaseSimilarityComponent", "GraphNodeTag",
            "AdvancedAnalyticsCache", "VisualisationRegistryDatasourceSeries", "EntityAnalysisModelEngineSnapshot",
            "EntityAnalysisModelSynchronisationNodeStatusEntry"
        ];

        public override void Up()
        {
            foreach (var table in Tables)
            {
                Alter.Table(table)
                    .AddColumn("Deleted").AsByte().NotNullable().WithDefaultValue(0)
                    .AddColumn("DeletedDate").AsDateTime().Nullable()
                    .AddColumn("DeletedUser").AsString(255).Nullable();

                Comment(table, "Deleted", "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.");
                Comment(table, "DeletedDate", "When the row was logically deleted, in UTC.");
                Comment(table, "DeletedUser", "The user who logically deleted the row, or the user or process that swept it.");
            }

            Alter.Table("EntityApproval").AddColumn("ImportId").AsInt32().Nullable();

            Comment("EntityApproval", "ImportId", "The Preservation import that logically deleted the approval as the first step of replacing the tenant's approval history, or that created it, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");

            ReplaceIndex("EntityApproval", "IX_EntityApproval_Entity", true,
                "\"EntityApprovalKindId\", \"EntityId\", \"EntityVersion\", \"CreatedUser\"");

            ReplaceIndex("CaseLink", "IX_CaseLink_Pair", true, "\"CaseIdLow\", \"CaseIdHigh\"");

            ReplaceIndex("CaseSearchFilter", "IX_CaseSearchFilter_Owner_Workflow_Name", true,
                "\"CreatedUser\", \"CaseWorkflowId\", lower(\"Name\"::text)");

            ReplaceIndex("CaseSimilarityComponent", "IX_CaseSimilarityComponent_Lookup", false,
                "\"CaseWorkflowGuid\", \"KindId\", \"Component\") INCLUDE (\"CaseId\"");

            ReplaceIndex("GraphNodeTag", "IX_GraphNodeTag_Tenant_Tag", false,
                "\"TenantRegistryId\", \"Tag\", \"Distance\"");

            ReplaceIndex("AdvancedAnalyticsCache", "IX_AdvancedAnalyticsCache_ExpiryDate", false, "\"ExpiryDate\"");
        }

        public override void Down()
        {
        }

        private void ReplaceIndex(string table, string index, bool unique, string columns)
        {
            Execute.Sql($"DROP INDEX IF EXISTS public.\"{index}\"");

            Execute.Sql(
                $"CREATE {(unique ? "UNIQUE " : string.Empty)}INDEX \"{index}\" ON public.\"{table}\" ({columns}) WHERE \"Deleted\" = 0");
        }

        private void Comment(string table, string column, string text)
        {
            Execute.Sql($"COMMENT ON COLUMN public.\"{table}\".\"{column}\" IS '{text.Replace("'", "''")}'");
        }
    }
}
