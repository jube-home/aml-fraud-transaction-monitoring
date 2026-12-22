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

using System.Globalization;
using System.Threading.Channels;
using Jube.AskJooby.Agents.Models;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Planning.Models;

namespace Jube.AskJooby.Planning
{
    public static class PlanProgress
    {
        public static async Task AnnounceAsync(PlanApplyResult result, string? reason, bool automatic,
            IRunRecorder? recorder, string? runId, ChannelWriter<AgentStreamItem>? channel, CancellationToken token)
        {
            var json = PlanText.ToJson(result.Snapshot, reason, result.Changes,
                result.Outcome == PlanApplyOutcome.Replanned, automatic);

            if (recorder is not null && runId is not null)
            {
                await recorder.RecordTurnEventAsync(runId,
                    (int)(result.Outcome == PlanApplyOutcome.Created
                        ? PlanEventKind.PlanWritten
                        : PlanEventKind.PlanUpdated),
                    json, token).ConfigureAwait(false);
            }

            if (channel is not null)
            {
                await channel.WriteAsync(new AgentStreamItem(
                    AgentStreamItemKind.Plan,
                    $"Plan: {result.Snapshot.DoneCount.ToString(CultureInfo.InvariantCulture)} of "
                    + $"{result.Snapshot.Steps.Count.ToString(CultureInfo.InvariantCulture)} steps done",
                    Detail: json), token).ConfigureAwait(false);
            }
        }
    }
}