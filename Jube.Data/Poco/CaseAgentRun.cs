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
        "A recommendation made headlessly and read-only by the case triage agent for one open case. The agent only recommends; an analyst accepts it or overrides it with a reason, and nothing here closes a case.")]
    [PrimaryKeyConstraint("PK_CaseAgentRun")]
    [TableIndex("IX_CaseAgentRun_AskJoobyConversationId", ["AskJoobyConversationId"],
        Predicate = "\"AskJoobyConversationId\" IS NOT NULL")]
    [TableIndex("IX_CaseAgentRun_Case", ["CaseId", "Id DESC"])]
    [TableIndex("IX_CaseAgentRun_Guid", ["Guid"], Unique = true)]
    public class CaseAgentRun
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
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The tenant the case belongs to.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The case the recommendation is about.")]
        [Key(3)]
        public int CaseId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (CaseStatusOutcome) the agent recommends: 1 Confirmed, 2 Not confirmed, 0 inconclusive.")]
        [Key(4)]
        public short RecommendedOutcomeId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(4000)")]
        [NotNull]
        [ColumnComment("The agent's reasoning in plain prose.")]
        [Key(5)]
        public string Rationale { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(8000)")]
        [Nullable]
        [ColumnComment("JSON array of short citations of the facts the agent relied on.")]
        [Key(6)]
        public string Evidence { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment("Hash of the case facts at the time; a new run is only made when the facts change.")]
        [Key(7)]
        public string FactsHash { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The AskJooby conversation that holds the agent's full working, for audit.")]
        [Key(8)]
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The model id the provider reported for the run, kept as governance evidence.")]
        [Key(9)]
        public string ModelName { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment("SHA-256 of the triage prompt the run used, so runs can be compared by definition.")]
        [Key(10)]
        public string AgentDefinitionHash { get; set; }

        [Column(Order = 12)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (CaseAgentRunState): 1 Pending, 2 Accepted, 3 Overridden, 4 Superseded by a newer run.")]
        [Key(11)]
        public short StateId { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("The analyst's reason for overriding the recommendation.")]
        [Key(12)]
        public string OverrideReason { get; set; }

        [Column(Order = 14)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment("The analyst who accepted or overrode the recommendation.")]
        [Key(13)]
        public string DecidedUser { get; set; }

        [Column(Order = 15)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the recommendation was accepted or overridden.")]
        [Key(14)]
        public DateTime? DecidedDate { get; set; }

        [Column(Order = 16)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(15)]
        public DateTime CreatedDate { get; set; }
    }
}