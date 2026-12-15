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

    public static class SanctionSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateSanctionEntryImportFile(migration);
            CreateSanctionExemption(migration);
            CreateSanctionRescreenHit(migration);
            CreateSanctionRescreenRun(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterSanctionEntry(migration);
            AlterSanctionEntryImport(migration);
            AlterSanctionEntrySource(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_SanctionEntryImportFile_SanctionEntryImport")
                .FromTable("SanctionEntryImportFile").ForeignColumn("SanctionEntryImportId")
                .ToTable("SanctionEntryImport").PrimaryColumn("Id");
        }

        private static void CreateSanctionEntryImportFile(Migration migration)
        {
            migration.Create.Table("SanctionEntryImportFile")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("SanctionEntryImportId").AsInt32().NotNullable()
                .WithColumn("Content").AsBinary().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_SanctionEntryImportFile_SanctionEntryImportId")
                .OnTable("SanctionEntryImportFile")
                .OnColumn("SanctionEntryImportId").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "SanctionEntryImportFile",
                "The bytes of a sanctions file uploaded for import, held only while its import is pending or running. When the import ends the content is emptied and the row is kept.");
            SchemaComment.OnColumn(migration, "SanctionEntryImportFile", "SanctionEntryImportId",
                "The import the file belongs to, matching SanctionEntryImport.Id.");
            SchemaComment.OnColumn(migration, "SanctionEntryImportFile", "Content",
                "The uploaded file as it was received, or nothing once its import has ended.");
            SchemaComment.OnColumn(migration, "SanctionEntryImportFile", "CreatedDate",
                "UTC. When the file was uploaded.");
        }

        private static void CreateSanctionExemption(Migration migration)
        {
            migration.Create.Table("SanctionExemption")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("ScreenedName").AsString(500).NotNullable()
                .WithColumn("NameKey").AsString(500).NotNullable()
                .WithColumn("SanctionEntrySourceId").AsInt32().NotNullable()
                .WithColumn("SanctionEntryReference").AsString(500).NotNullable()
                .WithColumn("Reason").AsString(1000).NotNullable()
                .WithColumn("ExpiryDate").AsDateTime().Nullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("RequestedUser").AsString().NotNullable()
                .WithColumn("RequestedDate").AsDateTime().NotNullable()
                .WithColumn("DecidedUser").AsString().Nullable()
                .WithColumn("DecidedDate").AsDateTime().Nullable()
                .WithColumn("DecisionNote").AsString(1000).Nullable()
                .WithColumn("RetractedUser").AsCustom("character varying").Nullable()
                .WithColumn("RetractedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_SanctionExemption_Live" ON "SanctionExemption" ("TenantRegistryId", "NameKey", "SanctionEntrySourceId", "SanctionEntryReference") WHERE "StateId" IN (1, 2)""");

            migration.Create.Index("IX_SanctionExemption_Tenant").OnTable("SanctionExemption")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("StateId").Ascending();

            SchemaComment.OnTable(migration, "SanctionExemption",
                "A good-guy entry: a screened name that an analyst has judged is not the sanctioned entity it matched. Needs a second person to approve before it takes effect. While approved and unexpired, that entry is left out of the matches for that name in that tenant.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "ScreenedName",
                "The name as it was screened, kept for display.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "NameKey",
                "The screened name folded and tokenised the way the matcher does, tokens sorted, so spelling variants in case, punctuation and word order are the same key.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "SanctionEntrySourceId",
                "The sanction list (SanctionEntrySource.Id) the exempted entry belongs to.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "SanctionEntryReference",
                "The reference of the exempted entry within its list, for example the SDN number.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "Reason",
                "Why the match is judged not to be the sanctioned entity. Required.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "ExpiryDate",
                "When the exemption lapses (UTC). Null means it does not lapse.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "StateId",
                "Enumeration (SanctionExemptionState): 1 Pending approval, 2 Approved, 3 Rejected, 4 Retracted.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "RequestedUser",
                "Who asked for the exemption. The same person can never approve it.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "RequestedDate",
                "When the exemption was asked for (UTC).");
            SchemaComment.OnColumn(migration, "SanctionExemption", "DecidedUser",
                "Who approved or rejected it. Never overwritten by a retraction, so an approved exemption that is later retracted still says who approved it. Null while it is undecided.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "DecidedDate",
                "When the exemption was approved or rejected (UTC). Null while it is undecided.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "DecisionNote",
                "The note recorded with the decision.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "RetractedUser",
                "Who retracted it, whether it was still pending or already approved. Null while it has not been retracted.");
            SchemaComment.OnColumn(migration, "SanctionExemption", "RetractedDate",
                "When it was retracted (UTC). Null while it has not been retracted.");
        }

        private static void CreateSanctionRescreenHit(Migration migration)
        {
            migration.Create.Table("SanctionRescreenHit")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("RunId").AsInt32().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().NotNullable()
                .WithColumn("ScreenedName").AsString(500).NotNullable()
                .WithColumn("NameKey").AsString(500).NotNullable()
                .WithColumn("SanctionEntryId").AsInt32().NotNullable()
                .WithColumn("SanctionEntrySourceId").AsInt32().NotNullable()
                .WithColumn("SanctionEntryReference").AsString(500).NotNullable()
                .WithColumn("ListedName").AsString(500).NotNullable()
                .WithColumn("Distance").AsInt32().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_SanctionRescreenHit_CreatedDate").OnTable("SanctionRescreenHit")
                .OnColumn("CreatedDate").Ascending();

            migration.Create.Index("IX_SanctionRescreenHit_Once").OnTable("SanctionRescreenHit")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("NameKey").Ascending().OnColumn("SanctionEntryId")
                .Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "SanctionRescreenHit",
                "A name that was screened earlier and matches a sanction entry that arrived with a later list update, found by the rescreen. One row per tenant, name and entry.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "RunId",
                "The rescreen run that found the hit, matching SanctionRescreenRun.Id.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "EntityAnalysisModelId",
                "The model whose transaction screened the name, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "ScreenedName",
                "The name as it was screened in the transaction.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "NameKey",
                "The screened name folded and tokenised the way the matcher does, tokens sorted.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "SanctionEntryId",
                "The sanction entry the name matches, matching SanctionEntry.Id.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "SanctionEntrySourceId",
                "The list the entry belongs to, matching SanctionEntrySource.Id.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "SanctionEntryReference",
                "The reference of the entry on its list.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "ListedName",
                "The listed name of the new entry as held by the matcher, folded and lower case.");
            SchemaComment.OnColumn(migration, "SanctionRescreenHit", "Distance",
                "The edit distance of the match, the worst distance across its tokens.");
        }

        private static void CreateSanctionRescreenRun(Migration migration)
        {
            migration.Create.Table("SanctionRescreenRun")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("UpToImportId").AsInt32().NotNullable()
                .WithColumn("StartDate").AsDateTime().NotNullable()
                .WithColumn("EndDate").AsDateTime().Nullable()
                .WithColumn("ChecksScreened").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("NamesScreened").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("EntriesConsidered").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("Hits").AsInt32().NotNullable().WithDefaultValue(0);

            migration.Create.Index("IX_SanctionRescreenRun_StartDate").OnTable("SanctionRescreenRun")
                .OnColumn("StartDate").Ascending();

            SchemaComment.OnTable(migration, "SanctionRescreenRun",
                "One pass of the rescreen that checks names already screened in recent transactions against the sanction entries added or revived by a list import. UpToImportId is the watermark: entries from imports up to it have been rescreened.");
            SchemaComment.OnColumn(migration, "SanctionRescreenRun", "UpToImportId",
                "The watermark of the run: sanction entries from list imports up to this one have been rescreened.");
            SchemaComment.OnColumn(migration, "SanctionRescreenRun", "StartDate", "When the run began (UTC).");
            SchemaComment.OnColumn(migration, "SanctionRescreenRun", "EndDate",
                "When the run finished (UTC). Null while it is running or when it did not finish.");
            SchemaComment.OnColumn(migration, "SanctionRescreenRun", "ChecksScreened",
                "Number of name against entry comparisons the run made.");
            SchemaComment.OnColumn(migration, "SanctionRescreenRun", "NamesScreened",
                "Number of distinct earlier screened names the run checked.");
            SchemaComment.OnColumn(migration, "SanctionRescreenRun", "EntriesConsidered",
                "Number of new or revived sanction entries the run screened against.");
            SchemaComment.OnColumn(migration, "SanctionRescreenRun", "Hits", "Number of hits the run recorded.");
        }

        private static void AlterSanctionEntry(Migration migration)
        {
            migration.Alter.Table("SanctionEntry")
                .AddColumn("LastImportId").AsInt32().Nullable();

            SchemaComment.OnColumn(migration, "SanctionEntry", "SanctionEntryHash",
                "Upper case hexadecimal SHA-256 of the source id, element value and reference joined without a separator. An import matches entries it already holds by this value.");
            SchemaComment.OnColumn(migration, "SanctionEntry", "LastImportId",
                "The SanctionEntryImport in which this entry was last inserted or revived. Entries changed after the last rescreen are the ones rescreened.");
        }

        private static void AlterSanctionEntryImport(Migration migration)
        {
            migration.Alter.Table("SanctionEntryImport")
                .AddColumn("Guid").AsGuid().Nullable()
                .AddColumn("StatusId").AsInt16().Nullable()
                .AddColumn("FileName").AsString(260).Nullable()
                .AddColumn("HeartbeatDate").AsDateTime().Nullable()
                .AddColumn("ClaimedBy").AsString(450).Nullable();

            migration.Create.Index("IX_SanctionEntryImport_Guid").OnTable("SanctionEntryImport").OnColumn("Guid")
                .Ascending();

            migration.Create.Index("IX_SanctionEntryImport_StatusId").OnTable("SanctionEntryImport")
                .OnColumn("StatusId").Ascending();

            SchemaComment.OnColumn(migration, "SanctionEntryImport", "Guid", "The public identity of the import.");
            SchemaComment.OnColumn(migration, "SanctionEntryImport", "StatusId",
                "Enumeration (SanctionEntryImportStatus): 1 Pending, an uploaded file waiting to be imported; 2 Running; 3 Succeeded; 4 Failed. Successful is 1 only for a status of 3.");
            SchemaComment.OnColumn(migration, "SanctionEntryImport", "FileName",
                "The name of the uploaded file. Empty for a list downloaded by the sanctions loader.");
            SchemaComment.OnColumn(migration, "SanctionEntryImport", "HeartbeatDate",
                "UTC. The last time the node importing an uploaded file reported progress; a running upload whose heartbeat is old is failed as stale.");
            SchemaComment.OnColumn(migration, "SanctionEntryImport", "ClaimedBy",
                "The node that claimed an uploaded file to import it. Empty for a list downloaded by the sanctions loader.");
        }

        private static void AlterSanctionEntrySource(Migration migration)
        {
            migration.Alter.Table("SanctionEntrySource")
                .AddColumn("AliasIndex").AsInt16().Nullable()
                .AddColumn("AliasSeparator").AsString().Nullable()
                .AddColumn("FilterIndex").AsInt16().Nullable()
                .AddColumn("FilterValues").AsString().Nullable();

            SchemaComment.OnColumn(migration, "SanctionEntrySource", "AliasIndex",
                "Zero based column holding other names of the same entity, separated by AliasSeparator. Each alias is loaded as its own sanction entry with the same reference as the entity. Null when the file has no alias column.");
            SchemaComment.OnColumn(migration, "SanctionEntrySource", "AliasSeparator",
                "The text that separates the aliases inside the AliasIndex column, for example a semicolon. Defaults to a semicolon when AliasIndex is set and this is null.");
            SchemaComment.OnColumn(migration, "SanctionEntrySource", "FilterIndex",
                "Zero based column to filter rows on, for example the entity type. Null loads every row.");
            SchemaComment.OnColumn(migration, "SanctionEntrySource", "FilterValues",
                "Comma separated values of the FilterIndex column that are loaded, compared ignoring case. Rows with any other value are not loaded, and entries previously loaded for them are removed at the next load. Null or empty loads every row.");
        }
    }
}