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
        "A replay of the triage prompt over closed cases: for each case the model is shown only the facts that existed shortly after the case was created, with no tools, and its recommendation is compared with the outcome people actually reached. It measures a prompt and model, not the live tool-using agent.")]
    [PrimaryKeyConstraint("PK_CaseAgentReplay")]
    [TableIndex("IX_CaseAgentReplay_Guid", ["Guid"], Unique = true)]
    public class CaseAgentReplay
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
        [ColumnComment("The tenant whose cases are replayed.")]
        [Key(2)]
        public int TenantRegistryId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (CaseAgentReplayStatus): 1 Pending, 2 Running, 3 Completed, 4 Failed.")]
        [Key(3)]
        public short StatusId { get; set; }

        [Column(Order = 5)]
        [ColumnType("character varying(4000)")]
        [Nullable]
        [ColumnComment("The prompt under test, or empty for the built-in replay prompt.")]
        [Key(4)]
        public string PromptText { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment("SHA-256 of the prompt used, so replays can be compared by definition.")]
        [Key(5)]
        public string AgentDefinitionHash { get; set; }

        [Column(Order = 7)]
        [ColumnType("character varying(200)")]
        [Nullable]
        [ColumnComment("The model id the provider reported.")]
        [Key(6)]
        public string ModelName { get; set; }

        [Column(Order = 8)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. Cases closed at or after this instant are replayed.")]
        [Key(7)]
        public DateTime FromDate { get; set; }

        [Column(Order = 9)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. Cases closed before this instant are replayed.")]
        [Key(8)]
        public DateTime ToDate { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The most cases replayed, newest closed first.")]
        [Key(9)]
        public int MaximumCases { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "How many minutes after a case was created the facts are cut off. Nothing later is shown to the model.")]
        [Key(10)]
        public int AsOfMinutes { get; set; }

        [Column(Order = 12)]
        [ColumnType("uuid")]
        [Nullable]
        [ColumnComment("Only cases of this workflow, when given.")]
        [Key(11)]
        public Guid? CaseWorkflowGuid { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many closed cases the replay chose.")]
        [Key(12)]
        public int CasesSelected { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of them the model answered usably.")]
        [Key(13)]
        public int CasesScored { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("A plain reason a failed replay failed; never database text.")]
        [Key(14)]
        public string Error { get; set; }

        [Column(Order = 16)]
        [ColumnType("text")]
        [NotNull]
        [Key(15)]
        public string CreatedUser { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [Key(16)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 18)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the job began the replay (UTC). Null while it is pending.")]
        [Key(17)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("When the replay finished or failed (UTC). Null until then.")]
        [Key(18)]
        public DateTime? CompletedDate { get; set; }
    }
}