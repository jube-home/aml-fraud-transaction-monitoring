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
        "One run of the first responder report: every deterministic platform check evaluated over a window of time, with only the checks that matched written to FirstResponderResult. Platform wide, for the landlord; it holds no tenant data.")]
    [PrimaryKeyConstraint("PK_FirstResponderInstance")]
    [TableIndex("IX_FirstResponderInstance_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_FirstResponderInstance_Guid", ["Guid"], Unique = true)]
    [TableIndex("IX_FirstResponderInstance_StatusId_CreatedDate", ["StatusId", "CreatedDate"])]
    public class FirstResponderInstance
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
        [ColumnComment("The public identity of the run.")]
        [Key(1)]
        public Guid Guid { get; set; }

        [Column(Order = 3)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnComment(
            "Enumeration (FirstResponderInstanceStatus): 1 Pending, 2 Running, 3 Succeeded, 4 Failed, 5 Cancelled.")]
        [Key(2)]
        public short StatusId { get; set; }

        [Column(Order = 4)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. The start of the window the checks read.")]
        [Key(3)]
        public DateTime WindowFromDate { get; set; }

        [Column(Order = 5)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. The end of the window the checks read.")]
        [Key(4)]
        public DateTime WindowToDate { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many check evaluations were made, one per check and subject, whether or not they matched.")]
        [Key(5)]
        public int ChecksEvaluated { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many evaluations matched with severity Alert.")]
        [Key(6)]
        public int AlertCount { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many evaluations matched with severity Note.")]
        [Key(7)]
        public int NoteCount { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many check sources could not be read. Each is also written as an alert result.")]
        [Key(8)]
        public int SourcesFailed { get; set; }

        [Column(Order = 13)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many matching evaluations were not written because the run reached its cap on results.")]
        [Key(9)]
        public int ResultsDropped { get; set; }

        [Column(Order = 14)]
        [ColumnType("character varying(64)")]
        [NotNull]
        [ColumnComment(
            "SHA-256 of the check keys, comparisons and default thresholds that ran, so two runs can be known to have used the same catalogue.")]
        [Key(10)]
        public string CatalogueHash { get; set; }

        [Column(Order = 15)]
        [ColumnType("character varying(64)")]
        [Nullable]
        [ColumnComment(
            "SHA-256 of the threshold overrides in force when the run started, each check key with its override value and whether it was evaluated, so two runs can be known to have used the same overrides. Null when no override was in force and every check used its default.")]
        [Key(11)]
        public string ThresholdHash { get; set; }

        [Column(Order = 16)]
        [ColumnType("double precision")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("The share of check sources completed, from 0 to 1.")]
        [Key(12)]
        public double Progress { get; set; }

        [Column(Order = 17)]
        [ColumnType("character varying(500)")]
        [Nullable]
        [ColumnComment("A plain reason a failed run failed; never database text.")]
        [Key(13)]
        public string Error { get; set; }

        [Column(Order = 18)]
        [ColumnType("character varying(450)")]
        [NotNull]
        [ColumnComment("The landlord user who asked for the run.")]
        [Key(14)]
        public string CreatedUser { get; set; }

        [Column(Order = 19)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. When the run was asked for.")]
        [Key(15)]
        public DateTime CreatedDate { get; set; }

        [Column(Order = 20)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When a node began the run. Null while it is pending.")]
        [Key(16)]
        public DateTime? StartedDate { get; set; }

        [Column(Order = 21)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the run succeeded or failed. Null until then.")]
        [Key(17)]
        public DateTime? CompletedDate { get; set; }

        [Column(Order = 22)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment(
            "UTC. The last time the node running it reported progress; a running row whose heartbeat is old is failed as stale.")]
        [Key(18)]
        public DateTime? HeartbeatDate { get; set; }

        [Column(Order = 23)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The node that claimed the run.")]
        [Key(19)]
        public string ClaimedBy { get; set; }

        [Column(Order = 24)]
        [ColumnType("smallint")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("1 when the run has been logically deleted, otherwise 0.")]
        [Key(20)]
        public short Deleted { get; set; }

        [Column(Order = 25)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [ColumnComment("UTC. When the run was logically deleted.")]
        [Key(21)]
        public DateTime? DeletedDate { get; set; }

        [Column(Order = 26)]
        [ColumnType("character varying(450)")]
        [Nullable]
        [ColumnComment("The user who logically deleted the run.")]
        [Key(22)]
        public string DeletedUser { get; set; }

        [Column(Order = 6)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment(
            "UTC. The start of the contrast window: the period the same checks are also evaluated over, so that a departure from it can be seen. By default the period of the same length immediately before the window.")]
        [Key(23)]
        public DateTime ContrastFromDate { get; set; }

        [Column(Order = 7)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment("UTC. The end of the contrast window.")]
        [Key(24)]
        public DateTime ContrastToDate { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnDefault("0")]
        [ColumnComment("How many of the alerts did not also match in the contrast window, so are new since it.")]
        [Key(25)]
        public int NewAlertCount { get; set; }

        [Column(Order = 27)]
        [ColumnType("smallint")]
        [Nullable]
        [ColumnComment(
            "1 when the user has asked the run to stop; the node running it stops within seconds and sets the status to Cancelled.")]
        [Key(26)]
        public short? CancelRequested { get; set; }
    }
}