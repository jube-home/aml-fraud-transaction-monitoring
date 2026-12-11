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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Engine.EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload.TasksPerformance
{
    using MessagePack;
    [MessagePackObject]
    public class WriteTasksPerformance
    {
        [Key(0)]
        public TaskPerformance CachePayloadLatestUpsertAsync { get; set; }
        [Key(1)]
        public TaskPerformance CachePayloadUpsertAsync { get; set; }
        [Key(2)]
        public TaskPerformance CachePayloadInsertAsync { get; set; }
        [Key(3)]
        public TaskPerformance CacheTtlCounterEntryUpsertAsync { get; set; }
        [Key(4)]
        public TaskPerformance CacheTtlCounterEntryIncrementAsync { get; set; }
        [Key(5)]
        public TaskPerformance CacheSanctionInsertAsync { get; set; }
        [Key(6)]
        public TaskPerformance UpsertReferenceDateAsync { get; set; }
    }
}