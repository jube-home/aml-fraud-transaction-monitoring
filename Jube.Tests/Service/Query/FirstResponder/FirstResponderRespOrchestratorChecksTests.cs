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
using Jube.Service.Query.FirstResponder.Models;
using Jube.Service.Query.FirstResponder.Sources;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FirstResponderRespOrchestratorChecksTests(DatabaseFixture fx) : IAsyncLifetime
    {
        // codeql[cs/mishandling-japanese-era]
        private static readonly DateTime start = new(2019, 5, 1, 12, 0, 0);
        private readonly string cluster = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.RespOrchestratorQuorum.Where(w => w.ClusterName == cluster).DeleteAsync();
            await dbContext.RespOrchestratorEvent.Where(w => w.ClusterName == cluster).DeleteAsync();
        }

        [Fact]
        public async Task TheOrchestratorAggregatesReadTheLatestStateOfEachInstanceAndTheEventsOfTheWindowAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await InsertQuorumAsync("healthy", 0, "leader", true, 1, 100);
            await InsertQuorumAsync("cutOff", 0, "leader", true, 1, 2000000);
            await InsertQuorumAsync("cutOff", 10, null, false, 3, null);

            foreach (var (type, loss) in new[] { (5, (long?)null), (6, 4096), (7, 4096) })
            {
                await dbContext.InsertAsync(new Data.Poco.RespOrchestratorEvent
                {
                    OccurredDate = start.AddSeconds(20), Instance = "leader", ClusterName = cluster,
                    EventTypeId = type, EstimatedLossBytes = loss
                });
            }

            var source = new AggregateCheckSource("Resp", Dto.Options.FirstResponderFamily.Resp, "orchestrator", true,
                [
                    .. RespChecks.Create().Bindings
                        .Where(w => w.Aggregate.Table.StartsWith("RespOrchestrator", StringComparison.Ordinal))
                ],
                false);

            var observations = await source.ObserveAsync(dbContext,
                new FirstResponderWindow(start.AddMinutes(-1), start.AddMinutes(1)));

            Value("Resp.OrchestratorEnabled").Should().Be(1);
            Value("Resp.OrchestratorLeader", "healthy").Should().Be(1);
            Value("Resp.OrchestratorLeader", "cutOff").Should().Be(0);
            Value("Resp.OrchestratorEtcdQuorum", "cutOff").Should().Be(0);
            Value("Resp.OrchestratorObserverQuorum", "cutOff").Should().Be(0);
            Value("Resp.OrchestratorRedundancyNone", "healthy").Should().Be(0);
            Value("Resp.OrchestratorRedundancyNone", "cutOff").Should().Be(1);
            Value("Resp.OrchestratorReplicaLagBytes", "cutOff").Should().Be(2000000);
            Value("Resp.OrchestratorFailovers").Should().Be(1);
            Value("Resp.OrchestratorEstimatedLossBytes").Should().Be(4096);
            Value("Resp.OrchestratorFailoverWithheld").Should().Be(1);

            return;

            double Value(string key, string? subject = null)
            {
                return observations.Single(s => s.CheckKey == key && (subject == null || s.Subject == subject)).Value;
            }
        }

        private async Task InsertQuorumAsync(string instance, int second, string? leader, bool met, int redundancy,
            long? lag)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new Data.Poco.RespOrchestratorQuorum
            {
                CreatedDate = start.AddSeconds(second), Instance = instance, ClusterName = cluster, Enabled = true,
                ModeId = 1, LeaderInstance = leader, EtcdQuorumMet = met, ObserverQuorumMet = met,
                RedundancyId = redundancy, MaximumReplicaLagBytes = lag
            });
        }
    }
}