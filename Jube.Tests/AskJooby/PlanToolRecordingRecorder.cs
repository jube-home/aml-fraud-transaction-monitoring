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

using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading.Channels;
using System.Threading.Tasks;
using Jube.AskJooby.Observability.Interfaces;

namespace Jube.Test.AskJooby
{
    internal sealed class PlanToolRecordingRecorder : IRunRecorder
    {
        public List<(int Kind, string Detail)> Events { get; } = [];

        public Task<string> StartRunAsync(string agentType, int depth, string? parentRunId, string task,
            System.Threading.CancellationToken token = default)
        {
            return Task.FromResult("1");
        }

        public Task CompleteRunAsync(string runId, string status, string? result, long durationMs,
            System.Threading.CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        public Task RecordToolCallAsync(string runId, string toolName, string? argumentsJson, string? result,
            string status, long durationMs, System.Threading.CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        public Task RecordTurnEventAsync(string runId, int kindId, string detailJson,
            System.Threading.CancellationToken token = default)
        {
            Events.Add((kindId, detailJson));

            return Task.CompletedTask;
        }

        public Task RecordModelCallAsync(string runId, string model, int? inputTokens, int? outputTokens,
            long? cachedInputTokens, string? promptPrefixHash, string? usageCountsJson,
            long? promptDetailCachedTokens, string? finishReason, long durationMs, long? firstChunkMs,
            System.Threading.CancellationToken token = default)
        {
            return Task.CompletedTask;
        }
    }
}
