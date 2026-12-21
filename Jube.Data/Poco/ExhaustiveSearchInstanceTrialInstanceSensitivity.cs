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
    [TableComment("How sensitive one candidate topology is to one of its variables.")]
    [PrimaryKeyConstraint("PK_ExhaustiveSearchInstanceTrialInstanceSensitivity")]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceTrialInstanceSensitivity_ExhaustiveS",
        ["ExhaustiveSearchInstanceTrialInstanceId"], "ExhaustiveSearchInstanceTrialInstance", ["Id"])]
    [ForeignKeyConstraint("FK_ExhaustiveSearchInstanceTrialInstanceSensitivity_ImportId_Im", ["ImportId"], "Import",
        ["Id"])]
    [TableIndex("IX_ExhaustiveSearchInstanceTrialInstanceSensitivity_ExhaustiveS",
        ["ExhaustiveSearchInstanceTrialInstanceId"])]
    [TableIndex("IX_ExhaustiveSearchInstanceTrialInstanceSensitivity_ImportId", ["ImportId"])]
    public class ExhaustiveSearchInstanceTrialInstanceSensitivity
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
        [ColumnType("real")]
        [Nullable]
        [Key(1)]
        public double? Sensitivity { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [Key(2)]
        public int? ExhaustiveSearchInstanceVariableId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? ExhaustiveSearchInstanceTrialInstanceId { get; set; }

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