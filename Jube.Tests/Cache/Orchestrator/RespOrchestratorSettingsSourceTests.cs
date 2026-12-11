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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.Observability.RespHighAvailability;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Cache.Orchestrator
{
    [Trait("Category", "Unit")]
    public sealed class RespOrchestratorSettingsSourceTests
    {
        private readonly Dictionary<string, string> values = new() { ["EnableRespOrchestrator"] = "True" };
        private List<string> found = [];
        private DateTime time = new(2026, 1, 1, 12, 0, 0, DateTimeKind.Utc);
        private int discoveries;

        private RespOrchestratorSettingsSource Source()
        {
            return new RespOrchestratorSettingsSource(key => values.GetValueOrDefault(key), _ =>
            {
                discoveries++;

                return Task.FromResult(new List<string>(found));
            }, TestLog.NoOp, () => time);
        }

        [Fact]
        public async Task NothingIsResolvedWhileSwitchedOffAsync()
        {
            values["EnableRespOrchestrator"] = "False";
            var source = Source();

            await source.ResolveWhenDueAsync(CancellationToken.None);

            discoveries.Should().Be(0);
            source.Current().Enabled.Should().BeFalse();
        }

        [Fact]
        public async Task AMemberThatStopsResolvingStaysInTheDenominatorUntilTheConfigurationChangesAsync()
        {
            var source = Source();
            found = ["etcd1:2379", "etcd2:2379", "etcd3:2379"];
            await source.ResolveWhenDueAsync(CancellationToken.None);

            found = ["etcd1:2379"];
            time = time.AddMinutes(5);
            await source.ResolveWhenDueAsync(CancellationToken.None);

            source.Current().EtcdEndpoints.Should().HaveCount(3);

            values["EtcdEndpoints"] = "etcd1:2379";
            await source.ResolveWhenDueAsync(CancellationToken.None);

            source.Current().EtcdEndpoints.Should().Equal("etcd1:2379");
        }

        [Fact]
        public async Task AnEmptyResolutionIsRetriedSoonAndAFullOneNotForFiveMinutesAsync()
        {
            var source = Source();
            await source.ResolveWhenDueAsync(CancellationToken.None);
            await source.ResolveWhenDueAsync(CancellationToken.None);
            discoveries.Should().Be(1);

            found = ["etcd1:2379"];
            time = time.AddSeconds(5);
            await source.ResolveWhenDueAsync(CancellationToken.None);
            time = time.AddMinutes(4);
            await source.ResolveWhenDueAsync(CancellationToken.None);

            discoveries.Should().Be(2);
        }

        [Fact]
        public void SettingsAreReadWithTheDefaultsForWhatIsAbsentOrUnreadable()
        {
            values["RespOrchestratorLeaseSeconds"] = "9";
            values["RespOrchestratorProbeIntervalMilliseconds"] = "x";
            values["RespOrchestratorStrictObserverQuorum"] = "true";

            var settings = Source().Current();

            settings.Enabled.Should().BeTrue();
            settings.LeaseSeconds.Should().Be(9);
            settings.ProbeIntervalMilliseconds.Should().Be(250);
            settings.StrictObserverQuorum.Should().BeTrue();
            settings.ClusterName.Should().Be("default");
            settings.InstanceName.Should().NotBeNullOrWhiteSpace();
        }
    }
}
