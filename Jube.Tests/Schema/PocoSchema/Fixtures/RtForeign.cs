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
    [PrimaryKeyConstraint("PK_RtForeign")]
    [ForeignKeyConstraint("FK_RtForeign_Parent", ["ParentId"], "RtForeign", ["Id"],
        OnDelete = ReferentialAction.Cascade, OnUpdate = ReferentialAction.SetNull)]
    [ForeignKeyConstraint("FK_RtForeign_Composite", ["A", "B"], "RtComposite", ["B", "A"], MatchFull = true,
        Deferrable = true, InitiallyDeferred = true)]
    [ForeignKeyConstraint("FK_RtForeign_Other", ["Other"], "RtOtherSchema", ["Id"], ReferencedSchema = "fluxnova",
        OnDelete = ReferentialAction.SetDefault, OnUpdate = ReferentialAction.Restrict)]
    [ForeignKeyConstraint("FK_RtForeign_NotValid", ["Id"], "RtColumns", ["Id"], OnDelete = ReferentialAction.Restrict,
        NotValid = true)]
    [CheckConstraint("CK_RtForeign_Range", "\"A\" > 0 AND (\"B\" IS NULL OR \"B\" < 100) AND lower('it''s)') <> 'x'")]
    [CheckConstraint("CK_RtForeign_NotValid", "\"Other\" IS NOT NULL", NotValid = true)]
    public class RtForeign
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [PrimaryKey]
        public int Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("integer")]
        [Nullable]
        public int? ParentId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        public int? A { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        public int? B { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        public int? Other { get; set; }
    }
}