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
    [TableComment("One activation function tried for a candidate topology.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial", ["ImportId"], "Import",
        ["Id"])]
    [ForeignKeyConstraint("FK_Truncated_ESITIAFT_ESITI", ["ExhaustiveSearchInstanceTrialInstanceId"],
        "ExhaustiveSearchInstanceTrialInstance", ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstanceTrialInstanceActivationFunc_0ad72a98", ["ImportId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial",
        ["ExhaustiveSearchInstanceTrialInstanceId"])]
    public class ExhaustiveSearchInstanceTrialInstanceActivationFunctionTrial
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
        public int? ActivationFunctionId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? ExhaustiveSearchInstanceTrialInstanceId { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Soft-delete flag. Nullable smallint, not a boolean: a live row usually has NULL here rather than 0, and only a deleted row has 1. Always test (\"Deleted\" = 0 OR \"Deleted\" IS NULL) for live rows; testing \"Deleted\" = 0 alone silently returns nothing on live data.")]
        [Key(5)]
        public byte? Deleted { get; set; }

        [Association(ThisKey = "ExhaustiveSearchInstanceTrialInstanceId", OtherKey = "Id", CanBeNull = true)]
        [Key(6)]
        public ExhaustiveSearchInstanceTrialInstance ExhaustiveSearchInstanceTrialInstance { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? ImportId { get; set; }
    }
}