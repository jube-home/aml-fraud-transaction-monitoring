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
        "What each node of the platform reports about the platform hold: one row per instance (the host name of the node). A node writes its row when its report changes and refreshes its date every thirty seconds as a heartbeat. A landlord waits for Quiesced on every live node before migrating a store; a node that is marked Stopped, or whose date is older than two minutes, is ignored. Rows of an instance that has stopped remain, with the date it last reported. Nothing in this table is ever removed physically.")]
    [PrimaryKeyConstraint("PK_PlatformHoldNode")]
    [TableIndex("UX_PlatformHoldNode_Instance", ["Instance"], Unique = true)]
    public class PlatformHoldNode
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
        [ColumnType("character varying(255)")]
        [NotNull]
        [ColumnComment("The host name of the node that reports.")]
        [Key(1)]
        public string Instance { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [NotNull]
        [ColumnComment(
            "UTC. When the node last wrote this row. A node writes when its report changes and otherwise refreshes the date every thirty seconds, which is the heartbeat that tells a running node from one that crashed.")]
        [Key(2)]
        public DateTime ReportedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The version of the platform hold switch the node has applied to itself.")]
        [Key(3)]
        public int AppliedVersion { get; set; }

        [Column(Order = 5)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnComment("True when the node is itself holding, false when it is running as normal.")]
        [Key(4)]
        public bool Held { get; set; }

        [Column(Order = 6)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of transactions past the gate and being processed on the node.")]
        [Key(5)]
        public int InvokeInFlight { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment(
            "The number of runs of background jobs in flight on the node, not counting the platform hold monitor and the environment settings refresh, which are exempt from the hold.")]
        [Key(6)]
        public int JobsRunning { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [NotNull]
        [ColumnComment("The number of interactive requests being served by the node.")]
        [Key(7)]
        public int RequestsInFlight { get; set; }

        [Column(Order = 9)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnComment(
            "True when the node is held and no transaction, background job run or interactive request is in flight on it, so it is safe to migrate a store underneath it.")]
        [Key(8)]
        public bool Quiesced { get; set; }

        [Column(Order = 10)]
        [ColumnType("boolean")]
        [NotNull]
        [ColumnDefault("false")]
        [ColumnComment(
            "True when the node was stopped in an orderly way and marked its own row on the way out, so it is ignored when deciding whether it is safe to migrate a store. Cleared again when the node starts. A node that crashed cannot mark its row: it is ignored instead once ReportedDate is older than the same two minutes the model synchronisation page allows a node.")]
        [Key(9)]
        public bool Stopped { get; set; }
    }
}