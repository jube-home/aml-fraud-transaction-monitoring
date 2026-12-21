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

    public static class SvirfdSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateEntityAnalysisModelSvirfd(migration);
            CreateEntityAnalysisModelSvirfdVersion(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("EntityAnalysisModelSvirfd_EntityAnalysisModelId_fkey")
                .FromTable("EntityAnalysisModelSvirfd").ForeignColumn("EntityAnalysisModelId")
                .ToTable("EntityAnalysisModel").PrimaryColumn("Id");
        }

        private static void CreateEntityAnalysisModelSvirfd(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelSvirfd")
                .WithColumn("Id").AsInt32().PrimaryKey("EntityAnalysisModelSvirfd_pkey").Identity()
                .WithColumn("EntityAnalysisModelId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("RequestXPathName").AsString().NotNullable()
                .WithColumn("ResponsePayload").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ReportTable").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Active").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Locked").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().NotNullable().WithDefaultValue(RawSql.Insert("gen_random_uuid()"))
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("Narrative").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_EntityAnalysisModelSvirfd_Model").OnTable("EntityAnalysisModelSvirfd")
                .OnColumn("EntityAnalysisModelId").Ascending().OnColumn("Deleted").Ascending();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_EntityAnalysisModelSvirfd_Name" ON "EntityAnalysisModelSvirfd" ("EntityAnalysisModelId", (lower("Name"))) WHERE COALESCE("Deleted", 0) = 0""");

            SchemaComment.OnTable(migration, "EntityAnalysisModelSvirfd",
                "An IP address field of a model that is looked up for IP intelligence (svirfd.com) at invocation: geolocation with its evidence and confidence, ASN and routing with RPKI, VPN, Tor and relay lists, cloud and connection type. The whole record is read as a typed object under Svirfd.{Name}.{Member} in every rule type, returned in the response when ResponsePayload is 1 and archived for the case journal when ReportTable is 1. The HTTP Adaptation twin for IP intelligence.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "EntityAnalysisModelId",
                "The model the Svirfd entry belongs to, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "Name",
                "The entry name used in rules as Svirfd.{Name}.{Member}; unique within the model, identifier-safe.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "RequestXPathName",
                "The model request XPath of data type IP (8) whose value is the address looked up.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "ResponsePayload",
                "When 1 the whole IP intelligence record is returned in the response JSON under Svirfd.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "ReportTable",
                "When 1 the record is written into the archive JSON under svirfd, which reporting, training and the case journal drift comparison read.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "ImportId",
                "The Preservation import that created the row, or that logically deleted it as the first step of replacing the configuration, so a rolled back or restored import can find what it touched. Null for a row neither created nor deleted by an import.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "Narrative",
                "When 1 the plain-English narrative is rendered onto the record at invocation, so it is returned in the response and archived with it.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfd", "Description",
                "Optional free text the user enters to describe what this Svirfd is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
        }

        private static void CreateEntityAnalysisModelSvirfdVersion(Migration migration)
        {
            migration.Create.Table("EntityAnalysisModelSvirfdVersion")
                .WithColumn("Id").AsInt32().PrimaryKey("EntityAnalysisModelSvirfdVersion_pkey").Identity()
                .WithColumn("EntityAnalysisModelSvirfdId").AsInt32().NotNullable()
                .WithColumn("EntityAnalysisModelId").AsInt32().NotNullable()
                .WithColumn("Name").AsString().NotNullable()
                .WithColumn("RequestXPathName").AsString().NotNullable()
                .WithColumn("ResponsePayload").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("ReportTable").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Active").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Locked").AsInt16().NotNullable().WithDefaultValue(0)
                .WithColumn("Version").AsInt32().Nullable()
                .WithColumn("Guid").AsGuid().Nullable()
                .WithColumn("CreatedDate").AsDateTime().Nullable()
                .WithColumn("CreatedUser").AsString().Nullable()
                .WithColumn("UpdatedDate").AsDateTime().Nullable()
                .WithColumn("UpdatedUser").AsString().Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable()
                .WithColumn("DeletedUser").AsString().Nullable()
                .WithColumn("Narrative").AsInt16().NotNullable().WithDefaultValue(1)
                .WithColumn("Description").AsString(500).Nullable();

            migration.Create.Index("IX_EntityAnalysisModelSvirfdVersion_Parent")
                .OnTable("EntityAnalysisModelSvirfdVersion")
                .OnColumn("EntityAnalysisModelSvirfdId").Ascending();

            SchemaComment.OnTable(migration, "EntityAnalysisModelSvirfdVersion",
                "Version history of EntityAnalysisModelSvirfd, one row per saved change.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "EntityAnalysisModelSvirfdId",
                "The row this earlier state belongs to, matching EntityAnalysisModelSvirfd.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "EntityAnalysisModelId",
                "The model the Svirfd entry belongs to, matching EntityAnalysisModel.Id.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "Name",
                "The entry name used in rules as Svirfd.{Name}.{Member}; unique within the model, identifier-safe.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "RequestXPathName",
                "The model request XPath of data type IP (8) whose value is the address looked up.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "ResponsePayload",
                "When 1 the whole IP intelligence record is returned in the response JSON under Svirfd.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "ReportTable",
                "When 1 the record is written into the archive JSON under svirfd, which reporting, training and the case journal drift comparison read.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "Narrative",
                "When 1 the plain-English narrative is rendered onto the record at invocation, so it is returned in the response and archived with it.");
            SchemaComment.OnColumn(migration, "EntityAnalysisModelSvirfdVersion", "Description",
                "The Description the Svirfd carried at the moment this superseded version was copied out of the live row in EntityAnalysisModelSvirfd.");
        }
    }
}