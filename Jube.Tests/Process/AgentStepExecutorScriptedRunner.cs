/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;

namespace Jube.Test.Process
{
    internal sealed class AgentStepExecutorScriptedRunner(Func<AgentTurnRequest, AgentTurnResult> body)
        : IAgentTurnRunner
    {
        private int runs;

        public int Runs => Volatile.Read(ref runs);

        public Task<AgentTurnResult> RunAsync(AgentTurnRequest request, CancellationToken token)
        {
            Interlocked.Increment(ref runs);

            return Task.FromResult(body(request));
        }
    }
}