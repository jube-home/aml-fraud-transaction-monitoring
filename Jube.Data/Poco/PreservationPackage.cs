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

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One row for each Preservation package held for a background job, either uploaded in pieces to be previewed or imported, or produced by an export to be downloaded in pieces. The bytes are in PreservationPackageChunk and are emptied when the package is no longer needed or expires.")]
    [PrimaryKeyConstraint("PK_PreservationPackage")]
    [ForeignKeyConstraint("FK_PreservationPackage_TenantRegistry", ["TenantRegistryId"], "TenantRegistry", ["Id"])]
    [TableIndex("IX_PreservationPackage_Guid", ["Guid"], Unique = true, Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    [TableIndex("IX_PreservationPackage_TenantRegistryId_StatusId", ["TenantRegistryId", "StatusId"])]
    [TableIndex("IX_PreservationPackage_StatusId_ExpiryDate", ["StatusId", "ExpiryDate"])]
    public class PreservationPackage
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The public identity of the package.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the package belongs to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (PreservationPackageSource): 1 Upload, sent by a user; 2 Export, produced by an export job.")]
        [Key(3)]
        public byte PreservationPackageSourceId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (PreservationPackageStatus): 1 Receiving, pieces are still arriving; 2 Complete; 3 Emptied, the content has been removed and the rows are kept.")]
        [Key(4)]
        public byte StatusId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("The final segment of the file name, for information only; it is never used as a path.")]
        [Key(5)]
        public string FileName { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The declared size of an uploaded package or the size of an exported one, in bytes.")]
        [Key(6)]
        public long SizeBytes { get; set; }

        [Column(Order = 8)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The number of bytes stored so far.")]
        [Key(7)]
        public long ReceivedBytes { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The piece size fixed when the package was created, in bytes.")]
        [Key(8)]
        public int ChunkBytes { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of pieces the package is made of.")]
        [Key(9)]
        public int ChunkCount { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The number of pieces stored, which is also the next piece sequence expected.")]
        [Key(10)]
        public int ReceivedChunks { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment("The user who created the package; only this user may add to, read or delete it.")]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the package was created.")]
        [Key(12)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the last piece was confirmed.")]
        [Key(13)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the content of the package is emptied if it has not been emptied before.")]
        [Key(14)]
        public DateTime ExpiryDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 once the package has been logically deleted; null or 0 while it is live. The application database role has no DELETE grant, so a row is never removed physically by the application.")]
        [Key(15)]
        public byte? Deleted { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the package.")]
        [Key(16)]
        public string DeletedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the package was logically deleted.")]
        [Key(17)]
        public DateTime? DeletedDate { get; set; }
    }
}