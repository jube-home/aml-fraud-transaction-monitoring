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
using System.Threading;
using System.Threading.Tasks;
using Jube.AskJooby.Observability.Interfaces;
using Microsoft.Extensions.AI;

namespace Jube.Test.AskJooby
{
    internal sealed class RecordingRunRecorder : IRunRecorder
    {
        public bool CanStart { get; init; } = true;
        public List<(string RunId, string Tool)> Started { get; } = [];
        public List<(int Id, string? Result, string Status)> Completed { get; } = [];
        public List<(string RunId, string Tool, string? Result, string Status)> Legacy { get; } = [];
        public bool CompletedWithCancelledToken { get; private set; }

        public Task<string> StartRunAsync(string agentType, int depth, string? parentRunId, string task,
            CancellationToken token = default)
        {
            return Task.FromResult("1");
        }

        public Task CompleteRunAsync(string runId, string status, string? result, long durationMs,
            CancellationToken token = default)
        {
            return Task.CompletedTask;
        }

        public Task<int?> StartToolCallAsync(string runId, string toolName, string? argumentsJson,
            CancellationToken token = default)
        {
            if (!CanStart)
            {
                return Task.FromResult<int?>(null);
            }

            Started.Add((runId, toolName));

            return Task.FromResult<int?>(100);
        }

        public Task CompleteToolCallAsync(int toolCallId, string? result, string status, long durationMs,
            CancellationToken token = default)
        {
            CompletedWithCancelledToken = token.IsCancellationRequested;
            Completed.Add((toolCallId, result, status));

            return Task.CompletedTask;
        }

        public Task RecordToolCallAsync(string runId, string toolName, string? argumentsJson, string? result,
            string status, long durationMs, CancellationToken token = default)
        {
            Legacy.Add((runId, toolName, result, status));

            return Task.CompletedTask;
        }

        public Task RecordModelCallAsync(string runId, string model, int? inputTokens, int? outputTokens,
            long? cachedInputTokens, string? promptPrefixHash, string? usageCountsJson,
            long? promptDetailCachedTokens, string? finishReason, long durationMs, long? firstChunkMs,
            CancellationToken token = default)
        {
            return Task.CompletedTask;
        }
    }
}
