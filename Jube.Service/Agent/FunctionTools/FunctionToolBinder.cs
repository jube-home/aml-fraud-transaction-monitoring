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

using Jube.AskJooby.Agents.Basic.Models;
using Jube.AskJooby.DataCache.Interfaces;
using Jube.AskJooby.Security.Models;
using Jube.Service.Agent.FunctionTools.Models;
using Jube.Service.Helpers.ClockAndIdentifiers;
using Microsoft.Extensions.AI;

namespace Jube.Service.Agent.FunctionTools
{
    public static class FunctionToolBinder
    {
        public static IReadOnlyList<AgentToolDefinition> Bind(IReadOnlyList<string> toolNames,
            IToolResultCache? resultCache = null, int maxToolResultCharacters = 6000,
            TimeProvider? timeProvider = null)
        {
            var wanted = new HashSet<string>(toolNames, StringComparer.Ordinal);
            var clock = new ClockAndIdentifiersTools(timeProvider);
            var tools = new List<AgentToolDefinition>();

            foreach (var descriptor in FunctionToolCatalogue.All)
            {
                if (!wanted.Contains(descriptor.ToolName)
                    || FunctionToolBindingExclusions.Reasons.ContainsKey(descriptor.ToolName)
                    || !TryTarget(descriptor, clock, out var target))
                {
                    continue;
                }

                var function = AIFunctionFactory.Create(descriptor.Method, target, new AIFunctionFactoryOptions
                {
                    Name = descriptor.ToolName,
                    Description = descriptor.Description,
                    ExcludeResultSchema = true
                });

                tools.Add(new AgentToolDefinition(
                    new FunctionToolBoundAiFunction(function, resultCache, maxToolResultCharacters),
                    FunctionToolPermissions.Required, ToolResultProvenance.CallerSupplied));
            }

            return tools;
        }

        private static bool TryTarget(FunctionToolDescriptor descriptor, ClockAndIdentifiersTools clock,
            out object? target)
        {
            target = descriptor.Method.IsStatic || descriptor.GroupType != typeof(ClockAndIdentifiersTools)
                ? null
                : clock;

            return descriptor.Method.IsStatic || target is not null;
        }
    }
}