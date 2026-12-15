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
    [Table]
    [PrimaryKeyConstraint("PK_RtComposite", Deferrable = true, InitiallyDeferred = true, Include = ["C"])]
    [UniqueConstraint("UQ_RtComposite_CD", ["D", "C"], Deferrable = true, Include = ["A"])]
    [UniqueConstraint("UQ_RtComposite_D", ["D"])]
    public class RtComposite
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey(2)]
        public int A { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey(1)]
        public int B { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        public string C { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        public string D { get; set; }
    }
}