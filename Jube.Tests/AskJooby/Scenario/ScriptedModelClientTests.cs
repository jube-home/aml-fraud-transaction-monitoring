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

using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby.Scenario
{
    [Trait("Category", "Unit")]
    public sealed class ScriptedModelClientTests
    {
        private static readonly ChatOptions withTools = new() { Tools = [AIFunctionFactory.Create(() => "x", "Noop")] };

        private static async Task<List<ChatResponseUpdate>> StreamAsync(ScriptedModelClient client,
            string user = "ask", ChatOptions? options = null)
        {
            var updates = new List<ChatResponseUpdate>();

            await foreach (var update in client.GetStreamingResponseAsync(
                               [new ChatMessage(ChatRole.User, user)], options ?? withTools))
            {
                updates.Add(update);
            }

            return updates;
        }

        [Fact]
        public async Task StepsAreServedInOrderAndAnAnswerFollowsTheLastOneAsync()
        {
            var client = ScriptedModelClient.FromSteps(ScriptedModelClient.Sql("SELECT 1"),
                new ScriptStep.Text("Done."));

            var first = await StreamAsync(client);
            var second = await StreamAsync(client);
            var third = await StreamAsync(client);

            first.SelectMany(u => u.Contents).OfType<FunctionCallContent>().Single().Name.Should().Be("RunSqlQuery");
            second.Single().Text.Should().Be("Done.");
            third.Single().Text.Should().Be("Scripted answer.");
            client.StreamingCalls.Should().Be(3);
        }

        [Fact]
        public async Task ARuleBranchesOnAMarkerInTheMessagesTheModelIsGivenAsync()
        {
            var client = ScriptedModelClient.Repeating(_ => ScriptedModelClient.Sql("SELECT 1"))
                .WhenSaw("STEER-NOW", new ScriptStep.Text("Obeying the steer."));

            (await StreamAsync(client, "plain")).SelectMany(u => u.Contents).OfType<FunctionCallContent>()
                .Should().HaveCount(1);

            (await StreamAsync(client, "please STEER-NOW")).Single().Text.Should().Be("Obeying the steer.");
        }

        [Fact]
        public async Task EveryModelCallIsRecordedWithTheMessagesItSawAsync()
        {
            var client = ScriptedModelClient.Repeating(_ => new ScriptStep.Text("a"));

            await StreamAsync(client, "first ask");
            await StreamAsync(client, "second ask", new ChatOptions());

            client.Calls.Should().HaveCount(2);
            client.Calls[0].HadTools.Should().BeTrue();
            client.Calls[0].Saw("first ask").Should().BeTrue();
            client.Calls[1].HadTools.Should().BeFalse();
            client.CallsWithoutTools.Should().Be(1);
            client.CallsWithTools.Should().HaveCount(1);
        }

        [Fact]
        public async Task ACallWithoutToolsGivesTheWrapUpTextAndUtilityCallsGetTheirOwnAsync()
        {
            var client = new ScriptedModelClient((_, _) => new ScriptStep.Text("x"), "MY-WRAP-UP", "model-risk");

            (await StreamAsync(client, options: new ChatOptions())).Single().Text.Should().StartWith("MY-WRAP-UP");

            (await client.GetResponseAsync([new ChatMessage(ChatRole.User, "route this")])).Text.Should()
                .Be("model-risk");

            (await client.GetResponseAsync([new ChatMessage(ChatRole.User, "no more tools are available")])).Text
                .Should().StartWith("MY-WRAP-UP");
        }

        [Fact]
        public async Task AThrowStepThrowsAndAHangStepWaitsUntilCancelledAsync()
        {
            var thrower = ScriptedModelClient.FromSteps(new ScriptStep.Throw("provider down"));

            await FluentActions.Awaiting(() => StreamAsync(thrower)).Should()
                .ThrowAsync<System.InvalidOperationException>().WithMessage("provider down");

            var hanger = ScriptedModelClient.FromSteps(new ScriptStep.Hang());
            using var cancel = new CancellationTokenSource(200);

            var act = async () =>
            {
                await foreach (var _ in hanger.GetStreamingResponseAsync(
                                   // ReSharper disable once AccessToDisposedClosure
                                   [new ChatMessage(ChatRole.User, "x")], withTools, cancel.Token))
                // codeql[cs/empty-block]
                {
                }
            };

            await act.Should().ThrowAsync<System.OperationCanceledException>();
        }

        [Fact]
        public async Task ThePlaceholderInSqlIsReplacedByTheCallNumberAsync()
        {
            var client = ScriptedModelClient.Repeating(_ => ScriptedModelClient.Sql("SELECT {call} AS \"V\""));

            await StreamAsync(client);

            var second = (await StreamAsync(client)).SelectMany(u => u.Contents).OfType<FunctionCallContent>().Single();

            second.Arguments!["sql"].Should().Be("SELECT 2 AS \"V\"");
        }
    }
}