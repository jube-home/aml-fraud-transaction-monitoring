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

using Jube.AskJooby.Agents.Basic;

namespace Jube.AskJooby.Prompts
{
    public static class PromptAdditionScopes
    {
        public const string All = "All";
        public const string Narrative = "Narrative";
        public const string Triage = "Triage";
        public const string Validator = "validator";

        public static IReadOnlyList<string> Known()
        {
            return
            [
                All, Narrative, Triage,
                .. AgentDefinitions.All.Keys
                    .Concat(AgentDefinitions.HierarchyDomainOf.Keys)
                    .Concat(AgentDefinitions.HierarchyDomainOf.Values)
                    .Where(name => !string.Equals(name, Validator, StringComparison.Ordinal))
                    .Distinct(StringComparer.Ordinal)
                    .OrderBy(name => name, StringComparer.Ordinal)
            ];
        }

        public static bool IsKnown(string? scope)
        {
            return scope is not null && Known().Contains(scope, StringComparer.Ordinal);
        }

        public static bool AppliesToAgent(string scope, string agentType)
        {
            return string.Equals(scope, All, StringComparison.Ordinal)
                   || string.Equals(scope, agentType, StringComparison.Ordinal);
        }
    }
}
