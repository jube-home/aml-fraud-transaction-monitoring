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

    public static class CaseReportSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateCaseReport(migration);
            CreateCaseReportApproval(migration);
            CreateCaseReportFeedback(migration);
            CreateCaseReportProfile(migration);
            CreateCaseReportVersion(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_CaseReport_CaseId_Case_Id").FromTable("CaseReport").ForeignColumn("CaseId")
                .ToTable("Case").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseReportApproval_CaseReportId_CaseReport_Id")
                .FromTable("CaseReportApproval").ForeignColumn("CaseReportId")
                .ToTable("CaseReport").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseReportFeedback_CaseReportId_CaseReport_Id")
                .FromTable("CaseReportFeedback").ForeignColumn("CaseReportId")
                .ToTable("CaseReport").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_CaseReportVersion_CaseReportId_CaseReport_Id")
                .FromTable("CaseReportVersion").ForeignColumn("CaseReportId")
                .ToTable("CaseReport").PrimaryColumn("Id");
        }

        private static void CreateCaseReport(Migration migration)
        {
            migration.Create.Table("CaseReport")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("CaseId").AsInt32().NotNullable()
                .WithColumn("CaseKey").AsString().Nullable()
                .WithColumn("CaseKeyValue").AsString().Nullable()
                .WithColumn("ProfileName").AsString(100).NotNullable()
                .WithColumn("ProfileVersion").AsInt32().NotNullable()
                .WithColumn("ReportCode").AsString(50).NotNullable()
                .WithColumn("StateId").AsInt16().NotNullable()
                .WithColumn("CurrentVersion").AsInt32().NotNullable()
                .WithColumn("FiuReference").AsString(200).Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("SubmittedUser").AsString().Nullable()
                .WithColumn("SubmittedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_CaseReport_CaseId").OnTable("CaseReport").OnColumn("CaseId").Ascending();

            migration.Create.Index("IX_CaseReport_Guid").OnTable("CaseReport").OnColumn("Guid").Ascending()
                .WithOptions().Unique();

            migration.Create.Index("IX_CaseReport_State").OnTable("CaseReport").OnColumn("TenantRegistryId").Ascending()
                .OnColumn("StateId").Ascending();

            SchemaComment.OnTable(migration, "CaseReport",
                "A regulatory report filed about a case. It exists only as part of a case. Visible only to holders of the File, Approve or View Case Reports permissions, so that the existence of a report is not disclosed to anyone who does not need to know.");
            SchemaComment.OnColumn(migration, "CaseReport", "TenantRegistryId", "The tenant the case belongs to.");
            SchemaComment.OnColumn(migration, "CaseReport", "CaseId",
                "The case the report is about. Joins Case on Id.");
            SchemaComment.OnColumn(migration, "CaseReport", "CaseKey", "The case key name, copied from the case.");
            SchemaComment.OnColumn(migration, "CaseReport", "CaseKeyValue",
                "The case key value, copied from the case.");
            SchemaComment.OnColumn(migration, "CaseReport", "ProfileName",
                "The profile used. Joins CaseReportProfile on Name.");
            SchemaComment.OnColumn(migration, "CaseReport", "ProfileVersion",
                "The profile version the report was started with.");
            SchemaComment.OnColumn(migration, "CaseReport", "ReportCode",
                "The FIU report type, for example a suspicious activity or suspicious transaction report code.");
            SchemaComment.OnColumn(migration, "CaseReport", "StateId",
                "Enumeration (CaseReportState): 1 Draft, 2 Validated, 3 Pending approval, 4 Approved, 5 Submitted, 6 Acknowledged, 7 Rejected by the FIU, 8 Withdrawn.");
            SchemaComment.OnColumn(migration, "CaseReport", "CurrentVersion",
                "The version of the report now in force. Versions are never edited once validated.");
            SchemaComment.OnColumn(migration, "CaseReport", "FiuReference",
                "The reference the FIU gave on receipt, recorded by hand.");
            SchemaComment.OnColumn(migration, "CaseReport", "SubmittedUser", "Who recorded the report as submitted.");
            SchemaComment.OnColumn(migration, "CaseReport", "SubmittedDate", "UTC. When it was recorded as submitted.");
        }

        private static void CreateCaseReportApproval(Migration migration)
        {
            migration.Create.Table("CaseReportApproval")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseReportId").AsInt64().NotNullable()
                .WithColumn("ReportVersion").AsInt32().NotNullable()
                .WithColumn("DecisionId").AsInt16().NotNullable()
                .WithColumn("Note").AsString(1000).Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_CaseReportApproval_CaseReportId").OnTable("CaseReportApproval")
                .OnColumn("CaseReportId").Ascending();

            SchemaComment.OnTable(migration, "CaseReportApproval",
                "The second person's decision on a report version: approved, or rejected with a note. Never the author.");
            SchemaComment.OnColumn(migration, "CaseReportApproval", "CaseReportId",
                "The report the decision is about, matching CaseReport.Id.");
            SchemaComment.OnColumn(migration, "CaseReportApproval", "ReportVersion",
                "The version of the report that was decided.");
            SchemaComment.OnColumn(migration, "CaseReportApproval", "DecisionId",
                "Enumeration (CaseReportDecision): 1 Approved, 2 Rejected.");
            SchemaComment.OnColumn(migration, "CaseReportApproval", "Note", "The reason given with the decision.");
        }

        private static void CreateCaseReportFeedback(Migration migration)
        {
            migration.Create.Table("CaseReportFeedback")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseReportId").AsInt64().NotNullable()
                .WithColumn("ReportVersion").AsInt32().NotNullable()
                .WithColumn("KindId").AsInt16().NotNullable()
                .WithColumn("Message").AsString(2000).Nullable()
                .WithColumn("FieldPath").AsString(500).Nullable()
                .WithColumn("ReceivedDate").AsDateTime().NotNullable()
                .WithColumn("RecordedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_CaseReportFeedback_CaseReportId").OnTable("CaseReportFeedback")
                .OnColumn("CaseReportId").Ascending();

            SchemaComment.OnTable(migration, "CaseReportFeedback",
                "What the FIU said about a submitted report, recorded by hand: acknowledgement, rejection or a request for information.");
            SchemaComment.OnColumn(migration, "CaseReportFeedback", "CaseReportId",
                "The report the feedback is about, matching CaseReport.Id.");
            SchemaComment.OnColumn(migration, "CaseReportFeedback", "ReportVersion",
                "The version of the report the feedback is about.");
            SchemaComment.OnColumn(migration, "CaseReportFeedback", "KindId",
                "Enumeration (CaseReportFeedbackKind): 1 Acknowledged, 2 Rejected, 3 Information requested.");
            SchemaComment.OnColumn(migration, "CaseReportFeedback", "Message", "The FIU's message.");
            SchemaComment.OnColumn(migration, "CaseReportFeedback", "FieldPath",
                "The field the FIU said was wrong, when it said.");
            SchemaComment.OnColumn(migration, "CaseReportFeedback", "ReceivedDate", "UTC. When the FIU responded.");
            SchemaComment.OnColumn(migration, "CaseReportFeedback", "RecordedUser",
                "The user who recorded the feedback.");
        }

        private static void CreateCaseReportProfile(Migration migration)
        {
            migration.Create.Table("CaseReportProfile")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("Name").AsString(100).NotNullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("Description").AsString(500).Nullable()
                .WithColumn("TemplateXml").AsString().NotNullable()
                .WithColumn("SchemaDocumentsJson").AsString().NotNullable()
                .WithColumn("CodeListsJson").AsString().NotNullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_CaseReportProfile_Version").OnTable("CaseReportProfile")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("Name").Ascending().OnColumn("Version").Ascending()
                .WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseReportProfile",
                "How a regulatory report is built for one FIU: the template, the schema or schemas the FIU issued, and the code lists. Append only: each import is a new version and the highest version is current. Built and validated by the Jube.RegulatoryReport engine.");
            SchemaComment.OnColumn(migration, "CaseReportProfile", "TenantRegistryId",
                "The tenant the profile belongs to.");
            SchemaComment.OnColumn(migration, "CaseReportProfile", "Name",
                "The profile name, for example the FIU and report type.");
            SchemaComment.OnColumn(migration, "CaseReportProfile", "Version",
                "Starts at 1 and rises with each import; the highest is current.");
            SchemaComment.OnColumn(migration, "CaseReportProfile", "TemplateXml",
                "The report template with its jr: directives.");
            SchemaComment.OnColumn(migration, "CaseReportProfile", "SchemaDocumentsJson",
                "JSON object of file name to the XSD text the FIU issued.");
            SchemaComment.OnColumn(migration, "CaseReportProfile", "CodeListsJson",
                "JSON object of code list name to its value mappings.");
        }

        private static void CreateCaseReportVersion(Migration migration)
        {
            migration.Create.Table("CaseReportVersion")
                .WithColumn("Id").AsInt64().PrimaryKey().Identity()
                .WithColumn("CaseReportId").AsInt64().NotNullable()
                .WithColumn("Version").AsInt32().NotNullable()
                .WithColumn("SupersedesVersion").AsInt32().Nullable()
                .WithColumn("DataJson").AsString().NotNullable()
                .WithColumn("Xml").AsString().Nullable()
                .WithColumn("PayloadSha256").AsString(64).Nullable()
                .WithColumn("IssuesJson").AsString().Nullable()
                .WithColumn("CreatedUser").AsString().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable();

            migration.Create.Index("IX_CaseReportVersion_Version").OnTable("CaseReportVersion")
                .OnColumn("CaseReportId").Ascending().OnColumn("Version").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "CaseReportVersion",
                "One version of a report, append only. Holds the exact data given to the report engine, the hash of the XML it produced and the result of its last validation.");
            SchemaComment.OnColumn(migration, "CaseReportVersion", "CaseReportId",
                "The row this earlier state belongs to, matching CaseReport.Id.");
            SchemaComment.OnColumn(migration, "CaseReportVersion", "Version", "The version number, from 1.");
            SchemaComment.OnColumn(migration, "CaseReportVersion", "SupersedesVersion",
                "The earlier version this one corrects, when it follows an FIU rejection.");
            SchemaComment.OnColumn(migration, "CaseReportVersion", "DataJson",
                "JSON: the case facts, the narrative and the fields the analyst entered, as given to the engine.");
            SchemaComment.OnColumn(migration, "CaseReportVersion", "Xml",
                "The generated report XML, once validated. Kept here and not as a case file, because a case file hangs off a case note or research and so would reveal the report to everyone who can read the case.");
            SchemaComment.OnColumn(migration, "CaseReportVersion", "PayloadSha256",
                "SHA-256 of the generated XML, as stored and as downloaded.");
            SchemaComment.OnColumn(migration, "CaseReportVersion", "IssuesJson",
                "JSON list of the issues the last validation found, with data and element paths.");
        }
    }
}