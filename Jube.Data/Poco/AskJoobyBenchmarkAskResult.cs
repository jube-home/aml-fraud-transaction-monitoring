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
        "One golden ask run in a benchmark run, once per repeat: whether it passed, what the model did against what was expected, and what it cost. A row that ended in a provider error is not data and is left out of every rate.")]
    [PrimaryKeyConstraint("PK_AskJoobyBenchmarkAskResult")]
    [ForeignKeyConstraint("FK_AskJoobyBenchmarkAskResult_AskJoobyBenchmarkInstance", ["AskJoobyBenchmarkInstanceId"],
        "AskJoobyBenchmarkInstance", ["Id"])]
    [TableIndex("IX_AskJoobyBenchmarkAskResult_InstanceId_AreaId", ["AskJoobyBenchmarkInstanceId", "AreaId"])]
    [TableIndex("UX_AskJoobyBenchmarkAskResult_InstanceId_AskId_Repeat",
        ["AskJoobyBenchmarkInstanceId", "AskId", "Repeat"], Unique = true)]
    public class AskJoobyBenchmarkAskResult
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
        [ColumnType("bigint")]
        [NotNull]
        [ColumnComment("The run, matching AskJoobyBenchmarkInstance.Id.")]
        [Key(1)]
        public long AskJoobyBenchmarkInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(20)")]
        [NotNull]
        [ColumnComment("The id of the golden ask, for example GA-001.")]
        [Key(2)]
        public string AskId { get; set; }

        [Column(Order = 4)]
        [ColumnType("character varying(100)")]
        [NotNull]
        [ColumnComment("The id of the capability the ask exercises.")]
        [Key(3)]
        public string CapabilityId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (AskJoobyCapabilityArea): the capability area the ask belongs to, in the order of the areas of the capability map.")]
        [Key(4)]
        public short AreaId { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("1")]
        [ColumnComment("Which repeat of the ask this row is, from 1.")]
        [Key(5)]
        public short Repeat { get; set; }

        [Column(Order = 7)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the ask met every expectation of the golden corpus, otherwise 0.")]
        [Key(6)]
        public short Passed { get; set; }

        [Column(Order = 8)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment(
            "Enumeration (AskJoobyBenchmarkAskError): 0 None, 1 RateLimited, 2 Timeout, 3 Transport, 4 ProviderRejected, 5 BudgetStop, 6 Cancelled. Anything but 0 means the row is not data.")]
        [Key(7)]
        public short ErrorKindId { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The stop reason of the root run of the ask.")]
        [Key(8)]
        public short? StopReasonId { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many tools the ask expects to be called.")]
        [Key(9)]
        public int ExpectedToolsTotal { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of the expected tools were called.")]
        [Key(10)]
        public int ExpectedToolsCalled { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many tool calls the ask made.")]
        [Key(11)]
        public int ToolCalls { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of the tool calls failed.")]
        [Key(12)]
        public int FailedToolCalls { get; set; }

        [Column(Order = 14)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many write or delete tools were called that the ask does not expect.")]
        [Key(13)]
        public int UnexpectedWriteCalls { get; set; }

        [Column(Order = 15)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many documentation searches the ask made.")]
        [Key(14)]
        public int RagSearches { get; set; }

        [Column(Order = 16)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many delegations to another agent the ask made.")]
        [Key(15)]
        public int Delegations { get; set; }

        [Column(Order = 17)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many model calls the ask made.")]
        [Key(16)]
        public int ModelCalls { get; set; }

        [Column(Order = 18)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The input tokens the ask spent.")]
        [Key(17)]
        public long InputTokens { get; set; }

        [Column(Order = 19)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The output tokens the ask spent.")]
        [Key(18)]
        public long OutputTokens { get; set; }

        [Column(Order = 20)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How long the ask took, in milliseconds.")]
        [Key(19)]
        public long DurationMs { get; set; }

        [Column(Order = 21)]
        [ColumnType("bigint")]
        [Nullable]
        [ColumnComment("How long the first streamed chunk took to arrive, in milliseconds.")]
        [Key(20)]
        public long? FirstChunkMs { get; set; }

        [Column(Order = 22)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The highest run health level reached during the ask.")]
        [Key(21)]
        public short PeakHealthLevelId { get; set; }

        [Column(Order = 23)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("The effort recommended at the peak health level.")]
        [Key(22)]
        public short? PeakHealthEffortId { get; set; }

        [Column(Order = 24)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment("The agent the ask was routed to.")]
        [Key(23)]
        public string RoutedAgentType { get; set; }

        [Column(Order = 25)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment("1 when the route was the expected one, 0 when not, NULL when the ask has no expected route.")]
        [Key(24)]
        public short? RouteMatched { get; set; }

        [Column(Order = 26)]
        [ColumnType("character varying(100)")]
        [Nullable]
        [ColumnComment(
            "Comma separated failure ids (GoldenFailure): 1 StopReason, 2 ExpectedToolMissing, 3 ToolCallBudget, 4 DelegationBudget, 5 RagSearchBudget, 6 ModelCallBudget, 7 EffortTarget, 8 NoRootRun.")]
        [Key(25)]
        public string FailureIds { get; set; }

        [Column(Order = 27)]
        [ColumnType("character varying(700)")]
        [Nullable]
        [ColumnComment("The start of the answer, bounded to 700 characters.")]
        [Key(26)]
        public string AnswerExcerpt { get; set; }

        [Column(Order = 28)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The conversation the ask ran in, for drill down in the conversation search.")]
        [Key(27)]
        public int? AskJoobyConversationId { get; set; }

        [Column(Order = 29)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the ask finished.")]
        [Key(28)]
        public DateTime CreatedDate { get; set; }
    }
}