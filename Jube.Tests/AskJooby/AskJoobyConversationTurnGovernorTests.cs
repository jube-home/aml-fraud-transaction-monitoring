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
using System.Diagnostics;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobyConversationTurnGovernorTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string WrapUpMarker = "WRAPPED-UP-FROM-EVIDENCE";

        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private static ScriptedModelClient Client(Func<int, ScriptStep> step)
        {
            return new ScriptedModelClient((index, _) => step(index), WrapUpMarker);
        }

        private static ScriptStep.ToolCall DifferentSql(int call)
        {
            return ScriptedModelClient.Sql($"SELECT {call} AS \"V\"");
        }

        [Fact]
        public async Task AModelThatNeverStopsCallingToolsIsWrappedUpWithAnAnswerAtTheModelCallLimitAsync()
        {
            var client = Client(DifferentSql);

            var turn = await scenario.RunAsync(client,
                new Dictionary<string, string> { ["AskJoobyMaxModelCallsPerTurn"] = "5" });

            turn.Text.Should().Contain(WrapUpMarker,
                "the turn must end with an answer, not with silence or the canned empty-reply text");

            client.CallsWithoutTools.Should().Be(1,
                "the governor takes the tools away for exactly the final model call");

            client.StreamingCalls.Should().BeLessOrEqualTo(6);
            turn.Steps.Should().Contain(s => s.Contains("Answered from the evidence gathered so far"));
            turn.StopReasonId.Should().Be((byte)TurnStopReason.IterationCap);
        }

        [Fact]
        public async Task ARunThatHangsIsStoppedAtTheWallClockAndStillAnswersFromWhatWasGatheredAsync()
        {
            var client = Client(index => index >= 2 ? new ScriptStep.Hang() : DifferentSql(index));

            var clock = Stopwatch.StartNew();

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>
            {
                ["AskJoobyRootWallClockSeconds"] = "10",
                ["AskJoobyRootIdleSeconds"] = "1800"
            });

            clock.Stop();

            clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(40),
                "a hung run must not hold the turn open: the wall clock is the whole point of the limit");

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            turn.Kinds.Should().NotContain("Error");
            turn.StopReasonId.Should().Be((byte)TurnStopReason.WallClock);
        }

        [Fact]
        public async Task ARunThatGoesQuietIsStoppedAtTheIdleLimitAsync()
        {
            var client = Client(index => index >= 2 ? new ScriptStep.Hang() : DifferentSql(index));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>
            {
                ["AskJoobyRootWallClockSeconds"] = "3600",
                ["AskJoobyRootIdleSeconds"] = "5"
            });

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            turn.StopReasonId.Should().Be((byte)TurnStopReason.Idle);
        }

        [Fact]
        public async Task AHangWithNothingGatheredStillEndsPromptlyAndNeverAsAnErrorAsync()
        {
            var client = Client(_ => new ScriptStep.Hang());

            var clock = Stopwatch.StartNew();

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>
            {
                ["AskJoobyRootWallClockSeconds"] = "10",
                ["AskJoobyRootIdleSeconds"] = "1800"
            });

            clock.Stop();

            clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(40), turn.Describe());
            turn.Kinds.Should().NotContain("Error", turn.Describe());
            turn.Text.Should().NotContain(WrapUpMarker, "there was nothing to write an answer from");
            turn.StopReasonId.Should().Be((byte)TurnStopReason.WallClock);

            turn.Steps.Should().Contain(s => s.Contains("time limit"),
                "the caller is told why the turn ended rather than left to guess");
        }

        [Fact]
        public async Task RepeatingTheSameCallIsSteeredAndThenStoppedWithAnAnswerAsync()
        {
            var client = Client(_ => ScriptedModelClient.Sql("SELECT 1 AS \"V\""));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>());

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            client.StreamingCalls.Should().BeLessOrEqualTo(8, "the loop is cut off within a few repeats");
            turn.StopReasonId.Should().Be((byte)TurnStopReason.LoopDetected);
        }

        [Fact]
        public async Task AFailurePartWayThroughKeepsTheEvidenceAndAnswersInsteadOfJustErroringAsync()
        {
            var client = Client(index =>
                index >= 2 ? new ScriptStep.Throw("The provider fell over part way through.") : DifferentSql(index));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>());

            turn.Kinds.Should().NotContain("Error",
                "evidence had already been gathered, so the caller should get an answer from it");

            turn.Text.Should().Contain(WrapUpMarker, turn.Describe());
            turn.StopReasonId.Should().Be((byte)TurnStopReason.Error);
        }

        [Fact]
        public async Task ATurnThatFinishesNormallyIsRecordedAsCompletedAndNeverWrappedUpAsync()
        {
            var client = Client(_ => new ScriptStep.Text("Plain answer, no tools needed."));

            var turn = await scenario.RunAsync(client, new Dictionary<string, string>());

            turn.Text.Should().Contain("Plain answer", turn.Describe());
            turn.Text.Should().NotContain(WrapUpMarker);
            turn.Steps.Should().NotContain(s => s.Contains("Answered from the evidence gathered so far"));
            client.CallsWithoutTools.Should().Be(0);
            turn.StopReasonId.Should().Be((byte)TurnStopReason.Completed);
        }
    }
}
