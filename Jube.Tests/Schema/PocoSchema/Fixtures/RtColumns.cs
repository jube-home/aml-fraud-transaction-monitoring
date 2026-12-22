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
    [TableComment("it's a \"table\" {{ with }} braces\nand a second line; with a semicolon")]
    [PrimaryKeyConstraint("PK_RtColumns")]
    public class RtColumns
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [Identity]
        [ColumnIdentity(IdentityGeneration.ByDefault)]
        public int Seq { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnDefault("'it''s'")]
        [ColumnComment("it's the \"name\"\nline two {{x}}")]
        public string Name { get; set; }

        [Column(Order = 4)]
        [ColumnType("numeric(18,4)")]
        [Nullable]
        public decimal? Amount { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnDefault("now() AT TIME ZONE 'UTC'")]
        public DateTime Created { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp with time zone")]
        [Nullable]
        public DateTimeOffset? CreatedZone { get; set; }

        [Column(Order = 7)]
        [ColumnType("vector(1024)")]
        [Nullable]
        [ColumnComment("the vector")]
        public float[] Embedding { get; set; }

        [Column(Order = 8)]
        [ColumnType("text[]")]
        [Nullable]
        public string[] Tags { get; set; }

        [Column(Order = 9)]
        [ColumnType("bigint[]")]
        [Nullable]
        public long[] Ids { get; set; }

        [Column(Order = 10)]
        [ColumnType("jsonb")]
        [Nullable]
        [ColumnDefault("'{}'::jsonb")]
        public string Doc { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnGenerated("\"Seq\" * 2")]
        public int? Doubled { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        public short Flag { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying")]
        [Nullable]
        public string Plain { get; set; }

        [Column(Order = 14)]
        [ColumnType("time without time zone")]
        [Nullable]
        public TimeSpan? Zone { get; set; }
    }
}