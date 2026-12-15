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
    [TableComment("The model's recommendation for one closed case in a replay, beside the outcome people reached.")]
    [PrimaryKeyConstraint("PK_CaseAgentReplayResult")]
    [TableIndex("IX_CaseAgentReplayResult_Case", ["ReplayGuid", "CaseId"], Unique = true)]
    public class CaseAgentReplayResult
    {
        [Column(Order = 1)]
        [ColumnType("bigint")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public long Id { get; set; }

        [Column(Order = 2)]
        [ColumnType("uuid")]
        [NotNull]
        [ColumnComment("The replay. Joins CaseAgentReplay on Guid.")]
        [Key(1)]
        public Guid ReplayGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The closed case.")]
        [Key(2)]
        public int CaseId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (CaseStatusOutcome) of the status the case closed in: 1 Confirmed, 2 Not confirmed.")]
        [Key(3)]
        public short HumanOutcomeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (CaseStatusOutcome) the model recommended: 1 Confirmed, 2 Not confirmed, 0 inconclusive; empty when the answer was unusable.")]
        [Key(4)]
        public short? RecommendedOutcomeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. The cut-off of the facts shown to the model.")]
        [Key(5)]
        public DateTime AsOfDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [ColumnComment(
            "What the model wrote to explain its recommendation, word for word; empty when the answer was unusable or the replay ran before reasons were kept.")]
        [Key(6)]
        public string Rationale { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [ColumnComment(
            "A JSON array of the short citations the model gave of the facts it relied on; empty when it gave none.")]
        [Key(7)]
        public string Evidence { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Enumeration (CaseAgentReplayDisposition), the finding of a person who audited this result: 1 The agent was right, 2 The analyst was right, 3 Unclear; empty until somebody has audited it.")]
        [Key(8)]
        public short? DispositionId { get; set; }

        [Column(Order = 10)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The user who last set the disposition.")]
        [Key(9)]
        public string DispositionUser { get; set; }

        [Column(Order = 11)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the disposition was last set.")]
        [Key(10)]
        public DateTime? DispositionDate { get; set; }
    }
}