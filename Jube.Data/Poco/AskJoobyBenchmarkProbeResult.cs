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
        "One compatibility probe of a check run: what it observed against the candidate model and whether it passed, warned or failed. The hint shown for the outcome is held in resources, not in this table.")]
    [PrimaryKeyConstraint("PK_AskJoobyBenchmarkProbeResult")]
    [ForeignKeyConstraint("FK_AskJoobyBenchmarkProbeResult_AskJoobyBenchmarkInstance", ["AskJoobyBenchmarkInstanceId"],
        "AskJoobyBenchmarkInstance", ["Id"])]
    [TableIndex("IX_AskJoobyBenchmarkProbeResult_InstanceId_ProbeId", ["AskJoobyBenchmarkInstanceId", "ProbeId"])]
    public class AskJoobyBenchmarkProbeResult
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
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (AskJoobyCompatibilityProbe): 1 EndpointReachable, 2 Streaming, 3 ToolCallValidJson, 4 ToolCallStreaming, 5 MultipleToolCalls, 6 ToolResultRoundTrip, 7 DataPointerEcho, 8 ThinkingOff, 9 ThinkingOn, 10 ReasoningLocation, 11 ToolMarkupLeak, 12 JsonMode, 13 ValidatorFormat, 14 TopicBoundaryFormat, 15 UtilityFormats, 16 ContextWindow, 17 TemperatureZero, 18 MaxOutputTokens, 19 ChatPresentation.")]
        [Key(2)]
        public short ProbeId { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (AskJoobyProbeOutcome): 1 Passed, 2 Warning, 3 Failed, 4 Skipped, 5 Errored.")]
        [Key(3)]
        public short OutcomeId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when a failure of the probe stops the model running the main chat role.")]
        [Key(4)]
        public short Blocking { get; set; }

        [Column(Order = 6)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "A probe specific enumeration value that was observed, such as the dialect that silenced reasoning, the field reasoning arrived in or the markup form that leaked.")]
        [Key(5)]
        public short? ObservedId { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("A probe specific number that was observed, such as tokens or a share.")]
        [Key(6)]
        public double? ObservedValue { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment("The HTTP status the endpoint answered with when the probe failed on a response. Never a body.")]
        [Key(7)]
        public int? HttpStatus { get; set; }

        [Column(Order = 9)]
        [ColumnType("text")]
        [Nullable]
        [ColumnComment(
            "The model output, bounded to 8,000 characters, kept only for the presentation and format probes.")]
        [Key(8)]
        public string Sample { get; set; }

        [Column(Order = 10)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The input tokens the probe spent.")]
        [Key(9)]
        public long InputTokens { get; set; }

        [Column(Order = 11)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The output tokens the probe spent.")]
        [Key(10)]
        public long OutputTokens { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How long the probe took, in milliseconds.")]
        [Key(11)]
        public long DurationMs { get; set; }

        [Column(Order = 13)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the probe finished.")]
        [Key(12)]
        public DateTime CreatedDate { get; set; }
    }
}