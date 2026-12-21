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

using System.Collections.Generic;
using System.Linq;
using Jube.Test.AskJooby.Scenario;

namespace Jube.Test.AskJooby.Planning
{
    public static class PlanScripts
    {
        public const string Ask =
            "Count the EntityAnalysisModel rows for tenant PLAN-G2 created between 2026-01-01 and 2026-03-31 and say which model has the most";

        public const string Stable = "assistant-admin";

        public static ScriptStep.ToolCall WritePlan(string? reason, params (string Step, string Status)[] steps)
        {
            return Build(reason, null, steps);
        }

        public static ScriptStep.ToolCall WritePlanForStable(string? reason,
            params (string Step, string Status)[] steps)
        {
            return Build(reason, Stable, steps);
        }

        private static ScriptStep.ToolCall Build(string? reason, string? stable, (string Step, string Status)[] steps)
        {
            var arguments = new Dictionary<string, object?>
            {
                ["steps"] = steps.Select(s => new Dictionary<string, object?>
                {
                    ["step"] = s.Step, ["check"] = "The result comes back", ["status"] = s.Status,
                    ["stable"] = stable, ["specialist"] = stable
                }).ToList()
            };

            if (reason is not null)
            {
                arguments["reason"] = reason;
            }

            return new ScriptStep.ToolCall("WritePlan", arguments);
        }

        public static ScriptStep.ToolCall WritePlanMixed(
            params (string Step, string Status, string? Specialist)[] steps)
        {
            var arguments = new Dictionary<string, object?>
            {
                ["steps"] = steps.Select(s => new Dictionary<string, object?>
                {
                    ["step"] = s.Step, ["check"] = "The result comes back", ["status"] = s.Status,
                    ["specialist"] = s.Specialist
                }).ToList()
            };

            return new ScriptStep.ToolCall("WritePlan", arguments);
        }

        public static ScriptStep.ToolCall Spawn(string agentType, string task)
        {
            return new ScriptStep.ToolCall("SpawnAgent", new Dictionary<string, object?>
            {
                ["agentType"] = agentType, ["task"] = task
            });
        }
    }
}