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
        "One row a sanction import could not accept, with the raw data and the reason, so a bad source file can be diagnosed without rerunning it.")]
    [PrimaryKeyConstraint("PK_SanctionEntryRejection")]
    [ForeignKeyConstraint("FK_SanctionEntryRejection_SanctionEntryImportId_SanctionEntryIm", ["SanctionEntryImportId"],
        "SanctionEntryImport", ["Id"])]
    [ForeignKeyConstraint("FK_SanctionEntryRejection_SanctionEntrySourceId_SanctionEntrySo", ["SanctionEntrySourceId"],
        "SanctionEntrySource", ["Id"])]
    [TableIndex("IX_SanctionEntryRejection_SanctionEntryImportId", ["SanctionEntryImportId"])]
    public class SanctionEntryRejection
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
        public int? SanctionEntryImportId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? SanctionEntrySourceId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? RowNumber { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string RawData { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? ReasonId { get; set; }
    }
}