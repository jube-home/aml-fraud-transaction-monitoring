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

using Jube.Dto.SoakProbe;

namespace Jube.Service.SoakProbe
{
    public sealed class SoakProbeService(SoakProbeRetention retention)
    {
        private const string DescriptorDirectory = "/proc/self/fd";

        public SoakProbeDto Collect(CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            GC.Collect(2, GCCollectionMode.Forced, true, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(2, GCCollectionMode.Forced, true, true);

            var live = GC.GetTotalMemory(false);
            var memory = GC.GetGCMemoryInfo(GCKind.FullBlocking);
            var generations = memory.GenerationInfo;

            using var process = System.Diagnostics.Process.GetCurrentProcess();

            return new SoakProbeDto(
                DateTime.UtcNow,
                Environment.MachineName,
                process.Id,
                process.StartTime.ToUniversalTime(),
                live,
                SizeAfter(generations, 2),
                SizeAfter(generations, 3),
                SizeAfter(generations, 4),
                memory.FragmentedBytes,
                memory.TotalCommittedBytes,
                process.WorkingSet64,
                process.PrivateMemorySize64,
                process.Threads.Count,
                Timer.ActiveCount,
                CountOpenDescriptors(),
                memory.FinalizationPendingCount,
                memory.PinnedObjectsCount,
                GC.CollectionCount(2),
                retention.Total);
        }

        public SoakProbeRetainDto Retain(long bytes)
        {
            var total = retention.Retain(bytes);

            return new SoakProbeRetainDto(bytes, total);
        }

        private static long SizeAfter(ReadOnlySpan<GCGenerationInfo> generations, int index)
        {
            return index < generations.Length ? generations[index].SizeAfterBytes : 0;
        }

        private static int CountOpenDescriptors()
        {
            return Directory.Exists(DescriptorDirectory)
                ? Directory.EnumerateFileSystemEntries(DescriptorDirectory).Count()
                : -1;
        }
    }
}