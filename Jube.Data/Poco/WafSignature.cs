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
        "One web application firewall signature: the pattern, what it scans, how long it may spend matching, and whether a match drops the request or merely records it.")]
    [PrimaryKeyConstraint("PK_WafSignature")]
    public class WafSignature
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
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string Category { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Description { get; set; }

        [Column(Order = 5)]
        [ColumnType("text")]
        [Nullable]
        [Key(4)]
        public string Pattern { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? TargetScope { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? MatchTimeoutMilliseconds { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [Key(7)]
        public byte? Drop { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(8)]
        public byte? Active { get; set; }

        [Column(Order = 10)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [Key(10)]
        public string CreatedUser { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("text")]
        [Nullable]
        [Key(12)]
        public string UpdatedUser { get; set; }
    }
}