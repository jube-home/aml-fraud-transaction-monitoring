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
        "The bytes of an uploaded Exhaustive training dataset, held only while its upload is pending or running. When the upload ends the content is emptied and the row is kept.")]
    [PrimaryKeyConstraint("PK_ExhaustiveInstanceDatasetUploadFile")]
    [ForeignKeyConstraint("FK_EIDUFile_Upload", ["ExhaustiveInstanceDatasetUploadId"],
        "ExhaustiveInstanceDatasetUpload", ["Id"])]
    [TableIndex("IX_EIDUFile_UploadId", ["ExhaustiveInstanceDatasetUploadId"], Unique = true)]
    public class ExhaustiveInstanceDatasetUploadFile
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
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The upload the bytes belong to, matching ExhaustiveInstanceDatasetUpload.Id.")]
        [Key(1)]
        public int ExhaustiveInstanceDatasetUploadId { get; set; }

        [Column(Order = 3)]
        [ColumnType("bytea")]
        [NotNull]
        [ColumnComment("The upload as it was received, or nothing once it has been read.")]
        [Key(2)]
        public byte[] Content { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the upload was received.")]
        [Key(3)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 once the upload the bytes belong to has been logically deleted, in which case the content is emptied in the same statement because bytes are not kept for a deleted upload; null or 0 while it is live.")]
        [Key(4)]
        public byte? Deleted { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the upload the bytes belong to.")]
        [Key(5)]
        public string DeletedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the upload the bytes belong to was logically deleted.")]
        [Key(6)]
        public DateTime? DeletedDate { get; set; }
    }
}