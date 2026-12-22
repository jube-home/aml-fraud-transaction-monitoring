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

namespace Jube.Dto.LocalCacheInstanceLru
{
    [GridEndpoint("LocalCacheInstanceLru", Title = "Local cache LRU counter", DefaultSort = "createdDate")]
    [GridSearch(Label = "Instance contains")]
    [MessagePackObject]
    public sealed record LocalCacheInstanceLruDto(
        [property: Key(0)]
        [property:
            Description(
                "Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        long Id,
        [property: Key(1)]
        [property:
            Description(
                "UTC timestamp these local cache figures were flushed.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Hostname of the node whose local cache these figures belong to; empty if the cache instance row is "
                + "gone.")]
        [property: ListColumn(Order = 20, Title = "Instance")]
        string? Instance,
        [property: Key(3)]
        [property:
            Description(
                "Size of the local cache at flush time, in bytes.")]
        [property: ListColumn(Order = 30, Title = "Size", Unit = "B", Format = GridFormat.Integer)]
        long Bytes,
        [property: Key(4)]
        [property:
            Description(
                "Number of entries in the local cache at flush time.")]
        [property: ListColumn(Order = 40, Title = "Entries", Format = GridFormat.Integer)]
        long Count,
        [property: Key(5)]
        [property:
            Description(
                "Bytes read from the local cache since the previous flush.")]
        [property: ListColumn(Order = 50, Title = "Requested", Unit = "B", Format = GridFormat.Integer)]
        long RequestBytes,
        [property: Key(6)]
        [property:
            Description(
                "Reads from the local cache since the previous flush.")]
        [property: ListColumn(Order = 60, Title = "Requests", Format = GridFormat.Integer)]
        long RequestCount,
        [property: Key(7)]
        [property:
            Description(
                "Bytes added to the local cache since the previous flush.")]
        [property: ListColumn(Order = 70, Title = "Added", Unit = "B", Format = GridFormat.Integer)]
        long AddBytes,
        [property: Key(8)]
        [property:
            Description(
                "Entries added to the local cache since the previous flush.")]
        [property: ListColumn(Order = 80, Title = "Adds", Format = GridFormat.Integer)]
        long AddCount,
        [property: Key(9)]
        [property:
            Description(
                "Bytes removed from the local cache since the previous flush.")]
        [property: ListColumn(Order = 90, Title = "Removed", Unit = "B", Format = GridFormat.Integer)]
        long RemoveBytes,
        [property: Key(10)]
        [property:
            Description(
                "Entries removed from the local cache since the previous flush.")]
        [property: ListColumn(Order = 100, Title = "Removes", Format = GridFormat.Integer)]
        long RemoveCount,
        [property: Key(11)]
        [property:
            Description(
                "Bytes evicted by the least-recently-used policy since the previous flush because the cache was full.")]
        [property: ListColumn(Order = 110, Title = "Evicted", Unit = "B", Format = GridFormat.Integer)]
        long EvictionBytes,
        [property: Key(12)]
        [property:
            Description(
                "Entries evicted by the least-recently-used policy since the previous flush because the cache was "
                + "full.")]
        [property: ListColumn(Order = 120, Title = "Evictions", Format = GridFormat.Integer)]
        long EvictionCount,
        [property: Key(13)]
        [property:
            Description(
                "Bytes replaced by updates since the previous flush.")]
        [property: ListColumn(Order = 130, Title = "Updated", Unit = "B", Format = GridFormat.Integer)]
        long UpdateBytes,
        [property: Key(14)]
        [property:
            Description(
                "Entries replaced by updates since the previous flush.")]
        [property: ListColumn(Order = 140, Title = "Updates", Format = GridFormat.Integer)]
        long UpdateCount);
}