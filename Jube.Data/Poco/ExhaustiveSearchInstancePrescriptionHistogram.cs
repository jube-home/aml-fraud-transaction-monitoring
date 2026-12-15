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

using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "The distribution of one variable of a promoted Exhaustive model, binned, which is what the prescription display is drawn from.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstancePrescriptionHistogram")]
    [ForeignKeyConstraint("FK_ESIPrescriptionHistogram_PromotedVariable",
        ["ExhaustiveSearchInstancePromotedTrialInstanceVariableId"],
        "ExhaustiveSearchInstancePromotedTrialInstanceVariable", ["Id"])]
    [TableIndex("IX_ESIPrescriptionHistogram_PromotedVariableId",
        ["ExhaustiveSearchInstancePromotedTrialInstanceVariableId"])]
    public class ExhaustiveSearchInstancePrescriptionHistogram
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
        [ColumnType("integer")]
        [Nullable]
        [Key(1)]
        public int? ExhaustiveSearchInstancePromotedTrialInstanceVariableId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? BinIndex { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(3)]
        public double? BinRangeStart { get; set; }

        [Column(Order = 5)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(4)]
        public double? BinRangeEnd { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? Frequency { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstancePromotedTrialInstanceVariableId", OtherKey = "Id",
            CanBeNull = true)]
        [Key(6)]
        public ExhaustiveSearchInstancePromotedTrialInstanceVariable
            ExhaustiveSearchInstancePromotedTrialInstanceVariable { get; set; }
    }
}