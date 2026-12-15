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
        "One sanction list entry, with the element value that is screened against, the reference it came from and the payload behind it, hashed so a reimport can tell an unchanged entry from a new one.")]
    [PrimaryKeyConstraint("PK_SanctionEntry")]
    [ForeignKeyConstraint("FK_SanctionEntry_SanctionEntrySourceId_SanctionEntrySource_Id", ["SanctionEntrySourceId"],
        "SanctionEntrySource", ["Id"])]
    [TableIndex("IX_SanctionEntry_SanctionEntrySourceId", ["SanctionEntrySourceId"])]
    [TableIndex("IX_SanctionEntry_SanctionEntrySourceId_SanctionEntryHash",
        ["SanctionEntrySourceId", "SanctionEntryHash"])]
    public class SanctionEntry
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
        [ColumnType("text")]
        [Nullable]
        [Key(1)]
        public string SanctionEntryElementValue { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? SanctionEntrySourceId { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string SanctionEntryReference { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string SanctionPayload { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Upper case hexadecimal SHA-256 of the source id, element value and reference joined without a separator. An import matches entries it already holds by this value.")]
        [Key(6)]
        public string SanctionEntryHash { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string CreatedUser { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(8)]
        public byte? Deleted { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string DeletedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The SanctionEntryImport in which this entry was last inserted or revived. Entries changed after the last rescreen are the ones rescreened.")]
        [Key(11)]
        public int? LastImportId { get; set; }
    }
}