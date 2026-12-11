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
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    public sealed class FactIfRespOrchestratorSentinelAttribute : FactAttribute
    {
        public const string Variable = "RESP_ORCHESTRATOR_TEST_REDIS_SENTINEL";

        public FactIfRespOrchestratorSentinelAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(Variable))
                || string.IsNullOrWhiteSpace(
                    Environment.GetEnvironmentVariable(FactIfRespOrchestratorRedisAttribute.Variable)))
            {
                Skip = $"Needs a throwaway Sentinel: set {Variable} to its host:port and " +
                       $"{FactIfRespOrchestratorRedisAttribute.Variable} to the Redis nodes it may watch.";
            }
        }
    }
}
