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
using Jube.Service.Query.AskJoobyRunMonitor;

namespace Jube.Service.AskJoobyConversation
{
    public static class AskJoobyResumeDigest
    {
        public const int MaximumItems = 12;
        public const int ArgumentCharacters = 100;
        public const int ResultCharacters = 160;
        public const int ReportCharacters = 240;

        private static readonly HashSet<string> bookkeeping = new(StringComparer.Ordinal)
        {
            "WritePlan", "SpawnAgent", "SpawnAgents", "DescribeSystemContext"
        };

        public static async Task<string> BuildAsync(DbContext dbContext, int rootRunId, int maximumCharacters,
            CancellationToken token = default)
        {
            var facts = await new GetAskJoobyRunMonitorTurnFactsQuery(dbContext)
                .ExecuteAsync([rootRunId], true, token).ConfigureAwait(false);

            return Build(facts, rootRunId, maximumCharacters);
        }

        public static string Build(GetAskJoobyRunMonitorTurnFactsQueryDto facts, int rootRunId, int maximumCharacters)
        {
            var lines = new List<string>();

            var calls = facts.ToolCalls
                .Where(w => w.RunId == rootRunId
                            && !bookkeeping.Contains(w.ToolName ?? string.Empty)
                            && AskJoobyRunPathBuilder.ToolStatusId(w.StatusId) != (int)AskJoobyToolCallStatus.Running
                            && !string.IsNullOrWhiteSpace(w.Result))
                .OrderBy(o => o.Id)
                .Take(MaximumItems);

            foreach (var call in calls)
            {
                var outcome = AskJoobyRunPathBuilder.ToolStatusId(call.StatusId) == (int)AskJoobyToolCallStatus.Failed ? "failed" : "returned";

                lines.Add($"- {call.ToolName}({Head(call.Arguments, ArgumentCharacters)}) {outcome}: "
                          + Head(call.Result, ResultCharacters));
            }

            var reports = facts.Runs
                .Where(w => w.ParentRunId is not null && !string.IsNullOrWhiteSpace(w.Result))
                .OrderBy(o => o.Id)
                .Take(MaximumItems);

            foreach (var report in reports)
            {
                lines.Add($"- {report.AgentType} reported: {Head(report.Result, ReportCharacters)}");
            }

            if (lines.Count == 0)
            {
                return string.Empty;
            }

            var digest = new StringBuilder();

            foreach (var line in lines)
            {
                if (maximumCharacters > 0 && digest.Length + line.Length + 1 > maximumCharacters && digest.Length > 0)
                {
                    digest.AppendLine("- (more evidence was gathered than fits here)");

                    break;
                }

                digest.AppendLine(line);
            }

            return digest.ToString().TrimEnd();
        }

        private static string Head(string? text, int characters)
        {
            var single = string.Join(' ', (text ?? string.Empty).Split((char[]?)null,
                StringSplitOptions.RemoveEmptyEntries));

            return single.Length <= characters ? single : single[..characters].TrimEnd() + "...";
        }
    }
}
