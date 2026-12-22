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

using System.ComponentModel;
using Jube.Dto.Forms;
using Jube.Dto.Options;
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Dto.CachePayloadLatestRemovalBatch
{
    [GridEndpoint("CachePayloadLatestRemovalBatch", Title = "Cache payload latest removal batch",
        DefaultSort = "createdDate")]
    [GridSearch(Label = "Model name, key or identifier contains")]
    [MessagePackObject]
    public sealed record CachePayloadLatestRemovalBatchDto(
        [property: Key(0)]
        [property:
            Description(
                "Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        long Id,
        [property: Key(1)]
        [property:
            Description(
                "UTC timestamp the pruning pass began and its row was written.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Name of the Entity Analysis Model whose latest-payload cache was pruned; empty if the model no "
                + "longer exists.")]
        [property: ListColumn(Order = 20, Title = "Entity Analysis Model")]
        string? ModelName,
        [property: Key(3)]
        [property:
            Description(
                "Name of the latest count the pass pruned. This is the configured counter name, never a value taken "
                + "from a transaction.")]
        [property: ListColumn(Order = 30, Title = "Latest count")]
        string? Key,
        [property: Key(4)]
        [property:
            Description(
                "The reference date the pruning pass used as its 'now' when deciding which entries had expired.")]
        [property: ListColumn(Order = 40, Title = "Reference date", Format = GridFormat.DateTime)]
        DateTime? ReferenceDate,
        [property: Key(5)]
        [property:
            Description(
                "How many expired sorted-set entries this pass removed from the latest-payload cache.")]
        [property: ListColumn(Order = 50, Title = "Expired entries", Format = GridFormat.Integer)]
        long ExpiredSortedSetCount,
        [property: Key(6)]
        [property:
            Description(
                "Reference date of the oldest entry the pass removed.")]
        [property: ListColumn(Order = 60, Title = "Oldest expired", Format = GridFormat.DateTime)]
        DateTime? FirstExpiredSortedSetReferenceDate,
        [property: Key(7)]
        [property:
            Description(
                "Reference date of the newest entry the pass removed.")]
        [property: ListColumn(Order = 70, Title = "Newest expired", Format = GridFormat.DateTime)]
        DateTime? LastExpiredSortedSetReferenceDate,
        [property: Key(8)]
        [property:
            Description(
                "UTC time the pass finished; empty while it is running or if it ended without finishing.")]
        [property: ListColumn(Order = 80, Title = "Finished", Format = GridFormat.DateTime)]
        DateTime? FinishedDate,
        [property: Key(9)]
        [property:
            Description(
                "How long the batch took, in milliseconds, from the row being created to the batch being finished; "
                + "empty while the batch is unfinished or if it never finished.")]
        [property: ListColumn(Order = 90, Title = "Duration", Unit = "ms", Format = GridFormat.Integer)]
        long? DurationMilliseconds,
        [property: Key(10)]
        [property:
            Description(
                "Identifier of the Entity Analysis Model whose latest-payload cache was pruned.")]
        [property: ListColumn(Hidden = true)]
        Guid EntityAnalysisModelGuid);
}