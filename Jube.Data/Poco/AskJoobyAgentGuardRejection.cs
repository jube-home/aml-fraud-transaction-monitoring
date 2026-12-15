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
using Jube.Data.Repository.Models;
using Jube.Data.Schema;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    [TableComment(
        "One AgentGuard rule firing against this conversation, recorded whether the rule blocked the turn outright or only redacted part of it: the chat widget and the thrown exception already say so to whoever is in the conversation at the time, but neither persists anywhere, so a deployment asking how often its guardrails actually fire, and on what, had no record to ask it of. Deliberately holds no raw rejected text -- AgentGuard's own decision ledger is hash-only by default for exactly this reason, and a bank platform follows that default rather than inventing a reason to store what got blocked verbatim.")]
    [PrimaryKeyConstraint("PK_AskJoobyAgentGuardRejection")]
    [TableIndex("IX_AskJoobyAgentGuardRejection_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyAgentGuardRejection_CreatedDate", ["CreatedDate"])]
    public class AskJoobyAgentGuardRejection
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
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "GuardrailContext.Phase at the moment the rule ran: Input for a rule screening what the caller sent before any agent saw it, Output for one screening what an agent tried to persist, call, or receive back.")]
        [Key(3)]
        public AskJoobyGuardPhase? PhaseId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "The GuardrailPolicyBuilder name given at the call site that ran this rule -- askjooby-input-injection, askjooby-memory-sensitive-data, askjooby-tool-call-guard, or askjooby-tool-result-guard -- which says which of AskJooby's four guard chokepoints this row came from.")]
        [Key(4)]
        public string PipelineName { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [ColumnComment(
            "Which individual rule inside the pipeline actually fired, e.g. prompt-injection or secrets-detection -- a pipeline runs several rules in order and only the one that matched is named here.")]
        [Key(5)]
        public string RuleName { get; set; }

        [Column(Order = 7)]
        [ColumnType("text")]
        [Nullable]
        [Key(6)]
        public string Reason { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "Blocked when the rule stopped the turn outright, Modified when it only redacted part of the content and let the rest through -- AskJoobySensitiveDataGuard's PII rule is the only rule wired up today that ever produces Modified rather than Blocked.")]
        [Key(7)]
        public AskJoobyGuardAction? ActionId { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(8)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(9)]
        public string CreatedUser { get; set; }
    }
}