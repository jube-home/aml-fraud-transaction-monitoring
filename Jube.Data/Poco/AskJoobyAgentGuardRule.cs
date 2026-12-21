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
        "One configurable row per AgentGuard rule, read by AskJoobyInjectionGuard.ResolveRule to decide whether that rule is enabled (and, for the two topic-boundary rules, what topics it should judge against). A rule with no row here is not an unconfigured gap -- it means the platform's own shipped default applies, which is enabled with the built-in topics for every rule except TopicBoundaryInput (see AskJoobyInjectionGuardSettings.ChatInputTopicBoundaryEnabledByDefault, off by default: enterprise on-prem deployments reported it rejecting ordinary, on-platform requests often enough to be unworkable). A row only needs to exist here when a tenant wants something other than that shipped default, so this table is expected to stay empty on an otherwise-default deployment.")]
    [PrimaryKeyConstraint("PK_AskJoobyAgentGuardRule")]
    [TableIndex("IX_AskJoobyAgentGuardRule_RuleId", ["RuleId"], Unique = true)]
    public class AskJoobyAgentGuardRule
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
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "See Jube.Data.Repository.Models.AskJoobyGuardRule. 1=TopicBoundaryInput (always the Input phase, off by platform default), 2=TopicBoundaryOutput (always the Output phase, on by platform default), 3=ToolContentScreening (injection/secrets screening of retrieved tool content -- never runs the topic-boundary LLM judge, since a decontextualised row of the platform's own data has no topic of its own to misjudge), 4=ChatInputPromptInjection (the regex and Defender ONNX prompt-injection screen over a caller's own typed chat message or attachment; secrets detection and the topic boundary are governed separately and are not affected by this row).")]
        [Key(1)]
        public AskJoobyGuardRule? RuleId { get; set; }

        [Column(Order = 3)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("true")]
        [Key(2)]
        public bool Enabled { get; set; }

        [Column(Order = 4)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "An operator-supplied replacement for the rule's own default allowed-topics text. Null keeps the built-in topics.")]
        [Key(3)]
        public string GuidanceText { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(4)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(5)]
        public string CreatedUser { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(6)]
        public DateTime? UpdatedDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("character varying(255)")]
        [Nullable]
        [Key(7)]
        public string UpdatedUser { get; set; }
    }
}