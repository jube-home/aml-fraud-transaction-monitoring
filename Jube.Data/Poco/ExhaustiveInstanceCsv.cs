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
using Jube.Data.Repository.Interfaces;
using Jube.Data.Repository.Models;
using Jube.Data.Schema;
using LinqToDB;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [PrimaryKeyConstraint("PK_ExhaustiveInstanceCsv")]
    [ForeignKeyConstraint("FK_EICsv_TenantRegistry", ["TenantRegistryId"], "TenantRegistry", ["Id"])]
    [TableIndex("IX_EICsv_TenantRegistryId", ["TenantRegistryId"])]
    public class ExhaustiveInstanceCsv : IDatasetStore
    {
        [Column(Order = 5)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [Key(4)]
        public string FileName { get; set; }

        [Column(Order = 20)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(7)]
        public ExhaustiveCsvDelimiter? DelimiterId { get; set; }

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
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(256)")]
        [NotNull]
        [Key(3)]
        public string Name { get; set; }

        [Column(Order = 6)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(5)]
        public string ColumnsJson { get; set; }

        [Column(Order = 7)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(6)]
        public string ReportJson { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Obsolete(
            "Superseded by the instance Filter (Class Definition). Retained, unused, for Preservation compatibility.")]
        [Key(8)]
        public int? DependentColumnIndex { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(9)]
        public long RowCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(10)]
        public long SizeBytes { get; set; }

        [Column(Order = 11)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [Key(11)]
        public byte StatusId { get; set; }

        [Column(Order = 12)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(14)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [Nullable]
        [Key(15)]
        public int? Version { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? Deleted { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(256)")]
        [Nullable]
        [Key(17)]
        public string DeletedUser { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(18)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("integer")]
        [Nullable]
        [Key(19)]
        public int? ImportId { get; set; }
    }
}