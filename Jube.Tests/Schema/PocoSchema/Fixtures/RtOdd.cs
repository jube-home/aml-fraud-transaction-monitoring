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

using Jube.Data.Schema;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.PocoSchema.Fixtures
{
    [Table(Name = "Odd \"Name\" (x)")]
    [PrimaryKeyConstraint("PK \"Odd\"")]
    [TableIndex("IX ''odd'' \"idx\"", ["\"c\"\"d\" DESC", "\"e(f)\"", "(lower || 'x')"])]
    public class RtOdd
    {
        [Column(Name = "A b", Order = 1)]
        [ColumnType("integer")]
        [PrimaryKey]
        [ColumnComment("odd column")]
        public int Ab { get; set; }

        [Column(Name = "c\"d", Order = 2)]
        [ColumnType("text")]
        [Nullable]
        public string Cd { get; set; }

        [Column(Name = "e(f)", Order = 3)]
        [ColumnType("text")]
        [Nullable]
        public string Ef { get; set; }

        [Column(Name = "lower", Order = 4)]
        [ColumnType("text")]
        [Nullable]
        public string Lower { get; set; }
    }
}