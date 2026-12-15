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

#nullable disable

using System;
using Jube.Data.Schema;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Fixtures
{
    [Table]
    [PrimaryKeyConstraint("PK_RtIndexes")]
    [TableIndex("IX_RtIndexes_Created_Desc", ["Created DESC", "Id"], Comment = "it's \"quoted\" {{ and\nnewline")]
    [TableIndex("UX_RtIndexes_Name", ["Name"], Unique = true, Include = ["Created"],
        Predicate = "\"Deleted\" = 0 AND \"Name\" <> 'a)b'")]
    [TableIndex("IX_RtIndexes_Lower_Trgm", ["(lower(\"Name\")) gin_trgm_ops"], Method = "gin")]
    [TableIndex("IX_RtIndexes_Doc", ["Doc jsonb_path_ops"], Method = "gin")]
    [TableIndex("IX_RtIndexes_Vec", ["Vec vector_cosine_ops"], Method = "hnsw")]
    [TableIndex("IX_RtIndexes_Nulls", ["Created NULLS FIRST", "Name DESC NULLS LAST"])]
    [TableIndex("IX_RtIndexes_Collate", ["Name COLLATE C"])]
    [TableIndex("IX_RtIndexes_Weird", ["\"Weird Col\""])]
    [TableIndex("IX_RtIndexes_Expression", ["(\"Doc\" ->> 'a')", "((\"Id\" + 1)::bigint) DESC"])]
    [TableIndex("UX_RtIndexes_NullsNotDistinct", ["Name"], Unique = true, NullsNotDistinct = true)]
    public class RtIndexes
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [PrimaryKey]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        public string Name { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        public DateTime? Created { get; set; }

        [Column(Order = 4)]
        [ColumnType("jsonb")]
        [Nullable]
        public string Doc { get; set; }

        [Column(Order = 5)]
        [ColumnType("vector(3)")]
        [Nullable]
        public float[] Vec { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        public short Deleted { get; set; }

        [Column(Name = "Weird Col", Order = 7)]
        [ColumnType("text")]
        [Nullable]
        public string WeirdCol { get; set; }
    }
}