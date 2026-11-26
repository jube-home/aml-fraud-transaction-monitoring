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
using System.Threading;
using System.Threading.Tasks;
using Jube.Service.Query.Graph.Jobs.Models;

namespace Jube.App.Code
{
    public sealed class GraphFirstBuildGate
    {
        private readonly TaskCompletionSource opened = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public bool IsOpen => opened.Task.IsCompleted;

        public void Observe(GraphBuildResult result)
        {
            if (result.Failure is null && result.Skipped is null && result.Complete)
            {
                opened.TrySetResult();
            }
        }

        public async Task<bool> WaitAsync(TimeSpan atMost, CancellationToken token, TimeProvider timeProvider = null)
        {
            try
            {
                await opened.Task.WaitAsync(atMost, timeProvider ?? TimeProvider.System, token).ConfigureAwait(false);

                return true;
            }
            catch (TimeoutException)
            {
                return false;
            }
        }
    }
}
