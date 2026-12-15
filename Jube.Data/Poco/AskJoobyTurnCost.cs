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
        "One durable row per completed top-level turn (AskJoobyRunId is that turn's own root run, unique here), written once at the same point the live Stats banner is computed, so cost can be reported on across turns later without re-walking the run tree. Every count and cost figure here is the same figure the banner showed at the time -- a null cost means a rate was missing for something this turn used, not that it was free.")]
    [PrimaryKeyConstraint("PK_AskJoobyTurnCost")]
    [ForeignKeyConstraint("FK_AskJoobyTurnCost_AskJoobyRunId_AskJoobyRun_Id", ["AskJoobyRunId"], "AskJoobyRun", ["Id"])]
    [TableIndex("IX_AskJoobyTurnCost_AskJoobyRunId", ["AskJoobyRunId"], Unique = true)]
    public class AskJoobyTurnCost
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
        public int? AskJoobyRunId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? InputTokens { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? CachedInputTokens { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? OutputTokens { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? EmbeddingInputTokens { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? RerankDocumentsCompared { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? JoobrikCount { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(8)]
        public int? DistinctJoobrikCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(9)]
        public double? ChatCost { get; set; }

        [Column(Order = 11)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(10)]
        public double? EmbeddingCost { get; set; }

        [Column(Order = 12)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(11)]
        public double? RerankCost { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [Key(12)]
        public double? TotalCost { get; set; }

        [Column(Order = 14)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(13)]
        public DateTime? CreatedDate { get; set; }
    }
}