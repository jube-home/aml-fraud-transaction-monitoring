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

namespace Jube.AskJooby.Drift
{
    public static class DriftExemptions
    {
        private const string TrainingMarker = "advanced-analytics-training";

        private static readonly IReadOnlySet<string> workflowTools = new HashSet<string>(StringComparer.Ordinal)
        {
            "GetGraphWorkflow",
            "FindGraphWorkflow",
            "GetWorkflowProgress"
        };

        public static bool IsTrainingAgent(string? agentType)
        {
            return agentType?.Contains(TrainingMarker, StringComparison.OrdinalIgnoreCase) == true;
        }

        public static bool IsWorkflowTool(string toolName)
        {
            return workflowTools.Contains(toolName);
        }
    }
}
