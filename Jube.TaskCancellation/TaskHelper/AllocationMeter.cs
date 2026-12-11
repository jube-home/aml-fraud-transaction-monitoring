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

using System.Runtime.CompilerServices;

namespace Jube.TaskCancellation.TaskHelper
{
    public static class AllocationMeter
    {
        private static readonly AsyncLocal<StrongBox<long>?> current = new(OnCurrentChanged);

        [ThreadStatic] private static long mark;

        public static void Begin()
        {
            if (current.Value == null)
            {
                Isolate();
            }
        }

        public static void Isolate()
        {
            current.Value = new StrongBox<long>(GC.GetAllocatedBytesForCurrentThread());
        }

        public static long AllocatedBytes()
        {
            var thread = GC.GetAllocatedBytesForCurrentThread();
            var meter = current.Value;

            return meter == null ? thread : Interlocked.Read(ref meter.Value) + thread - mark;
        }

        private static void OnCurrentChanged(AsyncLocalValueChangedArgs<StrongBox<long>?> args)
        {
            var thread = GC.GetAllocatedBytesForCurrentThread();

            if (args.PreviousValue != null)
            {
                Interlocked.Add(ref args.PreviousValue.Value, thread - mark);
            }

            mark = thread;
        }
    }
}
