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
        "Configuration rows for the dynamic SQL table allow-list, naming a table and the permissions required to query it.")]
    [PrimaryKeyConstraint("PK_DynamicSqlTokens")]
    [TableIndex("IX_DynamicSqlTokens_TableName", ["TableName"], Unique = true)]
    public class DynamicSqlTokens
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
        [ColumnType("character varying(255)")]
        [NotNull]
        [Key(1)]
        public string TableName { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer[]")]
        [NotNull]
        [Key(2)]
        public int[] RequiredPermissions { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment(
            "Whether the entry participates at runtime. Nullable smallint, not a boolean: 1 is active, 0 is inactive, and NULL means it was never set and is treated as inactive. Independent of \"Deleted\" -- an active row can still be deleted, and a live row can be inactive.")]
        [Key(3)]
        public short Active { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string CreatedUser { get; set; }
    }
}