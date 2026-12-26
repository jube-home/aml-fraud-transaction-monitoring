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
using MessagePack;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global

namespace Jube.Dto.SoakProbe
{
    [MessagePackObject]
    public sealed record SoakProbeDto(
        [property: Key(0)]
        [property: Description("UTC timestamp of the reading, taken after the forced collections.")]
        DateTime Utc,
        [property: Key(1)]
        [property: Description("Name of the machine the process runs on.")]
        string Machine,
        [property: Key(2)]
        [property: Description("Operating system process identifier, which changes when the process restarts.")]
        int Pid,
        [property: Key(3)]
        [property: Description("UTC timestamp the process started.")]
        DateTime ProcessStartedUtc,
        [property: Key(4)]
        [property: Description("Managed bytes still reachable after two forced blocking compacting collections.")]
        long LiveBytes,
        [property: Key(5)]
        [property: Description("Bytes of generation 2 after the last full blocking collection.")]
        long Gen2Bytes,
        [property: Key(6)]
        [property: Description("Bytes of the large object heap after the last full blocking collection.")]
        long LohBytes,
        [property: Key(7)]
        [property: Description("Bytes of the pinned object heap after the last full blocking collection.")]
        long PohBytes,
        [property: Key(8)]
        [property:
            Description("Bytes of the managed heap that are fragmented after the last full blocking collection.")]
        long FragmentedBytes,
        [property: Key(9)]
        [property: Description("Bytes the managed heap has committed from the operating system.")]
        long CommittedBytes,
        [property: Key(10)]
        [property: Description("Working set of the process in bytes.")]
        long WorkingSetBytes,
        [property: Key(11)]
        [property: Description("Private bytes of the process.")]
        long PrivateBytes,
        [property: Key(12)]
        [property: Description("Operating system threads of the process.")]
        int ThreadCount,
        [property: Key(13)]
        [property: Description("Timers that are currently active in the process.")]
        long TimerCount,
        [property: Key(14)]
        [property: Description("Open file descriptors of the process, or -1 where the platform cannot list them.")]
        int OpenHandles,
        [property: Key(15)]
        [property: Description("Objects waiting for finalisation after the last full blocking collection.")]
        long FinalizationPending,
        [property: Key(16)]
        [property: Description("Pinned objects after the last full blocking collection.")]
        long PinnedObjects,
        [property: Key(17)]
        [property: Description("Generation 2 collections since the process started.")]
        int Gen2Collections,
        [property: Key(18)]
        [property: Description("Bytes deliberately retained through the retain route, held until the process ends.")]
        long RetainedBytes);
}