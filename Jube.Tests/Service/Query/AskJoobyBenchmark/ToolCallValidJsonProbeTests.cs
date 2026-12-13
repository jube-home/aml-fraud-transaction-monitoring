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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Reasoning.Models;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;
using Jube.Service.Query.AskJoobyBenchmark.Probes;
using Jube.Service.Query.AskJoobyBenchmark.Probes.Models;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.Service.Query.AskJoobyBenchmark
{
    [Trait("Category", "Service")]
    public sealed class ToolCallValidJsonProbeTests
    {
        private static readonly BenchmarkLimits limits = new(300, 6000000, 3, 400000, 40, 300, 60, 3, 20, 20, 0.8);

        private static ProbeContext Context(IChatClient client)
        {
            return new ProbeContext(client, "a-model", ThinkingDialect.None, false, 1, null, null, 4096, null,
                ProbeToolbox.Build(), string.Empty, string.Empty, limits, new ProbeTokenCounter());
        }

        [Fact]
        public async Task AModelThatCallsTheNamedToolWithTheArgumentsPassesAsync()
        {
            var result = await new ToolCallValidJsonProbe().RunAsync(Context(new ScriptedClient(Echo)),
                CancellationToken.None);

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Passed);
        }

        [Fact]
        public async Task AModelThatAnswersInTextInsteadOfCallingTheToolFailsAsync()
        {
            var result = await new ToolCallValidJsonProbe().RunAsync(
                Context(new ScriptedClient((_, _) => new ChatMessage(ChatRole.Assistant, "I would call it."))),
                CancellationToken.None);

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Failed);
        }

        [Fact]
        public async Task AModelThatCallsADifferentToolFailsAsync()
        {
            var result = await new ToolCallValidJsonProbe().RunAsync(
                Context(new ScriptedClient((_, _) => new ChatMessage(ChatRole.Assistant,
                    [new FunctionCallContent("c1", "NotTheTool", new Dictionary<string, object?>())]))),
                CancellationToken.None);

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Failed);
        }

        [Fact]
        public async Task AModelThatCallsTheToolWithoutTheRequiredArgumentsFailsAsync()
        {
            var result = await new ToolCallValidJsonProbe().RunAsync(
                Context(new ScriptedClient((prompt, _) => new ChatMessage(ChatRole.Assistant,
                    [new FunctionCallContent("c1", NameIn(prompt), new Dictionary<string, object?>())]))),
                CancellationToken.None);

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Failed);
        }

        [Fact]
        public async Task AnEndpointThatThrowsIsRecordedAsErroredAndNotAsAFailureAsync()
        {
            var result = await new ToolCallValidJsonProbe().RunAsync(
                Context(new ScriptedClient((_, _) => throw new InvalidOperationException("endpoint down"))),
                CancellationToken.None);

            result.Outcome.Should().Be(AskJoobyProbeOutcome.Errored);
        }

        [Fact]
        public async Task ACancelledTokenPropagatesInsteadOfBeingRecordedAsAnOutcomeAsync()
        {
            using var source = new CancellationTokenSource();
            await source.CancelAsync();

            var act = async () => await new ToolCallValidJsonProbe().RunAsync(
                // ReSharper disable once AccessToDisposedClosure
                Context(new ScriptedClient((_, _) => throw new OperationCanceledException(source.Token))),
                // ReSharper disable once AccessToDisposedClosure
                source.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
        }

        private static string NameIn(string prompt)
        {
            return Regex.Match(prompt, @"function (\S+) now").Groups[1].Value;
        }

        private static ChatMessage Echo(string prompt, ChatOptions options)
        {
            var name = NameIn(prompt);
            var json = prompt[(prompt.IndexOf('{') >= 0 ? prompt.IndexOf('{') : 0)..];
            json = json[..(json.LastIndexOf('}') + 1)];

            using var document = JsonDocument.Parse(json);

            var arguments = document.RootElement.EnumerateObject()
                .ToDictionary(p => p.Name, p => (object?)p.Value.Clone());

            return new ChatMessage(ChatRole.Assistant, [new FunctionCallContent("c1", name, arguments)]);
        }

        private sealed class ScriptedClient(Func<string, ChatOptions, ChatMessage> reply) : IChatClient
        {
            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                cancellationToken.ThrowIfCancellationRequested();

                var prompt = messages.Last().Text;

                return Task.FromResult(new ChatResponse(reply(prompt, options ?? new ChatOptions())));
            }

            public IAsyncEnumerable<ChatResponseUpdate> GetStreamingResponseAsync(IEnumerable<ChatMessage> messages,
                ChatOptions? options = null, CancellationToken cancellationToken = default)
            {
                throw new NotSupportedException();
            }

            public object? GetService(Type serviceType, object? serviceKey = null)
            {
                return null;
            }

            public void Dispose()
            {
            }
        }
    }
}
