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
        "An analyst-made link saying two cases are related, for example two accounts of one scam. Symmetrical: stored once with the lower case id first.")]
    [PrimaryKeyConstraint("PK_CaseLink")]
    [TableIndex("IX_CaseLink_High", ["CaseIdHigh"])]
    [TableIndex("IX_CaseLink_Pair", ["CaseIdLow", "CaseIdHigh"], Unique = true, Predicate = "\"Deleted\" = 0")]
    public class CaseLink
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The lower of the two linked case ids.")]
        [Key(1)]
        public int CaseIdLow { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The higher of the two linked case ids.")]
        [Key(2)]
        public int CaseIdHigh { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("Optional free text on why the cases are linked.")]
        [Key(3)]
        public string Reason { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [NotNull]
        [Key(4)]
        public string CreatedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(5)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "0 while the row is in use, 1 once it has been logically deleted. The application database role has no DELETE grant, so nothing in this table is ever removed physically except by erasure; every read filters on Deleted = 0.")]
        [Key(6)]
        public byte Deleted { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the row was logically deleted, in UTC.")]
        [Key(7)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the row, or the user or process that swept it.")]
        [Key(8)]
        public string DeletedUser { get; set; }
    }
}