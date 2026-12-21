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

using System.Text;
using Jube.AskJooby.Control;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyRunMonitor;
using Jube.Service.Query.AskJoobyRunMonitor.Models;

namespace Jube.Service.AskJoobyTurnControl
{
    public static class AskJoobyTurnDigest
    {
        public const int MaximumLines = 12;

        public static async Task<string> BuildAsync(DbContext dbContext, int rootRunId,
            CancellationToken token = default)
        {
            var text = new StringBuilder();

            text.AppendLine("Stopped before a summary could be written. What follows is taken from the record of the "
                            + "turn, not written by the model, so check it before relying on it.");

            try
            {
                var facts = await new GetAskJoobyRunMonitorTurnFactsQuery(dbContext)
                    .ExecuteAsync([rootRunId], false, token).ConfigureAwait(false);

                var root = facts.Runs.FirstOrDefault(f => f.Id == rootRunId);

                if (root is not null)
                {
                    var turn = AskJoobyRunMonitorTurnBuilder.Assemble(root, facts,
                        DateTime.UtcNow.AddSeconds(-TurnLiveness.StaleSeconds));

                    Describe(text, turn);
                }
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                text.AppendLine();
                text.AppendLine("The record of the turn could not be read.");
            }

            text.AppendLine();
            text.Append("Ask Jooby to carry on and it will pick the work up from here.");

            return text.ToString();
        }

        private static void Describe(StringBuilder text, AskJoobyRunMonitorTurn turn)
        {
            var steps = turn.Path.Path.Steps;

            text.AppendLine();

            if (steps.Count == 0)
            {
                text.AppendLine("No plan had been written.");
            }
            else
            {
                text.AppendLine("The plan:");

                foreach (var step in steps.Take(MaximumLines))
                {
                    text.AppendLine($"{step.Number}. {step.Step} ({(AskJoobyRunMonitorPathStepStatus)step.StatusId})");
                }
            }

            var tools = turn.ToolCalls
                .GroupBy(g => g.ToolName, StringComparer.Ordinal)
                .OrderByDescending(o => o.Count())
                .ThenBy(o => o.Key, StringComparer.Ordinal)
                .Take(MaximumLines)
                .ToList();

            text.AppendLine();

            if (tools.Count == 0)
            {
                text.AppendLine("No tools had been called.");
            }
            else
            {
                text.AppendLine("Tools called:");

                foreach (var tool in tools)
                {
                    var failed = tool.Count(c =>
                        AskJoobyRunPathBuilder.ToolStatusId(c.StatusId) == (int)AskJoobyToolCallStatus.Failed);

                    text.AppendLine(failed == 0
                        ? $"- {tool.Key}, {tool.Count()} time(s)"
                        : $"- {tool.Key}, {tool.Count()} time(s), {failed} failed");
                }
            }

            var agents = turn.Runs.Where(w => w.ParentRunId is not null).Select(s => s.AgentType)
                .Distinct(StringComparer.Ordinal).Take(MaximumLines).ToList();

            if (agents.Count <= 0)
            {
                return;
            }

            text.AppendLine();
            text.AppendLine("Specialists sent out: " + string.Join(", ", agents) + ".");
        }
    }
}