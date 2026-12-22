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
using Jube.Service.AskJoobyConversation.Models;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Xunit;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;

namespace Jube.Test.AskJooby.TurnControl
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyTurnStopTests(DatabaseFixture fx) : AskJoobyTurnControlFixtureBase(fx)
    {
        private static ScriptedModelClient Hanging()
        {
            return new ScriptedModelClient((index, _) => index >= 2 ? new ScriptStep.Hang() : DifferentSql(index),
                WrapUpMarker);
        }

        [Fact]
        public async Task StopEndsAHungTurnWithAnAnswerTheBannerAndUserStoppedAsync()
        {
            var (_, owner, _, conversation) = await SeedAsync();
            var client = Hanging();
            await using var node = TurnNode.Create(Fixture, client);
            var service = await node.ServiceAsync(owner, Env());

            var turn = RunningTurn.Start(service, conversation, TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => client.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var root = await RootRunAsync(conversation);
            var control = await node.ControlAsync(owner);

            var result = await control.StopConversationAsync(conversation);

            result.Outcome.Should().Be("Accepted");

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(7));

            turn.Text.Should().Contain(WrapUpMarker);
            turn.Steps.Should().Contain(s => s.Contains("Stopped on request"));
            turn.Items.Select(s => s.Kind).Should().NotContain("Error");

            var run = await RunRowAsync(root);

            run.StopReasonId.Should().Be(Reason(TurnStopReason.UserStopped));
            run.StopRequestedUser.Should().Be(owner);
            run.StopRequestedDate.Should().NotBeNull();
            run.StatusId.Should().NotBe((byte)Data.Repository.Models.AskJoobyRunStatus.Running);
            (run.HealthFlags!.Value & (int)AskJoobyRunHealthFlag.UserStopped).Should().NotBe(0);

            (await StillRunningAsync(conversation)).Should().Be(0, "no run or tool call row is left running");

            var events = await EventsAsync(root);

            events.Select(s => s.KindId).Should().Contain((short)Data.Repository.Models.AskJoobyTurnEventKind.UserStop);
            events.Select(s => s.KindId).Should().Contain((short)Data.Repository.Models.AskJoobyTurnEventKind.WrapUp);

            var commands = await CommandsAsync(conversation);

            commands.Should().ContainSingle().Which.ConsumedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task AnAdministratorWithControlCanStopSomeoneElsesTurnAsync()
        {
            var (_, owner, administrator, conversation) = await SeedAsync();
            var client = Hanging();
            await using var node = TurnNode.Create(Fixture, client);
            var service = await node.ServiceAsync(owner, Env());

            var turn = RunningTurn.Start(service, conversation, TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => client.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var root = await RootRunAsync(conversation);
            var control = await node.ControlAsync(administrator);

            (await control.StopAsync(root)).Outcome.Should().Be("Accepted");

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(7));

            var run = await RunRowAsync(root);

            run.StopReasonId.Should().Be(Reason(TurnStopReason.UserStopped));
            run.StopRequestedUser.Should().Be(administrator, "the stop is attributed to who asked for it");

            (await EventsAsync(root))
                .Single(s => s.KindId == (short)Data.Repository.Models.AskJoobyTurnEventKind.UserStop)
                .CreatedUser.Should().Be(administrator);
        }

        [Fact]
        public async Task StopOnAModelThatCannotWrapUpPrintsTheDeterministicDigestWithoutTheModelAsync()
        {
            var (_, owner, administrator, conversation) = await SeedAsync();
            var client = Hanging();
            client.WrapUpHangs = true;
            await using var node = TurnNode.Create(Fixture, client);
            var service = await node.ServiceAsync(owner, Env());

            var turn = RunningTurn.Start(service, conversation, TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => client.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var root = await RootRunAsync(conversation);

            await (await node.ControlAsync(administrator)).StopAsync(root);

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(20));

            turn.Text.Should().NotContain(WrapUpMarker);
            turn.Text.Should().Contain("Stopped before a summary could be written");
            turn.Text.Should().Contain("RunSqlQuery");
            turn.Text.Should().Contain("No plan had been written");

            var run = await RunRowAsync(root);

            run.StopReasonId.Should().Be(Reason(TurnStopReason.UserStopped));

            (await EventsAsync(root))
                .Single(s => s.KindId == (short)Data.Repository.Models.AskJoobyTurnEventKind.WrapUp)
                .DetailJson.Should().Contain("\"digest\":true");
        }

        [Fact]
        public async Task ASecondStopForcesAModelThatNeverWrapsUpAndIsRecordedAsCancelledAsync()
        {
            var (_, owner, administrator, conversation) = await SeedAsync();
            var client = Hanging();
            client.WrapUpHangs = true;
            await using var node = TurnNode.Create(Fixture, client);
            var service = await node.ServiceAsync(owner, Env(120));

            var turn = RunningTurn.Start(service, conversation, TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => client.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var root = await RootRunAsync(conversation);
            var control = await node.ControlAsync(administrator);

            (await control.StopAsync(root)).Outcome.Should().Be("Accepted");

            (await TransientStep.HoldsAsync(async () => (await RunRowAsync(root)).StopRequestedDate is not null,
                TimeSpan.FromSeconds(5))).Should().BeTrue();

            await Task.Delay(1500);

            turn.Completion.IsCompleted.Should().BeFalse("the wrap-up is hung and the first stop is graceful");

            (await control.StopAsync(root)).Outcome.Should().Be("Forced");

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(20));

            turn.Text.Should().Contain("Stopped before a summary could be written");

            (await RunRowAsync(root)).StopReasonId.Should().Be(Reason(TurnStopReason.Cancelled));

            var outcomes = (await EventsAsync(root))
                .Where(w => w.KindId == (short)Data.Repository.Models.AskJoobyTurnEventKind.UserStop)
                .Select(s => s.DetailJson).ToList();

            outcomes.Should().HaveCount(2);
            outcomes[0].Should().Contain("graceful");
            outcomes[1].Should().Contain("forced");
        }

        [Fact]
        public async Task StopOnAFinishedTurnIsAHarmlessNoOpThatReturnsItsFinalStateAsync()
        {
            var (_, owner, administrator, conversation) = await SeedAsync();
            var client = ScriptedModelClient.FromSteps(new ScriptStep.Text("All done."));
            await using var node = TurnNode.Create(Fixture, client);
            var service = await node.ServiceAsync(owner, Env());

            var turn = RunningTurn.Start(service, conversation, TurnScenario.DefaultAsk);

            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(60));

            var root = await RootRunAsync(conversation);
            var control = await node.ControlAsync(administrator);

            var result = await control.StopAsync(root);

            result.Outcome.Should().Be("AlreadyFinished");
            result.StateId.Should().Be((int)AskJoobyRunMonitorState.Completed);
            (await (await node.ControlAsync(owner)).StopConversationAsync(conversation)).Outcome
                .Should().Be("AlreadyFinished");

            (await CommandsAsync(conversation)).Should().BeEmpty("a stop on a finished turn writes nothing");
            (await RunRowAsync(root)).StopRequestedDate.Should().BeNull();
        }

        [Fact]
        public async Task ATurnHeartbeatAdvancesWhileItIsAliveAsync()
        {
            var (_, owner, _, conversation) = await SeedAsync();
            var client = Hanging();
            await using var node = TurnNode.Create(Fixture, client);
            var service = await node.ServiceAsync(owner, Env());

            var turn = RunningTurn.Start(service, conversation, TurnScenario.DefaultAsk);

            (await TransientStep.HoldsAsync(() => client.CallsWithTools.Count >= 2, TimeSpan.FromSeconds(30)))
                .Should().BeTrue();

            var root = await RootRunAsync(conversation);
            var first = (await RunRowAsync(root)).LastActivityDate;

            first.Should().NotBeNull("a root run is stamped when it starts");

            (await TransientStep.HoldsAsync(async () => (await RunRowAsync(root)).LastActivityDate > first,
                    TimeSpan.FromSeconds(25))).Should()
                .BeTrue("the supervisor writes the heartbeat about every 10 seconds");

            await (await node.ControlAsync(owner)).StopConversationAsync(conversation);
            await turn.Completion.WaitAsync(TimeSpan.FromSeconds(20));
        }
    }
}