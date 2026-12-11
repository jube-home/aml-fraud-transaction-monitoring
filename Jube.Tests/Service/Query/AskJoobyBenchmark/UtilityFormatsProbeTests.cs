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
    public sealed class UtilityFormatsProbeTests
    {
        private static readonly BenchmarkLimits limits = new(300, 6000000, 3, 400000, 40, 300, 60, 3, 20, 20, 0.8);

        private static async Task<AskJoobyProbeOutcome> RunAsync(string title, string suggestions, string router)
        {
            var client = new Scripted(prompt => prompt.Contains("chat title") ? title
                : prompt.Contains("follow-up") ? suggestions : router);

            var context = new ProbeContext(client, "a-model", ThinkingDialect.None, false, 1, null, null, 4096, null,
                [], string.Empty, string.Empty, limits, new ProbeTokenCounter());

            return (await new UtilityFormatsProbe().RunAsync(context, CancellationToken.None)).Outcome;
        }

        [Fact]
        public async Task AnEmptySuggestionsReplyIsAcceptedBecausePlatformTreatsItAsNothingToSuggestAsync()
        {
            (await RunAsync("Payment held overnight", string.Empty, "case-analyst")).Should()
                .Be(AskJoobyProbeOutcome.Passed);
        }

        [Fact]
        public async Task TwoOrThreePlainSuggestionLinesPassAsync()
        {
            (await RunAsync("Payment held overnight", "Raise the limit?\nShow the rule?", "case-analyst")).Should()
                .Be(AskJoobyProbeOutcome.Passed);
        }

        [Fact]
        public async Task BulletedSuggestionsAreAWarningAsync()
        {
            (await RunAsync("Payment held overnight", "- Raise the limit?\n- Show the rule?", "case-analyst")).Should()
                .Be(AskJoobyProbeOutcome.Warning);
        }

        [Fact]
        public async Task ARouterReplyThatNamesNoSpecialistFailsAsync()
        {
            (await RunAsync("Payment held overnight", string.Empty, "I think the analyst")).Should()
                .Be(AskJoobyProbeOutcome.Failed);
        }

        [Fact]
        public async Task ATitleOfManyWordsIsAWarningAsync()
        {
            (await RunAsync("A very long title that runs on for far too many words", string.Empty, "case-analyst"))
                .Should().Be(AskJoobyProbeOutcome.Warning);
        }

        private sealed class Scripted(Func<string, string> reply) : IChatClient
        {
            public Task<ChatResponse> GetResponseAsync(IEnumerable<ChatMessage> messages, ChatOptions? options = null,
                CancellationToken cancellationToken = default)
            {
                return Task.FromResult(new ChatResponse(new ChatMessage(ChatRole.Assistant,
                    reply(messages.Last().Text))));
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
