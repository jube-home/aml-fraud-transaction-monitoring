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
        "One routing decision, which is the parent of the runs it produced: routing is what decides which agent a turn is handed to, so it is written before any run exists. Stage says which of the router's three tiers actually decided, and the two embedding counts say whether an embedding provider was reached for on that call and in how many round trips.")]
    [PrimaryKeyConstraint("PK_AskJoobyRouting")]
    [TableIndex("IX_AskJoobyRouting_AskJoobyConversationId", ["AskJoobyConversationId"])]
    [TableIndex("IX_AskJoobyRouting_CreatedDate", ["CreatedDate"])]
    public class AskJoobyRouting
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
        [ColumnType("text")]
        [Nullable]
        [Key(3)]
        public string Task { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "Which tier of the router decided. 1 Pattern, a regular expression matched and nothing was called. 2 Embedding, similarity against the routing exemplars settled it. 3 Model, both cheaper tiers declined and a model was asked. 4 Default, nothing decided and the generalist was used. 5 NoCandidates, the caller's permissions left no routable domain at all. 6 Continuity, a graph directed workflow in this conversation still had steps outstanding, so the agent carrying it kept the turn. 7 Conversation, the message read as a follow up to the previous turn, because it was short, referred back to it or was close in meaning to what that agent handles, and nothing clearly pointed to another subject, so the agent that answered the previous turn kept it without a model being asked. 8 Pinned, the caller named the agent, as a process agent step does, so no routing was done. 9 Safeguard, the model chose an agent but another agent was far closer in meaning to the question, so the closer agent was used instead.")]
        [Key(4)]
        public int? Stage { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string AgentType { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The best cosine similarity found against any routing exemplar, where the embedding tier ran. Null where it did not. Compared against RoutingRules.EmbeddingConfidenceThreshold to decide whether the embedding tier was confident enough to settle it.")]
        [Key(6)]
        public double? Score { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many embedding round trips this routing decision made. The cost that matters is the number of requests rather than the number of values: one request covering every exemplar and one request per exemplar are identical work and nearly a minute apart.")]
        [Key(7)]
        public int? EmbeddingRequests { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "How many strings were embedded across those requests, being the live task plus any routing exemplar not already cached in this process.")]
        [Key(8)]
        public int? EmbeddingValues { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [Nullable]
        [Key(9)]
        public long? DurationMs { get; set; }

        [Column(Order = 11)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "Why the embedding tier was skipped, where it failed. The tier is an optimisation and its failure falls through to the model tier rather than losing the turn, so a value here means the turn succeeded but paid for the more expensive tier.")]
        [Key(10)]
        public string Error { get; set; }

        [Column(Order = 12)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(11)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 13)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(12)]
        public string CreatedUser { get; set; }
    }
}