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
using System.Diagnostics;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Governance.Models;
using Jube.Test.AskJooby.Scenario;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.AskJooby.Settings
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class AskJoobySettingTurnWiringTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly TurnScenario scenario = new(fx);

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        private static ScriptedModelClient HangAfterOneCall()
        {
            return new ScriptedModelClient((index, _) =>
                    index >= 2 ? new ScriptStep.Hang() : ScriptedModelClient.Sql($"SELECT {index} AS \"V\""),
                "WRAPPED-UP-FROM-EVIDENCE");
        }

        [Fact]
        public async Task ATenantOverrideOfTheWallClockStopsTheTurnAtThatLimitInsteadOfTheDefaultAsync()
        {
            var (tenant, user) = await scenario.SeedTenantAsync();

            await scenario.WriteOverrideAsync(tenant, "AskJoobyRootWallClockSeconds", "10");

            var clock = Stopwatch.StartNew();

            var turn = await scenario.RunAsync(HangAfterOneCall(), new Dictionary<string, string>(),
                tenantId: tenant, userName: user, resolver: TurnScenario.Resolver());

            clock.Stop();

            turn.StopReasonId.Should().Be((byte)TurnStopReason.WallClock, turn.Describe());
            clock.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(45),
                "the default is 600 seconds, so a stop this soon proves the tenant override was used");
            turn.Text.Should().Contain("WRAPPED-UP-FROM-EVIDENCE");
        }

        [Fact]
        public async Task TheRootRunRecordsAStampAndTheStampDiffersWhenAnOverrideIsInForceAsync()
        {
            var (plainTenant, plainUser) = await scenario.SeedTenantAsync();
            var (tunedTenant, tunedUser) = await scenario.SeedTenantAsync();

            await scenario.WriteOverrideAsync(tunedTenant, "AskJoobyMaxModelCallsPerTurn", "40");

            var resolver = TurnScenario.Resolver();

            var answer = new ScriptedModelClient((_, _) => new ScriptStep.Text("Plain answer."));

            var plain = await scenario.RunAsync(answer, new Dictionary<string, string>(), tenantId: plainTenant,
                userName: plainUser, resolver: resolver);

            var tuned = await scenario.RunAsync(
                new ScriptedModelClient((_, _) => new ScriptStep.Text("Plain answer.")),
                new Dictionary<string, string>(), tenantId: tunedTenant, userName: tunedUser, resolver: resolver);

            plain.SettingsStamp.Should().HaveLength(16);
            tuned.SettingsStamp.Should().HaveLength(16);
            tuned.SettingsStamp.Should().NotBe(plain.SettingsStamp);

            var snapshot = await resolver.SnapshotAsync(tunedTenant);

            tuned.SettingsStamp.Should().Be(snapshot.Stamp);
        }

        [Fact]
        public async Task ATurnWithNoResolverStillRecordsTheStampOfTheEnvironmentAndDefaultsAsync()
        {
            var turn = await scenario.RunAsync(
                new ScriptedModelClient((_, _) => new ScriptStep.Text("Plain answer.")),
                new Dictionary<string, string>());

            turn.SettingsStamp.Should().HaveLength(16);
        }
    }
}