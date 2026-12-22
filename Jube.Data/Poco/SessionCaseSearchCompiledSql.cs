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
        "A case search compiled from the builder's JSON into the SQL actually executed, split into its select, where and order clauses and cached against the filter it came from. Rebuild marks one that must be compiled again.")]
    [PrimaryKeyConstraint("PK_SessionCaseSearchCompiledSql")]
    [TableIndex("IX_SessionCaseSearchCompiledSql_CaseWorkflowGuid", ["CaseWorkflowGuid"])]
    [TableIndex("IX_SessionCaseSearchCompiledSql_Guid", ["Guid"], Unique = true)]
    public class SessionCaseSearchCompiledSql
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
        [Nullable]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(2)]
        public string FilterJson { get; set; }

        [Column(Order = 4)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(3)]
        public string FilterTokens { get; set; }

        [Column(Order = 5)]
        [ColumnType("jsonb")]
        [Nullable]
        [DataType(DataType.BinaryJson)]
        [Key(4)]
        public string SelectJson { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string FilterSql { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string SelectSqlSearch { get; set; }

        [Column(Order = 12)]
        [ColumnType("text")]
        [Nullable]
        [Key(7)]
        public string SelectSqlDisplay { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string WhereSql { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [Key(9)]
        public string OrderSql { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(10)]
        public byte? Prepared { get; set; }

        [Column(Order = 8)]
        [ColumnType("text")]
        [Nullable]
        [Key(11)]
        public string Error { get; set; }

        [Column(Order = 18)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(12)]
        public Guid CaseWorkflowGuid { get; set; }

        [Column(Order = 15)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(13)]
        public Guid? CaseWorkflowFilterGuid { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [Key(14)]
        public string CreatedUser { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(15)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(16)]
        public byte? Rebuild { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(17)]
        public DateTime? RebuildDate { get; set; }
    }
}