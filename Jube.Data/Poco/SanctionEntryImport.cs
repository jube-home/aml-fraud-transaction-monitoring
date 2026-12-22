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
        "One import of a sanction source, counting what was inserted, revived, left unchanged, removed and rejected, with the error if it failed.")]
    [PrimaryKeyConstraint("PK_SanctionEntryImport")]
    [ForeignKeyConstraint("FK_SanctionEntryImport_SanctionEntrySourceId_SanctionEntrySourc", ["SanctionEntrySourceId"],
        "SanctionEntrySource", ["Id"])]
    [TableIndex("IX_SanctionEntryImport_Guid", ["Guid"])]
    [TableIndex("IX_SanctionEntryImport_SanctionEntrySourceId", ["SanctionEntrySourceId"])]
    [TableIndex("IX_SanctionEntryImport_StatusId", ["StatusId"])]
    public class SanctionEntryImport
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
        [Nullable]
        [Key(1)]
        public int? SanctionEntrySourceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? StartDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? EndDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? TotalRows { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? InsertedCount { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? RevivedCount { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? UnchangedCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? RemovedCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? RejectedCount { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(10)]
        public byte? Successful { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string ErrorMessage { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("The public identity of the import.")]
        [Key(14)]
        public Guid? Guid { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (SanctionEntryImportStatus): 1 Pending, an uploaded file waiting to be imported; 2 Running; 3 Succeeded; 4 Failed. Successful is 1 only for a status of 3.")]
        [Key(15)]
        public short? StatusId { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(260)")]
        [Nullable]
        [ColumnComment("The name of the uploaded file. Empty for a list downloaded by the sanctions loader.")]
        [Key(16)]
        public string FileName { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. The last time the node importing an uploaded file reported progress; a running upload whose heartbeat is old is failed as stale.")]
        [Key(17)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment(
            "The node that claimed an uploaded file to import it. Empty for a list downloaded by the sanctions loader.")]
        [Key(18)]
        public string ClaimedBy { get; set; }
    }
}