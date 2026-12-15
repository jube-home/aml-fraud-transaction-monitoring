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
        "One distinct value of a search key within a calculation pass, with its entry count and when its abstraction matches were last refreshed.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelSearchKeyDistinctValueCalculationInstance")]
    [ForeignKeyConstraint("FK_Truncated_EAMSKDVCI_EAMSKCI", ["EntityAnalysisModelSearchKeyCalculationInstanceId"],
        "EntityAnalysisModelSearchKeyCalculationInstance", ["Id"])]
    [TableIndex("IX_EntityAnalysisModelSearchKeyDistinctValueCalculationInstance",
        ["EntityAnalysisModelSearchKeyCalculationInstanceId"])]
    public class EntityAnalysisModelSearchKeyDistinctValueCalculationInstance
    {
        [Column("Id", Order = 1)]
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
        public int? EntityAnalysisModelSearchKeyCalculationInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("text")]
        [Nullable]
        [Key(2)]
        public string SearchKeyValue { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(3)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? EntryCount { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(5)]
        public DateTime? EntryCountUpdatedDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? AbstractionRulesMatchesUpdatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(7)]
        public DateTime? CompletedDate { get; set; }
    }
}