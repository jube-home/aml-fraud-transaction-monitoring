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
        "One check that matched in a first responder run: the value it reduced to, the threshold it was compared with and the subject it was about. Checks that did not match are not written.")]
    [PrimaryKeyConstraint("PK_FirstResponderResult")]
    [ForeignKeyConstraint("FK_FirstResponderResult_FirstResponderInstance", ["FirstResponderInstanceId"],
        "FirstResponderInstance", ["Id"])]
    [TableIndex("IX_FirstResponderResult_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_FirstResponderResult_FirstResponderInstanceId", ["FirstResponderInstanceId", "SeverityId"])]
    public class FirstResponderResult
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
        [ColumnComment("The run, matching FirstResponderInstance.Id.")]
        [Key(1)]
        public long FirstResponderInstanceId { get; set; }

        [Column(Order = 3)]
        [ColumnType("character varying(200)")]
        [NotNull]
        [ColumnComment("The stable key of the check in the code catalogue, for example Runtime.ThreadPoolQueueLength.")]
        [Key(2)]
        public string CheckKey { get; set; }

        [Column(Order = 4)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (FirstResponderFamily): 1 Runtime, 2 Engine, 3 Engine nodes, 4 Http, 5 Background jobs, 6 Queues, 7 Postgres, 8 Resp, 9 Proxy and network, 10 Etcd and Patroni, 11 Docker, 12 Archiver and case creation, 13 Logs, 14 Security, 15 Process, 16 Ask Jooby, 17 Baseline.")]
        [Key(3)]
        public short FamilyId { get; set; }

        [Column(Order = 5)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment("Enumeration (FirstResponderSeverity): 1 Alert, 2 Note.")]
        [Key(4)]
        public short SeverityId { get; set; }

        [Column(Order = 6)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment(
            "What the value is about: a node, a model, a queue, a job, a server or a container. Empty when the check is about the platform as a whole.")]
        [Key(5)]
        public string Subject { get; set; }

        [Column(Order = 7)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("The single continuous value the check reduced to over the window.")]
        [Key(6)]
        public double Value { get; set; }

        [Column(Order = 8)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnComment("The threshold the value was compared with.")]
        [Key(7)]
        public double Threshold { get; set; }

        [Column(Order = 9)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (FirstResponderComparison): 1 Above, the check matches when the value is greater than the threshold; 2 Below, when it is less; 3 At or above; 4 At or below.")]
        [Key(8)]
        public short ComparisonId { get; set; }

        [Column(Order = 10)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (FirstResponderThresholdSource): 1 Default, the threshold in the code catalogue; 2 Override, a threshold set by a landlord.")]
        [Key(9)]
        public short ThresholdSourceId { get; set; }

        [Column(Order = 11)]
        [ColumnType("character varying(50)")]
        [Nullable]
        [ColumnComment("The unit of the value and the threshold, for example count, percent, seconds or milliseconds.")]
        [Key(10)]
        public string Unit { get; set; }

        [Column(Order = 12)]
        [ColumnType("bigint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many stored samples the value was reduced from.")]
        [Key(11)]
        public long SampleCount { get; set; }

        [Column(Order = 13)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("For a baseline check, the mean of the retained history before the window.")]
        [Key(12)]
        public double? BaselineMean { get; set; }

        [Column(Order = 14)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment("For a baseline check, the standard deviation of the retained history before the window.")]
        [Key(13)]
        public double? BaselineStandardDeviation { get; set; }

        [Column(Order = 17)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the result was written.")]
        [Key(14)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 15)]
        [ColumnType("double precision")]
        [Nullable]
        [ColumnComment(
            "The value the same check reduced to for the same subject over the contrast window. Empty when there was nothing to evaluate there.")]
        [Key(15)]
        public double? ContrastValue { get; set; }

        [Column(Order = 16)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 when the contrast value also crossed the threshold, so the match is ongoing; 0 when it did not, so the match is new; empty when there is no contrast value.")]
        [Key(16)]
        public short? ContrastMatched { get; set; }
    }
}