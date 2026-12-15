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
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One row for each file or JSON body uploaded as an Exhaustive training dataset. The upload is stored and queued by the request, and a background job reads it into a dataset; this row carries the status and outcome of that reading.")]
    [PrimaryKeyConstraint("PK_ExhaustiveInstanceDatasetUpload")]
    [ForeignKeyConstraint("FK_EIDU_TenantRegistry", ["TenantRegistryId"], "TenantRegistry", ["Id"])]
    [TableIndex("IX_EIDU_Guid", ["Guid"], Unique = true, Predicate = "COALESCE(\"Deleted\", 0) = 0")]
    [TableIndex("IX_EIDU_StatusId", ["StatusId"])]
    [TableIndex("IX_EIDU_TenantRegistryId_StatusId", ["TenantRegistryId", "StatusId"])]
    public class ExhaustiveInstanceDatasetUpload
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
        [ColumnComment("The public identity of the upload, used to follow it.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the upload and its dataset belong to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (DatasetKind): 0 Csv, the dataset is stored in ExhaustiveInstanceCsv; 1 Json, the dataset is stored in ExhaustiveInstanceJson.")]
        [Key(3)]
        public DatasetKind DatasetKindId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [ColumnComment(
            "The display name asked for. The dataset takes this name, with a numbered suffix when another dataset has taken it in the meantime.")]
        [Key(4)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment(
            "The file name of a CSV upload, reduced to its final path segment, or the source label of a JSON upload.")]
        [Key(5)]
        public string Source { get; set; }

        [Column(Order = 7)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The number of bytes received.")]
        [Key(6)]
        public long SizeBytes { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (ExhaustiveInstanceDatasetUploadStatus): 1 Pending, stored and waiting to be read; 2 Running; 3 Succeeded, the dataset exists and awaits its mapping; 4 Rejected, the content failed validation and no dataset was stored; 5 Failed, the reading could not be completed.")]
        [Key(7)]
        public byte StatusId { get; set; }

        [Column(Order = 9)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnComment("For a rejected upload, the validation errors and warnings as JSON.")]
        [DataType(DataType.BinaryJson)]
        [Key(8)]
        public string ReportJson { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("For a failed upload, a plain sentence saying why. Never database error text.")]
        [Key(9)]
        public string ErrorMessage { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("For a succeeded upload, the Id of the dataset in the store named by DatasetKindId.")]
        [Key(10)]
        public int? DatasetId { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("The user who uploaded, who becomes the creator of the dataset.")]
        [Key(11)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the upload was received.")]
        [Key(12)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When a node began reading the upload.")]
        [Key(13)]
        public DateTime? StartDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the reading ended, whatever the outcome.")]
        [Key(14)]
        public DateTime? EndDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. The last time the node reading the upload reported progress; a running upload whose heartbeat is old is failed as stale.")]
        [Key(15)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The node that claimed the upload to read it.")]
        [Key(16)]
        public string ClaimedBy { get; set; }

        [Column(Order = 18)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 once the upload has been logically deleted, which a Preservation import does to every upload the tenant held before it restores the uploads the package carries; null or 0 while it is live. The application database role has no DELETE grant, so an upload is never removed physically by the application.")]
        [Key(17)]
        public byte? Deleted { get; set; }

        [Column(Order = 19)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the upload.")]
        [Key(18)]
        public string DeletedUser { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the upload was logically deleted.")]
        [Key(19)]
        public DateTime? DeletedDate { get; set; }
    }
}