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

    public static class CaseNoteSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseResearch(migration);
            CreateCaseResearchCitation(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterCaseFile(migration);
            AlterCaseNote(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_CaseFile_CaseNoteId_CaseNote_Id").FromTable("CaseFile")
                .ForeignColumn("CaseNoteId")
                .ToTable("CaseNote").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseFile_CaseResearchId_CaseResearch_Id").FromTable("CaseFile")
                .ForeignColumn("CaseResearchId")
                .ToTable("CaseResearch").PrimaryColumn("Id");


            migration.Create.ForeignKey("FK_CaseResearch_CaseId_Case_Id").FromTable("CaseResearch")
                .ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseResearchCitation_CaseResearchId_CaseResearch_Id")
                .FromTable("CaseResearchCitation").ForeignColumn("CaseResearchId")
                .ToTable("CaseResearch").PrimaryColumn("Id");
        }

        private static void CreateCaseResearch(Migration migration)
        {
            migration.Create.Table("CaseResearch")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseKey").AsString().Nullable()
                .WithColumn("CaseKeyValue").AsString().Nullable()
                .WithColumn("Topic").AsString(500).Nullable()
                .WithColumn("Findings").AsString().Nullable()
                .WithColumn("SourceId").AsInt32().NotNullable().WithDefaultValue(1)
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable();

            migration.Create.Index("IX_CaseResearch_CaseId_Id").OnTable("CaseResearch").OnColumn("CaseId").Ascending()
                .OnColumn("Id").Ascending();

            migration.Create.Index("IX_CaseResearch_CaseKey_CaseKeyValue").OnTable("CaseResearch")
                .OnColumn("CaseKey").Ascending().OnColumn("CaseKeyValue").Ascending();

            SchemaComment.OnTable(migration, "CaseResearch",
                "Research captured on a case: a topic, what was found, and the sources the findings rely on. Append-only and rolled up to the case key and value like notes, but a record of its own, not a kind of note.");
            SchemaComment.OnColumn(migration, "CaseResearch", "CaseId",
                "The case the research was captured on; tenant and role visibility follow the case.");
            SchemaComment.OnColumn(migration, "CaseResearch", "CaseKey",
                "Copied from the case so research is listed by Case Key and Value.");
            SchemaComment.OnColumn(migration, "CaseResearch", "CaseKeyValue", "Copied from the case.");
            SchemaComment.OnColumn(migration, "CaseResearch", "Topic",
                "The topic or question researched, up to 500 characters.");
            SchemaComment.OnColumn(migration, "CaseResearch", "Findings",
                "What the research found, sanitised like a note.");
            SchemaComment.OnColumn(migration, "CaseResearch", "SourceId",
                "Who captured it. 1 User (a person, through the Decide Research lightbox), 2 AskJooby (the chat agent, for the calling user). Only the server sets it.");
            SchemaComment.OnColumn(migration, "CaseResearch", "CreatedUser",
                "The user the research was captured by or, for AskJooby, for.");
        }

        private static void CreateCaseResearchCitation(Migration migration)
        {
            migration.Create.Table("CaseResearchCitation")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("CaseResearchId").AsInt32().NotNullable()
                .WithColumn("Title").AsString(300).Nullable()
                .WithColumn("Url").AsString(2000).NotNullable()
                .WithColumn("RetrievedDate").AsDateTime().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable();

            migration.Create.Index("IX_CaseResearchCitation_CaseResearchId").OnTable("CaseResearchCitation")
                .OnColumn("CaseResearchId").Ascending();

            SchemaComment.OnTable(migration, "CaseResearchCitation",
                "A source a research record relies on. One research has many. The address is stored as written and never fetched.");
            SchemaComment.OnColumn(migration, "CaseResearchCitation", "CaseResearchId",
                "The research this source belongs to.");
            SchemaComment.OnColumn(migration, "CaseResearchCitation", "Title",
                "Optional title of the source, up to 300 characters.");
            SchemaComment.OnColumn(migration, "CaseResearchCitation", "Url",
                "The http or https address of the source, up to 2000 characters, no credentials. Never fetched by Jube.");
            SchemaComment.OnColumn(migration, "CaseResearchCitation", "RetrievedDate",
                "When the source was retrieved. Defaults to the time it was captured.");
        }

        public static void AddCaseFileParentCheck(Migration migration)
        {
            migration.Execute.Sql(
                """ALTER TABLE "CaseFile" ADD CONSTRAINT "CK_CaseFile_ExactlyOneParent" CHECK (num_nonnulls("CaseNoteId", "CaseResearchId") = 1)""");
        }

        private static void AlterCaseFile(Migration migration)
        {
            migration.Alter.Table("CaseFile")
                .AddColumn("CaseNoteId").AsInt32().Nullable()
                .AddColumn("CaseResearchId").AsInt32().Nullable()
                .AddColumn("Hash").AsString().Nullable();

            migration.Create.Index("IX_CaseFile_CaseNoteId").OnTable("CaseFile").OnColumn("CaseNoteId").Ascending();

            migration.Create.Index("IX_CaseFile_CaseResearchId").OnTable("CaseFile").OnColumn("CaseResearchId")
                .Ascending();

            SchemaComment.OnColumn(migration, "CaseFile", "CaseNoteId",
                "The CaseNote the file is attached to. Exactly one of CaseNoteId and CaseResearchId is set, enforced by a check constraint.");
            SchemaComment.OnColumn(migration, "CaseFile", "CaseResearchId",
                "The CaseResearch the file is attached to. Exactly one of CaseNoteId and CaseResearchId is set, enforced by a check constraint.");
            SchemaComment.OnColumn(migration, "CaseFile", "Hash",
                "Lower-case hex SHA-256 of Object, set on upload from the graph capture change onwards; null for older files.");
        }

        private static void AlterCaseNote(Migration migration)
        {
            migration.Alter.Table("CaseNote")
                .AddColumn("SourceId").AsInt32().NotNullable().WithDefaultValue(1)
                .AddColumn("KindId").AsInt32().NotNullable().WithDefaultValue(1)
                .AddColumn("IsFinding").AsBoolean().NotNullable().WithDefaultValue(false)
                .AddColumn("Version").AsInt32().NotNullable().WithDefaultValue(1)
                .AddColumn("SupersedesNoteId").AsInt32().Nullable()
                .AddColumn("FactsHash").AsString(64).Nullable()
                .AddColumn("AskJoobyConversationId").AsInt32().Nullable()
                .AddColumn("FixedUser").AsString().Nullable()
                .AddColumn("FixedDate").AsDateTime().Nullable()
                .AddColumn("PromptAdditionsHash").AsString(16).Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_CaseNote_CaseId_Fixed" ON "CaseNote" ("CaseId") WHERE "FixedDate" IS NOT NULL""");

            migration.Create.Index("IX_CaseNote_CaseKey_CaseKeyValue_KindId").OnTable("CaseNote")
                .OnColumn("CaseKey").Ascending().OnColumn("CaseKeyValue").Ascending().OnColumn("KindId").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "UX_CaseNote_Narrative_CaseId_Version" ON "CaseNote" ("CaseId", "Version") WHERE "KindId" = 2""");

            SchemaComment.OnColumn(migration, "CaseNote", "SourceId",
                "Who wrote the note. 1 User (a person, through the Decide note or an upload), 2 System (written by Jube itself, for example the note created for each migrated document), 3 AskJooby (the hourly narrative or a research question). Only the server sets 2 and 3, never a caller.");
            SchemaComment.OnColumn(migration, "CaseNote", "KindId",
                "What the note is. 1 Note (a person's note, which may carry files; the chat agent also writes these, flagged AskJooby), 2 Narrative (the AskJooby case narrative, one row per version), 4 Document (carries uploaded files). Research is its own record, CaseResearch.");
            SchemaComment.OnColumn(migration, "CaseNote", "IsFinding",
                "True when the author marked their own note as a finding, which later feeds report narratives as an analyst-verified fact.");
            SchemaComment.OnColumn(migration, "CaseNote", "Version",
                "Revision number within a Case for a Narrative note, starting at 1. Always 1 for any other kind. Unique per Case among Narrative notes.");
            SchemaComment.OnColumn(migration, "CaseNote", "SupersedesNoteId",
                "The Id of the earlier Narrative note this revision replaces, forming the revision chain. Null for the first version and for every other kind.");
            SchemaComment.OnColumn(migration, "CaseNote", "FactsHash",
                "SHA-256 of the case facts (activations, journal transactions, notes other than those written by AskJooby, and status) a Narrative note was written from. A new Narrative is written only when the current hash differs from this one.");
            SchemaComment.OnColumn(migration, "CaseNote", "AskJoobyConversationId",
                "The recorded AskJooby run a Narrative note was generated from, so the run can be audited and later linked from chat history. Null for every other note.");
            SchemaComment.OnColumn(migration, "CaseNote", "FixedUser",
                "The person who approved and fixed this Narrative version. Null when the version is not fixed and for every other kind of note. A fixed Narrative is stepped over by the narrative job before any new version is considered, and is the Narrative the regulatory report uses.");
            SchemaComment.OnColumn(migration, "CaseNote", "FixedDate",
                "When this Narrative version was fixed, in UTC. Null when the version is not fixed. At most one version of a case is fixed at a time, enforced by a partial unique index on CaseId.");
            SchemaComment.OnColumn(migration, "CaseNote", "PromptAdditionsHash",
                "For a case narrative written by Ask Jooby, the short fingerprint of the Narrative scoped prompt additions that were appended to its prompt. Null when there were none, and for every note that is not a generated narrative.");
        }
    }
}