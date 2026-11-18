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
using FluentAssertions;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Observability.Interfaces;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class PersistedAiFunctionStartRowTests
    {
        [Fact]
        public async Task ARowIsWrittenBeforeTheToolRunsSoAHungToolStillLeavesATraceAsync()
        {
            var recorder = new RecordingRunRecorder();
            var rowExistedWhileRunning = false;

            var function = new PersistedAiFunction(
                AIFunctionFactory.Create(() =>
                {
                    rowExistedWhileRunning = recorder.Started.Count == 1 && recorder.Completed.Count == 0;

                    return "done";
                }, "DoWork"), recorder, "7");

            await function.InvokeAsync(new AIFunctionArguments());

            rowExistedWhileRunning.Should().BeTrue(
                "a tool that never returns would otherwise leave nothing at all in the audit");

            recorder.Started.Should().ContainSingle().Which.Should().Be(("7", "DoWork"));
            recorder.Completed.Should().ContainSingle().Which.Should().Be((100, "done", "Completed"));
            recorder.Legacy.Should().BeEmpty("the legacy single insert is only for recorders that cannot start a row");
        }

        [Fact]
        public async Task AFailedToolClosesItsRowAsFailedAndStillThrowsAsync()
        {
            var recorder = new RecordingRunRecorder();

            var function = new PersistedAiFunction(
                AIFunctionFactory.Create((Func<string>)(() => throw new InvalidOperationException("boom")),
                    "Breaks"), recorder, "7");

            var act = async () => await function.InvokeAsync(new AIFunctionArguments());

            await act.Should().ThrowAsync<InvalidOperationException>();

            recorder.Completed.Should().ContainSingle().Which.Status.Should().Be("Failed");
        }

        [Fact]
        public async Task ACancelledToolStillClosesItsRowBecauseTheCloseIgnoresTheCancelledTokenAsync()
        {
            var recorder = new RecordingRunRecorder();
            using var cancellation = new CancellationTokenSource();

            var function = new PersistedAiFunction(
                AIFunctionFactory.Create(async (CancellationToken token) =>
                {
                    await cancellation.CancelAsync();
                    token.ThrowIfCancellationRequested();

                    return "never";
                }, "Hangs"), recorder, "7");

            var act = async () => await function.InvokeAsync(new AIFunctionArguments(), cancellation.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();

            recorder.Completed.Should().ContainSingle();
            recorder.CompletedWithCancelledToken.Should().BeFalse();
        }

        [Fact]
        public async Task ARecorderThatCannotStartARowStillGetsTheSingleInsertAsync()
        {
            var recorder = new RecordingRunRecorder { CanStart = false };

            var function = new PersistedAiFunction(
                AIFunctionFactory.Create(() => "done", "DoWork"), recorder, "7");

            await function.InvokeAsync(new AIFunctionArguments());

            recorder.Started.Should().BeEmpty();
            recorder.Legacy.Should().ContainSingle().Which.Should().Be(("7", "DoWork", "done", "Completed"));
        }

        private sealed class RecordingRunRecorder : IRunRecorder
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
}
