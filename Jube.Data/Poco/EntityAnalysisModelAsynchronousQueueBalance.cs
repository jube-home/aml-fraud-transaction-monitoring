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
        "Depth of the archive and activation watcher queues for one model on one instance at a point in time.")]
    [PrimaryKeyConstraint("PK_EntityAnalysisModelAsynchronousQueueBalance")]
    [TableIndex("IX_EntityAnalysisModelAsynchronousQueueBalance_CreatedDate", ["CreatedDate"])]
    [TableIndex("IX_EntityAnalysisModelAsynchronousQueueBalance_EntityAnalysisMo", ["EntityAnalysisModelGuid"])]
    public class EntityAnalysisModelAsynchronousQueueBalance
    {
        [Column(Order = 1)]
        [ColumnType("integer")]
        [NotNull]
        [PrimaryKey]
        [Identity]
        [ColumnIdentity(IdentityGeneration.Always)]
        [Key(0)]
        public int Id { get; set; }

        [Column(Order = 6)]
        [ColumnType("uuid")]
        [Nullable]
        [Key(1)]
        public Guid EntityAnalysisModelGuid { get; set; }

        [Column(Order = 3)]
        [ColumnType("timestamp without time zone")]
        [Nullable]
        [Key(2)]
        public DateTime? CreatedDate { get; set; }

        [Column(Order = 4)]
        [ColumnType("integer")]
        [Nullable]
        [Key(3)]
        public int? Archive { get; set; }

        [Column(Order = 5)]
        [ColumnType("integer")]
        [Nullable]
        [Key(4)]
        public int? ActivationWatcher { get; set; }

        [Column(Order = 2)]
        [ColumnType("text")]
        [Nullable]
        [Key(5)]
        public string Instance { get; set; }

        [Column(Order = 7)]
        [ColumnType("integer")]
        [Nullable]
        [Key(7)]
        public int? ImplicitAsyncOverdue { get; set; }

        [Association(ThisKey = "EntityAnalysisModelGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(6)]
        public EntityAnalysisModel EntityAnalysisModel { get; set; }
    }
}