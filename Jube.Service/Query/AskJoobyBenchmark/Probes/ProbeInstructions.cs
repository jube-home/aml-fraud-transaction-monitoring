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
using System.Linq;
using Jube.AskJooby.Agents.Basic;
using Jube.AskJooby.Prompts;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public static class ProbeInstructions
    {
        public static string Root()
        {
            return InstructionsBuilder.Build(AgentDefinitions.All["general"].Instructions, 0);
        }

        public static string LargestLeaf()
        {
            var largest = AgentDefinitions.HierarchyToolNames.Keys
                .Where(AgentDefinitions.All.ContainsKey)
                .OrderByDescending(o => AgentDefinitions.All[o].Instructions.Length)
                .ThenBy(o => o, StringComparer.Ordinal)
                .First();

            return InstructionsBuilder.Build(AgentDefinitions.All[largest].Instructions, 1);
        }
    }
}
