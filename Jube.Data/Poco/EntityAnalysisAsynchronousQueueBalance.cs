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
        "Depth of each asynchronous engine queue on one instance at a point in time, which is how a backlog in callbacks, case creation, tagging or notification is seen before it becomes a timeout.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisAsynchronousQueueBalance")]
    [TableIndex("IX_EntityAnalysisAsynchronousQueueBalance_CreatedDate", ["CreatedDate"])]
    public class EntityAnalysisAsynchronousQueueBalance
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
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(1)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 3)]
        [ColumnType("integer")]
        [Nullable]
        [Key(2)]
        public int? AsynchronousInvoke { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? AsynchronousCallback { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? AsynchronousCallbackTimeout { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(5)]
        public int? CaseCreation { get; set; }

        [Column(Order = 8)]
        [ColumnType("integer")]
        [Nullable]
        [Key(6)]
        public int? Tagging { get; set; }

        [Column(Order = 9)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? Notification { get; set; }

        [Column(Order = 6)]
        [ColumnType("text")]
        [Nullable]
        [Key(8)]
        public string Instance { get; set; }

        [Column(Order = 10)]
        [ColumnType("integer")]
        [Nullable]
        [Key(9)]
        public int? AsynchronousImplicitAsyncOverdue { get; set; }

        [Column(Order = 11)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The number of web hook calls waiting in the engine queue when the interval was written, raised by a response elevation range that has a web hook.")]
        [Key(10)]
        public int? Webhook { get; set; }

        [Column(Order = 12)]
        [ColumnType("integer")]
        [Nullable]
        [ColumnComment(
            "The number of process starts waiting in the engine queue when the interval was written, raised by an activation rule that starts a process.")]
        [Key(11)]
        public int? Process { get; set; }
    }
}