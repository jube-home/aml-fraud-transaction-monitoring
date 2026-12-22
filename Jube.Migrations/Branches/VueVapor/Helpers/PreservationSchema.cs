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

    public static class PreservationSchema
    {
        public static void CreateTables(Migration migration)
        {
            CreatePreservationOperation(migration);
            CreatePreservationPackage(migration);
            CreatePreservationPackageChunk(migration);
        }

        public static void AddForeignKeys(Migration migration)
        {
            migration.Create.ForeignKey("FK_PreservationOperation_PreservationPackage")
                .FromTable("PreservationOperation").ForeignColumn("PreservationPackageId")
                .ToTable("PreservationPackage").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_PreservationOperation_TenantRegistry").FromTable("PreservationOperation")
                .ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_PreservationPackage_TenantRegistry").FromTable("PreservationPackage")
                .ForeignColumn("TenantRegistryId")
                .ToTable("TenantRegistry").PrimaryColumn("Id");

            migration.Create.ForeignKey("FK_PreservationPackageChunk_PreservationPackage")
                .FromTable("PreservationPackageChunk").ForeignColumn("PreservationPackageId")
                .ToTable("PreservationPackage").PrimaryColumn("Id");
        }

        private static void CreatePreservationOperation(Migration migration)
        {
            migration.Create.Table("PreservationOperation")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("PreservationOperationKindId").AsInt16().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("PreservationPackageId").AsInt32().Nullable()
                .WithColumn("OptionsJson").AsCustom("jsonb").Nullable()
                .WithColumn("ProtectedKey").AsString().Nullable()
                .WithColumn("Culture").AsString(32).Nullable()
                .WithColumn("ResultJson").AsCustom("jsonb").Nullable()
                .WithColumn("ErrorMessage").AsString(256).Nullable()
                .WithColumn("CancelRequested").AsInt16().Nullable()
                .WithColumn("ImportId").AsInt32().Nullable()
                .WithColumn("ExportId").AsInt32().Nullable()
                .WithColumn("CreatedUser").AsString(256).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("StartDate").AsDateTime().Nullable()
                .WithColumn("EndDate").AsDateTime().Nullable()
                .WithColumn("HeartbeatDate").AsDateTime().Nullable()
                .WithColumn("ClaimedBy").AsString(450).Nullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString(256).Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_PreservationOperation_Guid" ON "PreservationOperation" ("Guid") WHERE COALESCE("Deleted", 0) = 0""");

            migration.Create.Index("IX_PreservationOperation_StatusId").OnTable("PreservationOperation")
                .OnColumn("StatusId").Ascending();

            migration.Create.Index("IX_PreservationOperation_TenantRegistryId_StatusId")
                .OnTable("PreservationOperation")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("StatusId").Ascending();

            SchemaComment.OnTable(migration, "PreservationOperation",
                "One row for each Preservation import preview, import or export run as a background job, carrying its status and outcome. The password is never stored; the key of the one package is held wrapped only while the operation is pending or running.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "Guid", "The public identity of the operation.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "TenantRegistryId",
                "The tenant the operation acts on.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "PreservationOperationKindId",
                "Enumeration (PreservationOperationKind): 1 ImportPreview; 2 Import; 3 Export.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "StatusId",
                "Enumeration (PreservationOperationStatus): 1 Pending; 2 Running; 3 Succeeded; 4 Rejected, the package or the request was refused and nothing changed; 5 Failed, it could not be completed; 6 Cancelled.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "PreservationPackageId",
                "The uploaded package that is read, or the package an export produced, matching PreservationPackage.Id.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "OptionsJson",
                "The options of the operation: whether invalid process definitions are skipped, or the export switches and the package header. Never a password.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "ProtectedKey",
                "The key of the one package, wrapped under a server secret and bound to this operation. Empty as soon as the operation is no longer pending or running.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "Culture",
                "The language of the user who started the operation, in which its sentences are written.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "ResultJson",
                "The result of a succeeded operation, or the refusal of a rejected one.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "ErrorMessage",
                "For a failed operation, a plain sentence saying why. Never database error text.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "CancelRequested",
                "1 when the user has asked a running operation to stop.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "ImportId",
                "The Import row the operation wrote, matching Import.Id, when there is one.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "ExportId",
                "The Export row the operation wrote, matching Export.Id, when there is one.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "CreatedUser",
                "The user who started the operation, as whom it runs.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "CreatedDate",
                "UTC. When the operation was started.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "StartDate",
                "UTC. When a node began the operation.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "EndDate",
                "UTC. When the operation ended, whatever the outcome.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "HeartbeatDate",
                "UTC. The last time the node running the operation reported that it was alive; a running operation whose heartbeat is old is failed as stale.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "ClaimedBy",
                "The node that claimed the operation.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "Deleted",
                "1 once the operation has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "DeletedUser",
                "The user who logically deleted the operation.");
            SchemaComment.OnColumn(migration, "PreservationOperation", "DeletedDate",
                "UTC. When the operation was logically deleted.");
        }

        private static void CreatePreservationPackage(Migration migration)
        {
            migration.Create.Table("PreservationPackage")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("Guid").AsGuid().NotNullable()
                .WithColumn("TenantRegistryId").AsInt32().NotNullable()
                .WithColumn("PreservationPackageSourceId").AsInt16().NotNullable()
                .WithColumn("StatusId").AsInt16().NotNullable()
                .WithColumn("FileName").AsString(256).Nullable()
                .WithColumn("SizeBytes").AsInt64().NotNullable()
                .WithColumn("ReceivedBytes").AsInt64().NotNullable().WithDefaultValue(0)
                .WithColumn("ChunkBytes").AsInt32().NotNullable()
                .WithColumn("ChunkCount").AsInt32().NotNullable()
                .WithColumn("ReceivedChunks").AsInt32().NotNullable().WithDefaultValue(0)
                .WithColumn("CreatedUser").AsString(256).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("CompletedDate").AsDateTime().Nullable()
                .WithColumn("ExpiryDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString(256).Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Execute.Sql(
                """CREATE UNIQUE INDEX "IX_PreservationPackage_Guid" ON "PreservationPackage" ("Guid") WHERE COALESCE("Deleted", 0) = 0""");

            migration.Create.Index("IX_PreservationPackage_StatusId_ExpiryDate").OnTable("PreservationPackage")
                .OnColumn("StatusId").Ascending().OnColumn("ExpiryDate").Ascending();

            migration.Create.Index("IX_PreservationPackage_TenantRegistryId_StatusId").OnTable("PreservationPackage")
                .OnColumn("TenantRegistryId").Ascending().OnColumn("StatusId").Ascending();

            SchemaComment.OnTable(migration, "PreservationPackage",
                "One row for each Preservation package held for a background job, either uploaded in pieces to be previewed or imported, or produced by an export to be downloaded in pieces. The bytes are in PreservationPackageChunk and are emptied when the package is no longer needed or expires.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "Guid", "The public identity of the package.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "TenantRegistryId",
                "The tenant the package belongs to.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "PreservationPackageSourceId",
                "Enumeration (PreservationPackageSource): 1 Upload, sent by a user; 2 Export, produced by an export job.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "StatusId",
                "Enumeration (PreservationPackageStatus): 1 Receiving, pieces are still arriving; 2 Complete; 3 Emptied, the content has been removed and the rows are kept.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "FileName",
                "The final segment of the file name, for information only; it is never used as a path.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "SizeBytes",
                "The declared size of an uploaded package or the size of an exported one, in bytes.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "ReceivedBytes",
                "The number of bytes stored so far.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "ChunkBytes",
                "The piece size fixed when the package was created, in bytes.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "ChunkCount",
                "The number of pieces the package is made of.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "ReceivedChunks",
                "The number of pieces stored, which is also the next piece sequence expected.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "CreatedUser",
                "The user who created the package; only this user may add to, read or delete it.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "CreatedDate",
                "UTC. When the package was created.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "CompletedDate",
                "UTC. When the last piece was confirmed.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "ExpiryDate",
                "UTC. When the content of the package is emptied if it has not been emptied before.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "Deleted",
                "1 once the package has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "DeletedUser",
                "The user who logically deleted the package.");
            SchemaComment.OnColumn(migration, "PreservationPackage", "DeletedDate",
                "UTC. When the package was logically deleted.");
        }

        private static void CreatePreservationPackageChunk(Migration migration)
        {
            migration.Create.Table("PreservationPackageChunk")
                .WithColumn("Id").AsInt32().PrimaryKey().Identity()
                .WithColumn("PreservationPackageId").AsInt32().NotNullable()
                .WithColumn("Sequence").AsInt32().NotNullable()
                .WithColumn("Content").AsBinary().NotNullable()
                .WithColumn("SizeBytes").AsInt32().NotNullable()
                .WithColumn("Sha256").AsString(64).NotNullable()
                .WithColumn("CreatedDate").AsDateTime().NotNullable()
                .WithColumn("Deleted").AsInt16().Nullable()
                .WithColumn("DeletedUser").AsString(256).Nullable()
                .WithColumn("DeletedDate").AsDateTime().Nullable();

            migration.Create.Index("IX_PreservationPackageChunk_PackageId_Sequence").OnTable("PreservationPackageChunk")
                .OnColumn("PreservationPackageId").Ascending().OnColumn("Sequence").Ascending().WithOptions().Unique();

            SchemaComment.OnTable(migration, "PreservationPackageChunk",
                "The bytes of a Preservation package, one row for each piece. The content is the encrypted package exactly as it travels and is emptied when the package is emptied.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "PreservationPackageId",
                "The package the piece belongs to, matching PreservationPackage.Id.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "Sequence",
                "The position of the piece in the package, from 0.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "Content",
                "The bytes of the piece, or nothing once the package has been emptied.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "SizeBytes",
                "The length of the piece when it was stored.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "Sha256",
                "The SHA-256 hash of the piece as lower case hexadecimal, so that a repeated send of the same piece is recognised.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "CreatedDate",
                "UTC. When the piece was stored.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "Deleted",
                "1 once the piece has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "DeletedUser",
                "The user who logically deleted the piece.");
            SchemaComment.OnColumn(migration, "PreservationPackageChunk", "DeletedDate",
                "UTC. When the piece was logically deleted.");
        }
    }
}