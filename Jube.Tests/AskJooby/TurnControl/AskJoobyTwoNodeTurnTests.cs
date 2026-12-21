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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.Data.Repository.Models;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB.Async;
using StackExchange.Redis;
using Xunit;
using Jube.Test.AskJooby.TurnControl.Models;

namespace Jube.Test.AskJooby.TurnControl
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyTwoNodeTurnTests(DatabaseFixture fx) : AskJoobyTurnControlFixtureBase(fx)
    {
        private const int Slow = 30;
        private const int Bound = 9;

        private static ScriptedModelClient Gated(Task release)
        {
            return new ScriptedModelClient((index, _) => index switch
            {
                1 => DifferentSql(1),
                2 => new ScriptStep.Gate(release, DifferentSql(2)),
                _ => new ScriptStep.Text("Finished on node A.")
            }, WrapUpMarker);
        }

        private static ScriptedModelClient Hanging()
        {
            return new ScriptedModelClient((index, _) => index >= 2 ? new ScriptStep.Hang() : DifferentSql(index),
                WrapUpMarker);
        }

        private static (IServiceChangeBus A, IServiceChangeBus B, IDisposable Cleanup) RespBuses()
        {
            var connection = Environment.GetEnvironmentVariable(RespFactAttribute.Variable)!;
            var first = ConnectionMultiplexer.Connect(connection);
            var second = ConnectionMultiplexer.Connect(connection);

            return (new RespServiceChangeBus(new Jube.ResilientRespConnection.RespConnectionHolder(first)),
                new RespServiceChangeBus(new Jube.ResilientRespConnection.RespConnectionHolder(second)),
                new AskJoobyTwoNodeTurnCleanup(() =>
                {
                    first.Dispose();
                    second.Dispose();
                }));
        }

        private static (IServiceChangeBus A, IServiceChangeBus B, IDisposable Cleanup) PollOnlyBuses()
        {
            return (new NullServiceChangeBus(), new NullServiceChangeBus(), new AskJoobyTwoNodeTurnCleanup(() => { }));
        }

        private async Task StopIssuedOnNodeBStopsATurnRunningOnNodeAAsync(
            (IServiceChangeBus A, IServiceChangeBus B, IDisposable Cleanup) buses, int pollSeconds)
        {
            using var _ = buses.Cleanup;

            var (_, owner, _, conversation) = await SeedAsync();
            var clientA = Hanging();
            await using var nodeA = TurnNode.Create(Fixture, clientA, buses.A);
            await using var nodeB = TurnNode.Create(Fixture, ScriptedModelClient.FromSteps(), buses.B);

            var turn = RunningTurn.Start(await nodeA.ServiceAsync(owner, Env(5, pollSeconds)), conversation,
                TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => clientA.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var root = await RootRunAsync(conversation);

            nodeB.Registry.Find(root).Should().BeNull("the turn is not running on node B");

            var result = await (await nodeB.ControlAsync(owner)).StopConversationAsync(conversation);

            result.Outcome.Should().Be("Accepted");

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(Bound));

            turn.Text.Should().Contain(WrapUpMarker);
            turn.Steps.Should().Contain(s => s.Contains("Stopped on request"));

            (await RunRowAsync(root)).StopReasonId.Should().Be(Reason(TurnStopReason.UserStopped));
            (await StillRunningAsync(conversation)).Should().Be(0);
            (await CommandsAsync(conversation)).Single().ConsumedDate.Should().NotBeNull();
        }

        private async Task ASecondMessageOnNodeBBecomesAGuidanceNudgeNotACompetingTurnAsync(
            (IServiceChangeBus A, IServiceChangeBus B, IDisposable Cleanup) buses, int pollSeconds)
        {
            using var _ = buses.Cleanup;

            var (_, owner, _, conversation) = await SeedAsync();
            var release = new TaskCompletionSource();
            var clientA = Gated(release.Task);
            await using var nodeA = TurnNode.Create(Fixture, clientA, buses.A);
            await using var nodeB = TurnNode.Create(Fixture, ScriptedModelClient.FromSteps(), buses.B);

            var turn = RunningTurn.Start(await nodeA.ServiceAsync(owner, Env(5, pollSeconds)), conversation,
                TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => clientA.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var serviceB = await nodeB.ServiceAsync(owner, Env(5, pollSeconds));

            nodeB.Tracker.IsRunning(conversation.ToString()).Should().BeFalse("node B does not know about the turn");

            var second = RunningTurn.Start(serviceB, conversation, "also include March");

            await second.Completion.WaitAsync(TimeSpan.FromSeconds(30));

            second.Items.Should().BeEmpty("a message that arrives while a turn runs elsewhere starts nothing");

            await using (var db = Fixture.GetDbContext())
            {
                (await db.AskJoobyRun.CountAsync(w => w.AskJoobyConversationId == conversation
                                                      && w.ParentAskJoobyRunId == null))
                    .Should().Be(1, "no competing turn was started on the conversation");

                var messages = await db.AskJoobyMessage.Where(w => w.AskJoobyConversationId == conversation
                                                                   && w.Content == "also include March")
                    .ToListAsync();

                messages.Should().ContainSingle().Which.IsNudge.Should().BeTrue();
            }

            (await TransientStep.HoldsAsync(async () => (await CommandsAsync(conversation))
                    .Any(a => a is { KindId: (short)AskJoobyTurnCommandKind.Steer, ConsumedDate: not null }),
                TimeSpan.FromSeconds(Bound))).Should().BeTrue("node A consumed the steer exactly once");

            release.SetResult();

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(30));

            clientA.CallsWithTools.Count.Should().Be(3);
            clientA.CallsWithTools[2].Saw("also include March").Should()
                .BeTrue("the steer reaches node A's next model call");
            clientA.CallsWithTools[1].Saw("also include March").Should().BeFalse();

            (await CommandsAsync(conversation)).Count(c => c.KindId == (short)AskJoobyTurnCommandKind.Steer)
                .Should().Be(1);
        }

        private async Task ASteerFromNodeBAppearsInNodeAsNextModelCallAsync(
            (IServiceChangeBus A, IServiceChangeBus B, IDisposable Cleanup) buses, int pollSeconds)
        {
            using var _ = buses.Cleanup;

            var (_, owner, administrator, conversation) = await SeedAsync();
            var release = new TaskCompletionSource();
            var clientA = Gated(release.Task);
            await using var nodeA = TurnNode.Create(Fixture, clientA, buses.A);
            await using var nodeB = TurnNode.Create(Fixture, ScriptedModelClient.FromSteps(), buses.B);

            var turn = RunningTurn.Start(await nodeA.ServiceAsync(owner, Env(5, pollSeconds)), conversation,
                TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => clientA.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var root = await RootRunAsync(conversation);

            (await (await nodeB.ControlAsync(administrator)).SteerAsync(root, "restrict it to GB cases"))
                .Outcome.Should().Be("Accepted");

            (await TransientStep.HoldsAsync(async () => (await EventsAsync(root))
                    .Any(a => a.KindId == (short)AskJoobyTurnEventKind.UserSteer),
                TimeSpan.FromSeconds(Bound))).Should().BeTrue();

            release.SetResult();

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(30));

            clientA.CallsWithTools[2].Saw("Guidance from an administrator: restrict it to GB cases").Should().BeTrue();
            clientA.CallsWithTools[2].Saw("takes precedence over your current plan").Should().BeTrue();

            turn.Steps.Should().Contain(s => s.Contains("restrict it to GB cases"),
                "the transcript shows that guidance arrived");

            var events = await EventsAsync(root);

            events.Should().ContainSingle(c => c.KindId == (short)AskJoobyTurnEventKind.UserSteer)
                .Which.CreatedUser.Should().Be(administrator);

            (await RunRowAsync(root)).HealthFlags!.Value.Should().NotBe(0);
        }

        [Fact]
        public Task StopIssuedOnNodeBStopsATurnRunningOnNodeAByPollingAsync()
        {
            return StopIssuedOnNodeBStopsATurnRunningOnNodeAAsync(PollOnlyBuses(), 1);
        }

        [RespFact]
        public Task StopIssuedOnNodeBStopsATurnRunningOnNodeAThroughTheRespWakeUpAsync()
        {
            return StopIssuedOnNodeBStopsATurnRunningOnNodeAAsync(RespBuses(), Slow);
        }

        [Fact]
        public Task ASecondMessageOnNodeBIsAGuidanceNudgeNotACompetingTurnByPollingAsync()
        {
            return ASecondMessageOnNodeBBecomesAGuidanceNudgeNotACompetingTurnAsync(PollOnlyBuses(), 1);
        }

        [RespFact]
        public Task ASecondMessageOnNodeBIsAGuidanceNudgeNotACompetingTurnThroughTheRespWakeUpAsync()
        {
            return ASecondMessageOnNodeBBecomesAGuidanceNudgeNotACompetingTurnAsync(RespBuses(), Slow);
        }

        [Fact]
        public Task ASteerFromNodeBAppearsInNodeAsNextModelCallByPollingAsync()
        {
            return ASteerFromNodeBAppearsInNodeAsNextModelCallAsync(PollOnlyBuses(), 1);
        }

        [RespFact]
        public Task ASteerFromNodeBAppearsInNodeAsNextModelCallThroughTheRespWakeUpAsync()
        {
            return ASteerFromNodeBAppearsInNodeAsNextModelCallAsync(RespBuses(), Slow);
        }
    }
}