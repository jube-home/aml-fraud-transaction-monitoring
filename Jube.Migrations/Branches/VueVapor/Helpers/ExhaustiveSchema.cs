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

    public static class ExhaustiveSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreateExhaustiveInstanceDatasetUpload(migration);
            CreateExhaustiveInstanceDatasetUploadFile(migration);
        }

        public static void AlterTables(Migration migration)
        {
            AlterExhaustiveSearchInstance(migration);
            AlterExhaustiveSearchInstanceVersion(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_EIDU_TenantRegistry").FromTable("ExhaustiveInstanceDatasetUpload")
                .ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_EIDUFile_Upload").FromTable("ExhaustiveInstanceDatasetUploadFile")
                .ForeignColumn("ExhaustiveInstanceDatasetUploadId")
                .ToTable("ExhaustiveInstanceDatasetUpload").PrimaryColumn("Id");
        }

        private static void CreateExhaustiveInstanceDatasetUpload(Migration migration)
        {
            migration.Create.Table("ExhaustiveInstanceDatasetUpload")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("DatasetKindId").AsInt16().NotNullable()
                .WithColumn("Name").AsString(256).NotNullable()
                .WithColumn("Source").AsString(256).Nullable()
                .WithColumn("SizeBytes").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("ReportJson").AsCustom("jsonb").Nullable()
                .WithColumn("ErrorMessage").AsString(256).Nullable()
                .WithColumn("DatasetId").AsInt32().Nullable()
                .WithColumn("CreatedUser").AsString(256).Nullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StartDate").AsDateTime().Nullable()
                .WithColumn("EndDate").AsDateTime().Nullable()
                .WithColumn("HeartbeatDate").AsDateTime().Nullable()
                .WithColumn("ClaimedBy").AsString(450).Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString(256).Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_EIDU_Guid" ON "ExhaustiveInstanceDatasetUpload" ("Guid") WHERE COALESCE("Deleted", 0) = 0""");

            migration.Create.Index("IX_EIDU_StatusId").OnTable("ExhaustiveInstanceDatasetUpload").OnColumn("StatusId")
                .Ascending();

            migration.Create.Index("IX_EIDU_TenantRegistryId_StatusId").OnTable("ExhaustiveInstanceDatasetUpload")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("StatusId").Ascending();

            SchemaComment.OnTable(migration, "ExhaustiveInstanceDatasetUpload",
                "One row for each file or JSON body uploaded as an Exhaustive training dataset. The upload is stored and queued by the request, and a background job reads it into a dataset; this row carries the status and outcome of that reading.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "Guid",
                "The public identity of the upload, used to follow it.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "TenantRegistryId",
                "The tenant the upload and its dataset belong to.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "DatasetKindId",
                "Enumeration (DatasetKind): 0 Csv, the dataset is stored in ExhaustiveInstanceCsv; 1 Json, the dataset is stored in ExhaustiveInstanceJson.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "Name",
                "The display name asked for. The dataset takes this name, with a numbered suffix when another dataset has taken it in the meantime.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "Source",
                "The file name of a CSV upload, reduced to its final path segment, or the source label of a JSON upload.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "SizeBytes",
                "The number of bytes received.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "StatusId",
                "Enumeration (ExhaustiveInstanceDatasetUploadStatus): 1 Pending, stored and waiting to be read; 2 Running; 3 Succeeded, the dataset exists and awaits its mapping; 4 Rejected, the content failed validation and no dataset was stored; 5 Failed, the reading could not be completed.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "ReportJson",
                "For a rejected upload, the validation errors and warnings as JSON.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "ErrorMessage",
                "For a failed upload, a plain sentence saying why. Never database error text.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "DatasetId",
                "For a succeeded upload, the Id of the dataset in the store named by DatasetKindId.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "CreatedUser",
                "The user who uploaded, who becomes the creator of the dataset.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "CreatedDate",
                "UTC. When the upload was received.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "StartDate",
                "UTC. When a node began reading the upload.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "EndDate",
                "UTC. When the reading ended, whatever the outcome.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "HeartbeatDate",
                "UTC. The last time the node reading the upload reported progress; a running upload whose heartbeat is old is failed as stale.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "ClaimedBy",
                "The node that claimed the upload to read it.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "Deleted",
                "1 once the upload has been logically deleted, which a Preservation import does to every upload the tenant held before it restores the uploads the package carries; null or 0 while it is live. The application database role has no DELETE grant, so an upload is never removed physically by the application.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "DeletedUser",
                "The user who logically deleted the upload.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUpload", "DeletedDate",
                "UTC. When the upload was logically deleted.");
        }

        private static void CreateExhaustiveInstanceDatasetUploadFile(Migration migration)
        {
            migration.Create.Table("ExhaustiveInstanceDatasetUploadFile")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("ExhaustiveInstanceDatasetUploadId").AsInt32().NotNullable()
                .WithColumn("Content").AsBinary().NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString(256).Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_EIDUFile_UploadId").OnTable("ExhaustiveInstanceDatasetUploadFile")
                .OnColumn("ExhaustiveInstanceDatasetUploadId").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "ExhaustiveInstanceDatasetUploadFile",
                "The bytes of an uploaded Exhaustive training dataset, held only while its upload is pending or running. When the upload ends the content is emptied and the row is kept.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUploadFile",
                "ExhaustiveInstanceDatasetUploadId",
                "The upload the bytes belong to, matching ExhaustiveInstanceDatasetUpload.Id.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUploadFile", "Content",
                "The upload as it was received, or nothing once it has been read.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUploadFile", "CreatedDate",
                "UTC. When the upload was received.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUploadFile", "Deleted",
                "1 once the upload the bytes belong to has been logically deleted, in which case the content is emptied in the same statement because bytes are not kept for a deleted upload; null or 0 while it is live.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUploadFile", "DeletedUser",
                "The user who logically deleted the upload the bytes belong to.");
            SchemaComment.OnColumn(migration, "ExhaustiveInstanceDatasetUploadFile", "DeletedDate",
                "UTC. When the upload the bytes belong to was logically deleted.");
        }

        private static void AlterExhaustiveSearchInstance(Migration migration)
        {
            migration.Alter.Table("ExhaustiveSearchInstance")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("MonitoringThreshold").AsDouble().Nullable();

            SchemaComment.OnColumn(migration, "ExhaustiveSearchInstance", "Description",
                "Optional free text the user enters to describe what this Exhaustive Search Instance is for, up to 500 characters. Shown to investigators in the form and returned to Ask Jooby tools. NULL when the user has not entered one.");
            SchemaComment.OnColumn(migration, "ExhaustiveSearchInstance", "MonitoringThreshold",
                "The score at or above which this Exhaustive Adaptation's score counts as a breach in monitoring and in ThresholdBreach. Null means 0.5. A change is a new version and applies once approved.");
        }

        private static void AlterExhaustiveSearchInstanceVersion(Migration migration)
        {
            migration.Alter.Table("ExhaustiveSearchInstanceVersion")
                .AddColumn("Description").AsString(500).Nullable()
                .AddColumn("AnomalyReportJson").AsString().Nullable()
                .AddColumn("BaseRate").AsDouble().Nullable()
                .AddColumn("Bootstrap").AsInt16().Nullable()
                .AddColumn("BootstrapMethod").AsString(64).Nullable()
                .AddColumn("BootstrapRowsAdded").AsInt32().Nullable()
                .AddColumn("BootstrapTo").AsInt32().Nullable()
                .AddColumn("BootstrapWeightFactor").AsDouble().Nullable()
                .AddColumn("CalibrationMethodId").AsInt16().Nullable()
                .AddColumn("CategoricalOptionsJson").AsString().Nullable()
                .AddColumn("ChallengerModelBaseProbability").AsDouble().Nullable()
                .AddColumn("DataSourceId").AsInt16().Nullable()
                .AddColumn("ExhaustiveInstanceCsvId").AsInt32().Nullable()
                .AddColumn("ExhaustiveInstanceJsonId").AsInt32().Nullable()
                .AddColumn("MonitoringThreshold").AsDouble().Nullable();

            SchemaComment.OnColumn(migration, "ExhaustiveSearchInstanceVersion", "Description",
                "The Description the Exhaustive Search Instance carried at the moment this superseded version was copied out of the live row in ExhaustiveSearchInstance.");
            SchemaComment.OnColumn(migration, "ExhaustiveSearchInstanceVersion", "MonitoringThreshold",
                "The monitoring threshold of this version.");
        }
    }
}