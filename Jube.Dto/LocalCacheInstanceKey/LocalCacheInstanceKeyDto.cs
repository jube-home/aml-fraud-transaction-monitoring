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

namespace Jube.Dto.LocalCacheInstanceKey
{
    [GridEndpoint("LocalCacheInstanceKey", Title = "Local cache key counter", DefaultSort = "createdDate")]
    [GridSearch(Label = "Instance or key contains")]
    [GridRatio("missRatio", nameof(Misses), nameof(Requests), Title = "Miss ratio", Order = 45,
        Format = GridFormat.Percent)]
    [MessagePackObject]
    public sealed record LocalCacheInstanceKeyDto(
        [property: Key(0)]
        [property:
            Description(
                "Server-assigned identifier of the row, most recent first when listed.")]
        [property: ListColumn(Hidden = true)]
        long Id,
        [property: Key(1)]
        [property:
            Description(
                "UTC timestamp the counters for this key were flushed.")]
        [property: ListColumn(Order = 10, Title = "Created date")]
        [property: GridTimeRange]
        DateTime CreatedDate,
        [property: Key(2)]
        [property:
            Description(
                "Hostname of the node whose local cache these counters belong to; empty if the cache instance row is "
                + "gone.")]
        [property: ListColumn(Order = 20, Title = "Instance")]
        string? Instance,
        [property: Key(3)]
        [property:
            Description(
                "Structural cache key the counters belong to, for example Payload:<model id>:<identifier>. Never a "
                + "transaction value.")]
        [property: ListColumn(Order = 30, Title = "Key")]
        string? Key,
        [property: Key(4)]
        [property:
            Description(
                "Requests for this key since the previous flush.")]
        [property: ListColumn(Order = 40, Title = "Requests", Format = GridFormat.Integer)]
        long Requests,
        [property: Key(5)]
        [property:
            Description(
                "Requests for this key that missed the local cache and went to the remote cache since the previous "
                + "flush.")]
        [property: ListColumn(Order = 50, Title = "Misses", Format = GridFormat.Integer)]
        long Misses,
        [property: Key(6)]
        [property:
            Description(
                "Total time spent unpacking cached values for this key since the previous flush, in microseconds.")]
        [property: ListColumn(Order = 60, Title = "Unpack", Unit = "µs", Format = GridFormat.Integer)]
        long UnpackResponseTime,
        [property: Key(7)]
        [property:
            Description(
                "Hash-set subscription events applied to this key's local cache since the previous flush.")]
        [property: ListColumn(Order = 70, Title = "Hash-set subscriptions", Format = GridFormat.Integer)]
        long HashSetSubscriptions,
        [property: Key(8)]
        [property:
            Description(
                "Hash removals applied to this key since the previous flush.")]
        [property: ListColumn(Order = 80, Title = "Hash removes", Format = GridFormat.Integer)]
        long HashRemove,
        [property: Key(9)]
        [property:
            Description(
                "Hash removals that found nothing in the local cache since the previous flush.")]
        [property: ListColumn(Order = 90, Title = "Hash remove misses", Format = GridFormat.Integer)]
        long HashRemoveMiss,
        [property: Key(10)]
        [property:
            Description(
                "Hash removals received through a subscription since the previous flush.")]
        [property: ListColumn(Order = 100, Title = "Hash remove subscriptions", Format = GridFormat.Integer)]
        long HashRemoveSubscription,
        [property: Key(11)]
        [property:
            Description(
                "Subscription hash removals that found nothing in the local cache since the previous flush.")]
        [property: ListColumn(Order = 110, Title = "Hash remove subscription misses", Format = GridFormat.Integer)]
        long HashRemoveSubscriptionMiss,
        [property: Key(12)]
        [property:
            Description(
                "Requests that missed both the local and the remote cache since the previous flush.")]
        [property: ListColumn(Order = 120, Title = "Dual misses", Format = GridFormat.Integer)]
        long DualMiss);
}