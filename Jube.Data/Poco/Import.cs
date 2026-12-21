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
        "One configuration import, holding the bytes imported and the export they came from, with the error if it failed.")]
    [PrimaryKeyConstraint("PK_Import")]
    [ForeignKeyConstraint("FK_Import_TenantRegistryId_TenantRegistry_Id", ["TenantRegistryId"], "TenantRegistry",
        ["Id"])]
    [TableIndex("IX_Import_Guid", ["Guid"])]
    public class Import
    {
        [Column("Id", Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 3)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("bytea")]
        [Nullable]
        [Key(3)]
        public byte[] Bytes { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(4)]
        public byte? InError { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string ErrorStack { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string CreatedUser { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? ExportVersion { get; set; }

        [Column(Order = 11)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(10)]
        public Guid ExportGuid { get; set; }
    }
}