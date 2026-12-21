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

namespace Jube.BackgroundJobs.Models
{
    using System.Threading.Tasks;

    internal sealed class JobWakeState
    {
        private readonly Lock gate = new();
        private bool pending;
        private TaskCompletionSource waiters = new(TaskCreationOptions.RunContinuationsAsynchronously);

        internal void Signal()
        {
            TaskCompletionSource released;

            lock (gate)
            {
                pending = true;
                released = waiters;
                waiters = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
            }

            released.TrySetResult();
        }

        internal Task? EnterAsync()
        {
            lock (gate)
            {
                if (!pending)
                {
#pragma warning disable VSTHRD003
                    return waiters.Task;
#pragma warning restore VSTHRD003
                }

                pending = false;

                return null;
            }
        }

        internal void Clear()
        {
            lock (gate)
            {
                pending = false;
            }
        }
    }
}