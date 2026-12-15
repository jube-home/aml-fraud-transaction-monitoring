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

namespace Jube.Migrations.Branches.VueVapor.Helpers
{
    using FluentMigrator;

    public static class CaseChecklistSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseChecklistEvent(migration);
            CreateCaseChecklistItem(migration);
            CreateCaseChecklistOverride(migration);
            CreateCaseWorkflowChecklist(migration);
            CreateCaseWorkflowChecklistItem(migration);
            CreateCaseWorkflowChecklistItemVersion(migration);
            CreateCaseWorkflowChecklistVersion(migration);
        }

        private static void CreateCaseChecklistEvent(Migration migration)
        {
            migration.Create.Table("CaseChecklistEvent")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseChecklistItemId").AsInt64().Nullable()
                .WithColumn("CaseWorkflowChecklistItemGuid").AsGuid().Nullable()
                .WithColumn("ActionId").AsInt16().NotNullable()
                .WithColumn("Actor").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("Detail").AsString().Nullable()
                .WithColumn("CaseEventId").AsInt32().Nullable();

            migration.Create.Index("IX_CaseChecklistEvent_CaseId_CreatedDate").OnTable("CaseChecklistEvent")
                .OnColumn("CaseId").Ascending().OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_CaseChecklistEvent_CreatedDate").OnTable("CaseChecklistEvent")
                .OnColumn("CreatedDate").Ascending();

            SchemaComment.OnTable(migration, "CaseChecklistEvent",
                "Append-only audit of everything that happens to the checklist items of a case: shown, hidden, ticked, unticked, failed validation, the gate blocking or being overridden or bypassed, and SLA breach. A row is never deleted and is never changed after it is written, apart from CaseEventId being set once when the matching timeline row has been written. Shown and hidden rows are also written to the case timeline as CaseEvent rows, linked by CaseEventId.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "CaseId",
                "The case the action happened on. Joins Case on Id.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "CaseChecklistItemId",
                "The CaseChecklistItem the action was on. Blank for actions that are about the case as a whole, such as the gate blocking a move.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "CaseWorkflowChecklistItemGuid",
                "The definition of the item the action was on, when there is one.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "ActionId",
                "What happened: 1 Shown, 2 Hidden, 3 Checked, 4 Unchecked, 5 ValidationFailed, 6 GateBlocked, 7 GateOverridden, 8 GateBypassed, 9 SlaBreached.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "Actor",
                "Who did it: a user name, or System, Case creation, Case escalation or AskJooby when no person did.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "CreatedDate", "UTC. When the action happened.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "Detail",
                "Why or how: the outcome of the show or validate SQL, the reason a supervisor gave for an override, or the items that were still open when the gate acted.");
            SchemaComment.OnColumn(migration, "CaseChecklistEvent", "CaseEventId",
                "The CaseEvent row written to the case timeline for this action, when there is one. Joins CaseEvent on Id.");
        }

        private static void CreateCaseChecklistItem(Migration migration)
        {
            migration.Create.Table("CaseChecklistItem")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseWorkflowChecklistItemGuid").AsGuid().NotNullable()
                .WithColumn("CaseWorkflowChecklistGuid").AsGuid().NotNullable()
                .WithColumn("CaseWorkflowStatusGuid").AsGuid().NotNullable()
                .WithColumn("ChecklistName").AsString().Nullable()
                .WithColumn("ItemName").AsString().Nullable()
                .WithColumn("Priority").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("FirstShownDate").AsDateTime().NotNullable()
                .WithColumn("ShownDate").AsDateTime().NotNullable()
                .WithColumn("DueDate").AsDateTime().Nullable()
                .WithColumn("CompletedDate").AsDateTime().Nullable()
                .WithColumn("CompletedUser").AsString().Nullable()
                .WithColumn("LastEvaluatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("SlaBreachedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseChecklistItem_CaseId_Status_Shown" ON "CaseChecklistItem" ("CaseId", "CaseWorkflowStatusGuid") WHERE "StateId" = 1""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseChecklistItem_OpenSlaDue" ON "CaseChecklistItem" ("DueDate", "Id") WHERE "StateId" = 1 AND "SlaBreachedDate" IS NULL AND "DueDate" IS NOT NULL""");

            migration.Create.Index("UX_CaseChecklistItem_CaseId_CaseWorkflowChecklistItemGuid")
                .OnTable("CaseChecklistItem")
                .OnColumn("CaseId").Ascending().OnColumn("CaseWorkflowChecklistItemGuid").Ascending().WithOptions()
                .Unique();

            SchemaComment.OnTable(migration, "CaseChecklistItem",
                "One checklist item as it stands on one case. A row is created only when the item is first shown on the case, from a CaseWorkflowChecklistItem of the checklists carried by the status the case is in, and is never deleted: an item whose show condition later fails is marked hidden, and a ticked item stays ticked. Names and Priority are copied from the definition when the item is first shown so that the case keeps its history if the definition is edited.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "CaseId",
                "The case the item is on. Joins Case on Id.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "CaseWorkflowChecklistItemGuid",
                "The definition the item came from. Joins CaseWorkflowChecklistItem on Guid. A case holds at most one row per definition.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "CaseWorkflowChecklistGuid",
                "The checklist the definition belonged to when the item was first shown. Joins CaseWorkflowChecklist on Guid.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "CaseWorkflowStatusGuid",
                "The status the case was in when the item was first shown. Only the items of the status the case is currently in count towards leaving it; rows of earlier statuses are kept as history.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "ChecklistName",
                "The name of the checklist when the item was first shown.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "ItemName",
                "The name of the item when it was first shown.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "Priority",
                "The Priority of the item when it was first shown; a lower number is listed first.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "StateId",
                "Where the item stands on the case: 1 Shown, the item is required and not yet ticked; 2 Hidden, the item is not required because its show condition is false or its definition is no longer in force; 3 Done, the item has been ticked and stays visible and ticked even if its show condition later fails.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "FirstShownDate",
                "UTC. When the item was first shown on the case. The SLA clock starts here and is not restarted if the item is hidden and shown again.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "ShownDate",
                "UTC. When the item was most recently shown on the case.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "DueDate",
                "UTC. FirstShownDate plus the SlaMinutes of the definition, fixed when the item is first shown. Blank when the item has no SLA. An item that is not Done after this time has breached its SLA; one that is Done after it was completed late.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "CompletedDate",
                "UTC. When the item was ticked, blank unless StateId is 3.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "CompletedUser",
                "Who ticked the item, blank unless StateId is 3.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "LastEvaluatedDate",
                "UTC. When the show condition of the item was last evaluated for the case.");
            SchemaComment.OnColumn(migration, "CaseChecklistItem", "SlaBreachedDate",
                "The UTC time at which the SLA breach of the item was first recorded, either by a reconcile, by the engine sweep or when the item was ticked after its DueDate. It is set once and never cleared, so the breach is recorded on the case timeline exactly once. Null means no breach has been recorded.");
        }

        private static void CreateCaseChecklistOverride(Migration migration)
        {
            migration.Create.Table("CaseChecklistOverride")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseWorkflowStatusGuid").AsGuid().NotNullable()
                .WithColumn("Reason").AsString().NotNullable()
                .WithColumn("OpenItemsJson").AsString().Nullable()
                .WithColumn("GrantedUser").AsString().NotNullable()
                .WithColumn("GrantedDate").AsDateTime().NotNullable()
                .WithColumn("ConsumedDate").AsDateTime().Nullable()
                .WithColumn("ConsumedUser").AsString().Nullable();

            migration.Create.Index("IX_CaseChecklistOverride_CaseId").OnTable("CaseChecklistOverride")
                .OnColumn("CaseId").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_CaseChecklistOverride_OpenGrant" ON "CaseChecklistOverride" ("CaseId", "CaseWorkflowStatusGuid") WHERE "ConsumedDate" IS NULL""");

            SchemaComment.OnTable(migration, "CaseChecklistOverride",
                "A supervisor's recorded grant that lets the holder of a case leave its current status, or close it, while checklist items that are shown are still not ticked. The grant is consumed by the move that uses it. Joins Case by CaseId. A grant is valid only while the case is still in CaseWorkflowStatusGuid; once the case has left that status the grant is dead and is never consumed. The override does not tick any item. The case holder can never grant one, and the user who granted it can never be the user who consumes it.");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "CaseId",
                "The case the grant is for, matching Case.Id.");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "CaseWorkflowStatusGuid",
                "The status the case was in when the grant was made; the grant is valid only while the case remains in it.");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "Reason",
                "The mandatory reason the supervisor gave for overriding the gate.");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "OpenItemsJson",
                "JSON array of the items, with CaseChecklistItem Id and name, that were shown and not ticked when the grant was made.");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "GrantedUser",
                "The supervisor who granted the override; needs permission 71 and must not be the holder of the case.");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "GrantedDate",
                "When the supervisor granted the override (UTC).");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "ConsumedDate",
                "When the move that used the grant took place; null while the grant is still open. At most one grant per case and status is open at a time.");
            SchemaComment.OnColumn(migration, "CaseChecklistOverride", "ConsumedUser",
                "The user whose status move or close consumed the grant; never the user who granted it.");
        }

        private static void CreateCaseWorkflowChecklist(Migration migration)
        {
            migration.Create.Table("CaseWorkflowChecklist")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CaseWorkflowStatusGuid").AsGuid().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Priority").AsInt32().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_CaseWorkflowChecklist_CaseWorkflowStatusGuid_Deleted")
                .OnTable("CaseWorkflowChecklist")
                .OnColumn("CaseWorkflowStatusGuid").Ascending().OnColumn("Deleted").Ascending();

            migration.Create.Index("IX_CaseWorkflowChecklist_Guid").OnTable("CaseWorkflowChecklist").OnColumn("Guid")
                .Ascending();

            SchemaComment.OnTable(migration, "CaseWorkflowChecklist",
                "A named checklist carried by one CaseWorkflowStatus; different statuses carry different checklists. Every item that is shown on a case in that status must be ticked before the case can leave the status or be closed. Joins CaseWorkflowStatus by CaseWorkflowStatusGuid on Guid rather than on Id so that a configuration export carries the checklist with the status.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklist", "CaseWorkflowStatusGuid",
                "Guid of the Case Workflow Status that carries the checklist.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklist", "Priority",
                "Ordering of the checklist among the checklists of its status; a lower number is listed first, as for CaseWorkflowStatus. Ties are broken by Name.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklist", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklist", "Description",
                "Optional free text the user enters to describe what this Case Workflow Checklist is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void CreateCaseWorkflowChecklistItem(Migration migration)
        {
            migration.Create.Table("CaseWorkflowChecklistItem")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CaseWorkflowChecklistGuid").AsGuid().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Priority").AsInt32().Nullable()
                .WithColumn("ShowSql").AsString().Nullable()
                .WithColumn("ValidateSql").AsString().Nullable()
                .WithColumn("ValidateMessage").AsString().Nullable()
                .WithColumn("SlaMinutes").AsInt32().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("EnableShow").AsInt16().Nullable()
                .WithColumn("EnableValidation").AsInt16().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("SlaInterval").AsString().Nullable()
                .WithColumn("SlaValue").AsInt32().Nullable();

            migration.Create.Index("IX_CaseWorkflowChecklistItem_CaseWorkflowChecklistGuid_Deleted")
                .OnTable("CaseWorkflowChecklistItem")
                .OnColumn("CaseWorkflowChecklistGuid").Ascending().OnColumn("Deleted").Ascending();

            migration.Create.Index("IX_CaseWorkflowChecklistItem_Guid").OnTable("CaseWorkflowChecklistItem")
                .OnColumn("Guid").Ascending();

            SchemaComment.OnTable(migration, "CaseWorkflowChecklistItem",
                "One item of a CaseWorkflowChecklist. ShowSql, ValidateSql and SlaMinutes are each optional. Joins CaseWorkflowChecklist by CaseWorkflowChecklistGuid on Guid.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "CaseWorkflowChecklistGuid",
                "Guid of the checklist that carries the item.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "Priority",
                "Ordering of the item within its checklist; a lower number is listed first. Ties are broken by Name.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "ShowSql",
                "A single SELECT that returns one boolean; the item is shown on the case only while it is true. It applies only while EnableShow is 1 and is retained when EnableShow is 0. It may use the bound parameters @Id, the case id, and @CaseKeyValue. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as not shown.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "ValidateSql",
                "A single SELECT that returns one boolean; the item can be ticked only while it is true. It applies only while EnableValidation is 1 and is retained when EnableValidation is 0. Same parameters and limits as ShowSql; any failure counts as a failed validation.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "ValidateMessage",
                "Optional text shown to the investigator when ValidateSql fails, in place of the standard message. Applies only while EnableValidation is 1 and is retained when it is 0.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "SlaMinutes",
                "Calculated by the application from SlaInterval and SlaValue on every write; kept for queries. Optional. Minutes allowed from the moment the item is shown on a case to its being ticked; the item is shown in red once breached. Blank means no SLA.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "EnableShow",
                "Switch for the show condition: 1 evaluates ShowSql to decide whether the item is shown on a case, 0 means the item is always shown and ShowSql is not run. Turning it off retains ShowSql so it can be switched back on.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "EnableValidation",
                "Switch for the validation condition: 1 runs ValidateSql when the item is ticked, 0 means the item can always be ticked and ValidateSql is not run. Turning it off retains ValidateSql and ValidateMessage so they can be switched back on.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "Description",
                "Optional free text the user enters to describe what this Case Workflow Checklist Item is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "SlaInterval",
                "Unit of the checklist item SLA: n minutes, h hours, d days. Read with SlaValue.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItem", "SlaValue",
                "How many SlaInterval units the checklist item SLA lasts. Null means no SLA.");
        }

        private static void CreateCaseWorkflowChecklistItemVersion(Migration migration)
        {
            migration.Create.Table("CaseWorkflowChecklistItemVersion")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseWorkflowChecklistItemId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CaseWorkflowChecklistGuid").AsGuid().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Priority").AsInt32().Nullable()
                .WithColumn("ShowSql").AsString().Nullable()
                .WithColumn("ValidateSql").AsString().Nullable()
                .WithColumn("ValidateMessage").AsString().Nullable()
                .WithColumn("SlaMinutes").AsInt32().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("EnableShow").AsInt16().Nullable()
                .WithColumn("EnableValidation").AsInt16().Nullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("SlaInterval").AsString().Nullable()
                .WithColumn("SlaValue").AsInt32().Nullable();

            migration.Create.Index("IX_CaseWorkflowChecklistItemVersion_CaseWorkflowChecklistItemId")
                .OnTable("CaseWorkflowChecklistItemVersion")
                .OnColumn("CaseWorkflowChecklistItemId").Ascending();

            SchemaComment.OnTable(migration, "CaseWorkflowChecklistItemVersion",
                "The earlier state of a CaseWorkflowChecklistItem recorded each time it is updated; the live row is in CaseWorkflowChecklistItem.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "CaseWorkflowChecklistItemId",
                "The row this earlier state belongs to, matching CaseWorkflowChecklistItem.Id.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "CaseWorkflowChecklistGuid",
                "Guid of the checklist that carries the item.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "Priority",
                "Ordering of the item within its checklist; a lower number is listed first. Ties are broken by Name.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "ShowSql",
                "A single SELECT that returns one boolean; the item is shown on the case only while it is true. It applies only while EnableShow is 1 and is retained when EnableShow is 0. It may use the bound parameters @Id, the case id, and @CaseKeyValue. It runs read only, against the tenant's own rows, with a short timeout; any failure counts as not shown.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "ValidateSql",
                "A single SELECT that returns one boolean; the item can be ticked only while it is true. It applies only while EnableValidation is 1 and is retained when EnableValidation is 0. Same parameters and limits as ShowSql; any failure counts as a failed validation.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "ValidateMessage",
                "Optional text shown to the investigator when ValidateSql fails, in place of the standard message. Applies only while EnableValidation is 1 and is retained when it is 0.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "SlaMinutes",
                "Optional. Minutes allowed from the moment the item is shown on a case to its being ticked; the item is shown in red once breached. Blank means no SLA.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "EnableShow",
                "The EnableShow switch of the earlier version of the item.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "EnableValidation",
                "The EnableValidation switch of the earlier version of the item.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "Description",
                "The Description the Case Workflow Checklist Item carried at the moment this superseded version was copied out of the live row in CaseWorkflowChecklistItem.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "SlaInterval",
                "Version history copy of CaseWorkflowChecklistItem.SlaInterval.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistItemVersion", "SlaValue",
                "Version history copy of CaseWorkflowChecklistItem.SlaValue.");
        }

        private static void CreateCaseWorkflowChecklistVersion(Migration migration)
        {
            migration.Create.Table("CaseWorkflowChecklistVersion")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseWorkflowChecklistId").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CaseWorkflowStatusGuid").AsGuid().Nullable()
                .WithColumn("Name").AsString().Nullable()
                .WithColumn("Priority").AsInt32().Nullable()
                .WithColumn("Active").AsInt16().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_CaseWorkflowChecklistVersion_CaseWorkflowChecklistId")
                .OnTable("CaseWorkflowChecklistVersion")
                .OnColumn("CaseWorkflowChecklistId").Ascending();

            SchemaComment.OnTable(migration, "CaseWorkflowChecklistVersion",
                "The earlier state of a CaseWorkflowChecklist recorded each time it is updated; the live row is in CaseWorkflowChecklist.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistVersion", "CaseWorkflowChecklistId",
                "The row this earlier state belongs to, matching CaseWorkflowChecklist.Id.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistVersion", "CaseWorkflowStatusGuid",
                "Guid of the Case Workflow Status that carries the checklist.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistVersion", "Priority",
                "Ordering of the checklist among the checklists of its status; a lower number is listed first, as for CaseWorkflowStatus. Ties are broken by Name.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistVersion", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "CaseWorkflowChecklistVersion", "Description",
                "The Description the Case Workflow Checklist carried at the moment this superseded version was copied out of the live row in CaseWorkflowChecklist.");
        }
    }
}