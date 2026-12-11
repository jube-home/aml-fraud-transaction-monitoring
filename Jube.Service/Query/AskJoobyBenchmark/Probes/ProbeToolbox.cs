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
using System.Collections.Generic;
using System.Linq;
using Jube.AskJooby.Agents.Basic;
using Jube.Service.Agent.PageAgentToolBinder;
using Microsoft.Extensions.AI;

namespace Jube.Service.Query.AskJoobyBenchmark.Probes
{
    public static class ProbeToolbox
    {
        public const int Size = 15;

        public static IReadOnlyList<AITool> Build()
        {
            var leaf = AgentDefinitions.HierarchyToolNames.OrderBy(o => o.Key, StringComparer.Ordinal)
                .First(f => f.Value.Count == Size && f.Value.All(a => ServiceOperationIndex.All.ContainsKey(a)));

            var tools = new List<AITool>();

            foreach (var name in leaf.Value)
            {
                var function = AIFunctionFactory.Create(ServiceOperationIndex.Get(name).Method,
                    _ => throw new InvalidOperationException("A probe tool is a declaration and is never invoked."),
                    new AIFunctionFactoryOptions { Name = name, ExcludeResultSchema = true });

                tools.Add(AIFunctionFactory.CreateDeclaration(name, function.Description, function.JsonSchema));
            }

            return tools;
        }
    }
}
