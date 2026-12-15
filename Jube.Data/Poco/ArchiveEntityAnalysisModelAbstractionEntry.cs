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
        "Abstraction rule matches recorded against one distinct search key value during the background search key calculation, which is what lets an abstraction be counted without replaying the archive.")]
    [PrimaryKeyConstraint("PK_ArchiveEntityAnalysisModelAbstractionEntry")]
    [ForeignKeyConstraint("FK_Truncated_EAMSKCE_EAMSKDVCI",
        ["EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId"],
        "EntityAnalysisModelSearchKeyDistinctValueCalculationInstance", ["Id"])]
    [TableIndex("IX_ArchiveEntityAnalysisModelAbstractionEntry_CreatedDate_Searc",
        ["CreatedDate DESC", "SearchKey", "Value"])]
    public class ArchiveEntityAnalysisModelAbstractionEntry
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Whether this field is a search key, meaning values are indexed and cached for lookup by that key. Nullable smallint, not a boolean: 1 is a search key, 0 or NULL is not.")]
        [Key(1)]
        public string SearchKey { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string SearchValue { get; set; }

        [Column(Order = 4)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(3)]
        public double? Value { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public long? EntityAnalysisModelSearchKeyDistinctValueCalculationInstanceId { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? EntityAnalysisModelAbstractionRuleId { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? CreatedDate { get; set; }
    }
}