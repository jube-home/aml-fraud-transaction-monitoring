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
    using System.Data;
    using FluentMigrator;

    public static class CaseKeyJournalSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseKeyJournalPeer(migration);
            CreateCaseKeyJournalPin(migration);
            CreateCaseKeyJournalReplay(migration);
            CreateCaseKeyJournalTagJob(migration);
            CreateCaseKeyJournalTagJobRow(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_CaseKeyJournalPin_CaseId_Case_Id").FromTable("CaseKeyJournalPin")
                .ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id").OnDelete(Rule.Cascade);

            migration.Create.ForeignKey("FK_CaseKeyJournalReplay_CaseId_Case_Id").FromTable("CaseKeyJournalReplay")
                .ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id").OnDelete(Rule.Cascade);

            migration.Create.ForeignKey("FK_CaseKeyJournalTagJobRow_CaseKeyJournalTagJobId_CaseKeyJourna")
                .FromTable("CaseKeyJournalTagJobRow").ForeignColumn("CaseKeyJournalTagJobId")
                .ToTable("CaseKeyJournalTagJob").PrimaryColumn("Id").OnDelete(Rule.Cascade);
        }

        private static void CreateCaseKeyJournalPeer(Migration migration)
        {
            migration.Create.Table("CaseKeyJournalPeer")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseWorkflowGuid").AsGuid().NotNullable()
                .WithColumn("CaseKey").AsString().NotNullable()
                .WithColumn("Field").AsString().NotNullable()
                .WithColumn("Segment").AsString().Nullable()
                .WithColumn("KeyCount").AsInt32().NotNullable()
                .WithColumn("RowCount").AsInt32().NotNullable()
                .WithColumn("Median").AsDouble().NotNullable()
                .WithColumn("Scale").AsDouble().NotNullable()
                .WithColumn("Q1").AsDouble().NotNullable()
                .WithColumn("Q3").AsDouble().NotNullable()
                .WithColumn("Minimum").AsDouble().NotNullable()
                .WithColumn("Maximum").AsDouble().NotNullable()
                .WithColumn("Mean").AsDouble().NotNullable()
                .WithColumn("Bins").AsCustom("jsonb").NotNullable()
                .WithColumn("WindowDays").AsInt32().NotNullable()
                .WithColumn("ComputedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_CaseKeyJournalPeer_Workflow_Field_Segment" ON "CaseKeyJournalPeer" ("CaseWorkflowGuid", "CaseKey", "Field", (COALESCE("Segment", '')))""");

            SchemaComment.OnTable(migration, "CaseKeyJournalPeer",
                "How the case keys of a Case Workflow compare with one another on each numeric field of the Case Key Journal, so that a key can be read against its peers as well as against its own history. One row per workflow, case key, field and segment, holding the distribution of the median of the field for each case key in the window. It is rebuilt by the jobs server from the Archive; until it has been, the journal says peers are not available. Each rebuild updates the row for a workflow, case key, field and segment in place, or adds it, and marks as deleted any row it did not rebuild, so that a distribution that no longer qualifies stops being used without being removed. Rows are never edited by hand.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Id",
                "Server-assigned identity of the peer distribution.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "CaseWorkflowGuid",
                "The Case Workflow whose model scored the transactions, matching Guid on CaseWorkflow.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "CaseKey",
                "The payload field whose values are the case keys being compared, such as AccountId. A workflow can have several, and each is compared only with the others of its own kind.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Field",
                "The journal column the distribution is of, named as the Case Key Journal names it, such as Amount or abstraction:Volume.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Segment",
                "The value of the workflow's segment field (a Case Workflow XPath with Segment set) that the peers share, such as a customer tier. Null for all keys of the workflow.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "KeyCount",
                "How many case keys the distribution is of. A distribution is only stored for at least 20 keys.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "RowCount",
                "How many transactions those keys had in the window.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Median",
                "Median, across the keys, of each key's median value of the field.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Scale",
                "Robust spread of the key medians: the scaled median absolute deviation, falling back to the interquartile range and then the standard deviation. A key is scored against it as a robust z-score.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Q1", "First quartile of the key medians.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Q3", "Third quartile of the key medians.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Minimum", "Smallest key median.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Maximum", "Largest key median.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Mean", "Mean of the key medians.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Bins",
                "Histogram of the key medians as a JSON array of objects with From, To and Count, used to place a key as a percentile of its peers.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "WindowDays",
                "How many days of transactions the distribution was built from.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "ComputedDate",
                "When the distribution was built (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "Deleted",
                "1 when the last rebuild did not produce this distribution, for example because fewer than 20 keys now have the field; the journal ignores it. A later rebuild that produces it again sets this back to 0.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPeer", "DeletedDate",
                "When the distribution was marked deleted (UTC), null while it is in use.");
        }

        private static void CreateCaseKeyJournalPin(Migration migration)
        {
            migration.Create.Table("CaseKeyJournalPin")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("EntityAnalysisModelInstanceEntryGuid").AsGuid().NotNullable()
                .WithColumn("Pinned").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("UpdatedUser").AsString().NotNullable()
                .WithColumn("UpdatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_CaseKeyJournalPin_CaseId_Guid").OnTable("CaseKeyJournalPin")
                .OnColumn("CaseId").Ascending().OnColumn("EntityAnalysisModelInstanceEntryGuid").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseKeyJournalPin",
                "Transactions an analyst has pinned in the Case Key Journal of a Case. A pinned transaction stays at the top of the journal in every lens and window and travels with the case as a fact, so everyone working the case sees the same ones. One row per case and transaction; unpinning sets Pinned to 0 rather than removing the row.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "Id", "Server-assigned identity of the pin.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "CaseId",
                "The Case the transaction is pinned on; the pins are removed with the case.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "EntityAnalysisModelInstanceEntryGuid",
                "The archived transaction that is pinned, matching EntityAnalysisModelInstanceEntryGuid on Archive.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "Pinned",
                "1 while the transaction is pinned, 0 once it has been unpinned.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "CreatedUser",
                "The user who first pinned the transaction.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "CreatedDate",
                "When the transaction was first pinned (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "UpdatedUser",
                "The user who last pinned or unpinned the transaction.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalPin", "UpdatedDate",
                "When the transaction was last pinned or unpinned (UTC).");
        }

        private static void CreateCaseKeyJournalReplay(Migration migration)
        {
            migration.Create.Table("CaseKeyJournalReplay")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("Days").AsInt32().NotNullable()
                .WithColumn("MergeJson").AsString().Nullable()
                .WithColumn("FilterJson").AsString().Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("LimitKmh").AsDouble().Nullable()
                .WithColumn("MinimumKilometres").AsDouble().Nullable()
                .WithColumn("ImpossibleOnly").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ShowAll").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Lens").AsString().Nullable();

            migration.Create.Index("IX_CaseKeyJournalReplay_CaseId").OnTable("CaseKeyJournalReplay").OnColumn("CaseId")
                .Ascending();

            migration.Create.Index("IX_CaseKeyJournalReplay_Guid").OnTable("CaseKeyJournalReplay").OnColumn("Guid")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseKeyJournalReplay",
                "A saved view of the case journal on a case: the window, the extra keys, the filter on the Archive, the lens and the map options. Only these settings are stored, never the transactions, and the view is read from the Archive again whenever it is opened. Named replay because the map was the first view that was saved.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "Id",
                "Server-assigned identity of the saved replay.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "Guid",
                "Stable identifier of the saved replay used by the API and agents.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "CaseId",
                "The Case the replay was saved on; replays are removed with the case.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "Name",
                "The name the analyst gave the replay, such as \"Card used in two countries\".");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "Days",
                "How many days back from now the replay looks: 7, 30, 90 or 365.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "MergeJson",
                "The other keys drawn as trails of their own, as a JSON array of objects with a key and a value. Null when there are none.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "FilterJson",
                "The filter on the Archive saved with the replay, as a JSON object of an AND or OR condition and rules, each rule a field of the model, an operator and a value, or a nested group. Null when the replay has no filter.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "CreatedUser", "The user who saved the replay.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "CreatedDate",
                "When the replay was saved (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "Deleted",
                "1 once the replay has been deleted and is no longer offered.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "DeletedUser",
                "The user who deleted the replay.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "DeletedDate",
                "When the replay was deleted (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "LimitKmh",
                "The speed in kilometres an hour above which a leg between two consecutive transactions is counted as impossible. Null means the default of 900.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "MinimumKilometres",
                "The shortest leg in kilometres that can be counted as impossible, so that a short hop is never flagged however fast. Null means the default of 50.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "ImpossibleOnly",
                "1 when the replay shows only the legs that could not have been travelled, with the transactions at either end of them, so that the movement worth a look is not lost among ordinary journeys. 0 shows every transaction.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "ShowAll",
                "1 when the map draws every transaction of the view with the ones the filter matches picked out, 0 when it draws only the matching ones.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalReplay", "Lens",
                "The journal lens the view was on, payload, rules, features, models or sanctions. Null means payload.");
        }

        private static void CreateCaseKeyJournalTagJob(Migration migration)
        {
            migration.Create.Table("CaseKeyJournalTagJob")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("CaseWorkflowGuid").AsGuid().NotNullable()
                .WithColumn("RequestedUser").AsString().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("CaseKey").AsString().NotNullable()
                .WithColumn("KeyValue").AsString().NotNullable()
                .WithColumn("FromDate").AsDateTime().NotNullable()
                .WithColumn("ToDate").AsDateTime().NotNullable()
                .WithColumn("ActivationsOnly").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ResponseElevation").AsDouble().NotNullable().WithDefaultValue(0)
                .WithColumn("MergeJson").AsString().Nullable()
                .WithColumn("AddJson").AsString().Nullable()
                .WithColumn("RemoveJson").AsString().Nullable()
                .WithColumn("UndoOfGuid").AsGuid().Nullable()
                .WithColumn("Total").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Processed").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Changed").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Skipped").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Locked").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CancelRequested").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Error").AsString().Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StartedDate").AsDateTime().Nullable()
                .WithColumn("HeartbeatDate").AsDateTime().Nullable()
                .WithColumn("FinishedDate").AsDateTime().Nullable()
                .WithColumn("FilterJson").AsString().Nullable();

            migration.Create.Index("IX_CaseKeyJournalTagJob_FinishedDate").OnTable("CaseKeyJournalTagJob")
                .OnColumn("FinishedDate").Ascending();

            migration.Create.Index("IX_CaseKeyJournalTagJob_Guid").OnTable("CaseKeyJournalTagJob").OnColumn("Guid")
                .Ascending().WithOptions().Unique();

            migration.Create.Index("IX_CaseKeyJournalTagJob_State").OnTable("CaseKeyJournalTagJob").OnColumn("StateId")
                .Ascending().OnColumn("Id").Ascending();

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseKeyJournalTagJob_UndoOfGuid" ON "CaseKeyJournalTagJob" ("UndoOfGuid") WHERE "UndoOfGuid" IS NOT NULL""");

            migration.Execute.Sql(
                """CREATE INDEX "IX_CaseKeyJournalTagJob_User_Workflow" ON "CaseKeyJournalTagJob" ("RequestedUser", "CaseWorkflowGuid", "Id" DESC)""");

            SchemaComment.OnTable(migration, "CaseKeyJournalTagJob",
                "A request to add Tags to, and remove Tags from, every transaction that matches a view of the Case Key Journal, which is more than the journal shows at once. The jobs server works through the matching transactions in batches as the user who asked, so tenant, workflow, case lock and allowed Tag checks all apply, and records progress here so that the journal can show it. An undo is a job of its own that restores the Tags each changed transaction had, recorded in CaseKeyJournalTagJobRow.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Id", "Server-assigned identity of the job.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Guid",
                "Public identity of the job, used to follow its progress.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "CaseWorkflowGuid",
                "The Case Workflow whose model scored the transactions.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "RequestedUser",
                "The user who asked, and as whom the job runs.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "KindId",
                "1 Tag (apply the Tags to add and remove), 2 Undo (restore the Tags recorded by the job named in UndoOfGuid).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "StateId",
                "1 Queued, 2 Running, 3 Done, 4 Failed (see Error), 5 Cancelled.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "CaseKey",
                "The payload field of the journal view the job was started from, such as AccountId.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "KeyValue",
                "The value of that field the view was for.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "FromDate",
                "Start of the window of the view (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "ToDate", "End of the window of the view (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "ActivationsOnly",
                "1 when the view showed only transactions that raised an activation.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "ResponseElevation",
                "The least response elevation the view showed.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "MergeJson",
                "The extra merged keys of the view, as a JSON array of objects with a key and a value, or null.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "AddJson",
                "The Tag names to add, as a JSON array, or null.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "RemoveJson",
                "The Tag names to remove, as a JSON array, or null.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "UndoOfGuid",
                "For an undo, the job whose changes it reverses.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Total",
                "How many transactions matched when the job started.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Processed",
                "How many of them have been handled so far.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Changed", "How many had their Tags changed.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Skipped",
                "How many were left alone because they are not in the workflow's model any more.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Locked",
                "How many were left alone because their case is locked to another user.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "CancelRequested",
                "1 once the user has asked for the job to stop; it stops at the end of the batch in hand.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "Error",
                "Why a failed job failed, null otherwise.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "CreatedDate",
                "When the job was asked for (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "StartedDate",
                "When the jobs server took the job up (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "HeartbeatDate",
                "When the jobs server last reported progress (UTC). A running job that has not for ten minutes is taken up again by another node.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "FinishedDate",
                "When the job reached Done, Failed or Cancelled (UTC).");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJob", "FilterJson",
                "The filter on the Archive the user had on when they asked to tag everything matching, as a JSON object of an AND or OR condition and rules, each rule a field of the model, an operator and a value, or a nested group. It is compiled again against the model's fields when the job runs. Null when there was no filter. Only transactions that match it are tagged.");
        }

        private static void CreateCaseKeyJournalTagJobRow(Migration migration)
        {
            migration.Create.Table("CaseKeyJournalTagJobRow")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseKeyJournalTagJobId").AsInt64().NotNullable()
                .WithColumn("EntityAnalysisModelInstanceEntryGuid").AsGuid().NotNullable()
                .WithColumn("PreviousTagJson").AsString().NotNullable();

            migration.Create.Index("IX_CaseKeyJournalTagJobRow_Job").OnTable("CaseKeyJournalTagJobRow")
                .OnColumn("CaseKeyJournalTagJobId").Ascending().OnColumn("Id").Ascending();

            SchemaComment.OnTable(migration, "CaseKeyJournalTagJobRow",
                "The Tags a transaction had before a job changed it, kept so that the job can be undone. One row for each transaction the job changed.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJobRow", "Id",
                "Server-assigned identity of the record.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJobRow", "CaseKeyJournalTagJobId",
                "The job that changed the transaction; the rows are removed with the job.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJobRow", "EntityAnalysisModelInstanceEntryGuid",
                "The archived transaction that was changed.");
            SchemaComment.OnColumn(migration, "CaseKeyJournalTagJobRow", "PreviousTagJson",
                "The Tag names it carried before, as a JSON array.");
        }
    }
}