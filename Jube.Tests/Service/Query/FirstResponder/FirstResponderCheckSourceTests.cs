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

using System.Linq;
using FluentAssertions;
using Jube.Data.Query.GetFirstResponderBackgroundJobObservationsQuery;
using Jube.Data.Query.GetFirstResponderBackgroundQueueObservationsQuery;
using Jube.Data.Query.GetFirstResponderHaProxyReachabilityObservationsQuery;
using Jube.Data.Query.GetFirstResponderHaProxyServerObservationsQuery;
using Jube.Data.Query.GetFirstResponderOverlayNetworkObservationsQuery;
using Jube.Data.Query.GetFirstResponderRuntimeObservationsQuery;
using Jube.Service.Query.FirstResponder.Sources;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Unit")]
    public sealed class FirstResponderCheckSourceTests
    {
        [Fact]
        public void RuntimeValuesAreReducedPerNodeOverTheSpanOfItsSamples()
        {
            var observations = RuntimeCheckSource.Observe(
            [
                new GetFirstResponderRuntimeObservationsQueryDto
                {
                    Instance = "node-a", Samples = 11, QueueLengthMean = 6, QueueLengthMaximum = 9,
                    WorkersBusyMaximum = 64, ProcessorCount = 8, ContainerCpuLimitCores = 2,
                    MemoryShareMaximum = 0.95, ThrottledPeriods = 4, GcPauseMicroseconds = 6_000_000,
                    CpuMicroseconds = 600_000_000, LockContentions = 1200, SpanSeconds = 600
                }
            ]).ToDictionary(o => o.CheckKey);

            observations[RuntimeCheckSource.QueueLengthMean].Value.Should().Be(6);
            observations[RuntimeCheckSource.QueueLengthMaximum].Value.Should().Be(9);
            observations[RuntimeCheckSource.WorkersBusyPerCore].Value.Should().Be(8);
            observations[RuntimeCheckSource.MemoryShare].Value.Should().BeApproximately(95, 0.0001);
            observations[RuntimeCheckSource.ThrottledPeriods].Value.Should().Be(4);
            observations[RuntimeCheckSource.GcPauseShare].Value.Should().BeApproximately(1, 0.0001);
            observations[RuntimeCheckSource.CpuShare].Value.Should().BeApproximately(50, 0.0001);
            observations[RuntimeCheckSource.LockContentionsPerSecond].Value.Should().Be(2);
            observations.Values.Should().OnlyContain(o => o.Subject == "node-a" && o.SampleCount == 11);
        }

        [Fact]
        public void RuntimeRatesAreLeftOutWhenANodeHasOnlyOneSampleAndCpuFallsBackToTheProcessorCount()
        {
            var single = RuntimeCheckSource.Observe(
            [
                new GetFirstResponderRuntimeObservationsQueryDto
                {
                    Instance = "node-a", Samples = 1, QueueLengthMean = 0, QueueLengthMaximum = 0, SpanSeconds = 0
                }
            ]);

            single.Select(s => s.CheckKey).Should().BeEquivalentTo(
                RuntimeCheckSource.QueueLengthMean, RuntimeCheckSource.QueueLengthMaximum);

            var uncapped = RuntimeCheckSource.Observe(
            [
                new GetFirstResponderRuntimeObservationsQueryDto
                {
                    Instance = "node-b", Samples = 2, ProcessorCount = 4, CpuMicroseconds = 120_000_000,
                    SpanSeconds = 60
                }
            ]).Single(s => s.CheckKey == RuntimeCheckSource.CpuShare);

            uncapped.Value.Should().BeApproximately(50, 0.0001);
        }

        [Fact]
        public void BackgroundJobValuesAreTheLatestStateAndTheShareOfRunsThatFailed()
        {
            var observations = BackgroundJobCheckSource.Observe(
            [
                new GetFirstResponderBackgroundJobObservationsQueryDto
                {
                    Instance = "node-a", Job = "ArchiverTask", Samples = 5, ConsecutiveFailures = 3,
                    RunningMilliseconds = 900000, Runs = 4, Failures = 3
                },
                new GetFirstResponderBackgroundJobObservationsQueryDto
                {
                    Instance = "node-a", Job = "Idle", Samples = 5, ConsecutiveFailures = 0, RunningMilliseconds = 0,
                    Runs = 0, Failures = 0
                }
            ]);

            var archiver = observations.Where(w => w.Subject == "node-a / ArchiverTask").ToDictionary(o => o.CheckKey);

            archiver[BackgroundJobCheckSource.ConsecutiveFailures].Value.Should().Be(3);
            archiver[BackgroundJobCheckSource.RunningMinutes].Value.Should().Be(15);
            archiver[BackgroundJobCheckSource.FailureShare].Value.Should().Be(75);

            observations.Where(w => w.Subject == "node-a / Idle").Select(s => s.CheckKey)
                .Should().NotContain(BackgroundJobCheckSource.FailureShare);
        }

        [Fact]
        public void QueueValuesFollowTheKindOfQueue()
        {
            var observations = QueueCheckSource.Observe(
            [
                Queue("ProcessOutbox:Dead", 2),
                Queue("Notification", 12000, dropped: 3, oldest: 1_800_000),
                Queue("AMQP:jubeInbound", 40),
                Queue("AMQP:jubeInbound:Consumers", 0),
                Queue("AMQP:jubeWebhooks", 40),
                Queue("AMQP:jubeWebhooks:Consumers", 2),
                Queue("ConnectionPool:Busy", 45, maximum: 95),
                Queue("ConnectionPool:Max", 100, maximum: 100)
            ]);

            Value(observations, QueueCheckSource.ProcessOutboxDead, "node-a / ProcessOutbox:Dead").Should().Be(2);
            Value(observations, QueueCheckSource.Depth, "node-a / Notification").Should().Be(12000);
            Value(observations, QueueCheckSource.Dropped, "node-a / Notification").Should().Be(3);
            Value(observations, QueueCheckSource.OldestMinutes, "node-a / Notification").Should().Be(30);
            Value(observations, QueueCheckSource.AmqpBacklogWithoutConsumer, "node-a / AMQP:jubeInbound").Should()
                .Be(40);
            Value(observations, QueueCheckSource.AmqpBacklogWithoutConsumer, "node-a / AMQP:jubeWebhooks").Should()
                .Be(0);
            Value(observations, QueueCheckSource.ConnectionPoolBusyShare, "node-a").Should().Be(95);

            observations.Should().NotContain(o => o.CheckKey == QueueCheckSource.Depth
                                                  && (o.Subject!.Contains("ConnectionPool")
                                                      || o.Subject.Contains("Consumers")
                                                      || o.Subject.Contains("ProcessOutbox:Dead")));
        }

        [Fact]
        public void AServerIsUpWhenTheLoadBalancerSaysUpOpenOrNoCheck()
        {
            ProxyAndNetworkCheckSource.IsUp("UP").Should().BeTrue();
            ProxyAndNetworkCheckSource.IsUp("UP 1/2").Should().BeTrue();
            ProxyAndNetworkCheckSource.IsUp("OPEN").Should().BeTrue();
            ProxyAndNetworkCheckSource.IsUp("no check").Should().BeTrue();
            ProxyAndNetworkCheckSource.IsUp("DOWN").Should().BeFalse();
            ProxyAndNetworkCheckSource.IsUp("MAINT").Should().BeFalse();
            ProxyAndNetworkCheckSource.IsUp(null).Should().BeFalse();
        }

        [Fact]
        public void ServerValuesComeFromTheLatestStatusAndTheCountersOfTheWindow()
        {
            var observations = ProxyAndNetworkCheckSource.ObserveServers(
            [
                new GetFirstResponderHaProxyServerObservationsQueryDto
                {
                    PxName = "jube_api", SvName = "jube-api-1", Samples = 15, StatusLatest = "DOWN",
                    CheckFailures = 6, Responses2Xx = 90, Responses5Xx = 10, QueueCurrentMaximum = 4
                },
                new GetFirstResponderHaProxyServerObservationsQueryDto
                {
                    PxName = "jube_api", SvName = "jube-api-2", Samples = 15, StatusLatest = "UP",
                    CheckFailures = 0, Responses2Xx = 5, Responses5Xx = 5, QueueCurrentMaximum = 0
                }
            ]);

            Value(observations, ProxyAndNetworkCheckSource.ServerUp, "jube_api / jube-api-1").Should().Be(0);
            Value(observations, ProxyAndNetworkCheckSource.ServerUp, "jube_api / jube-api-2").Should().Be(1);
            Value(observations, ProxyAndNetworkCheckSource.CheckFailures, "jube_api / jube-api-1").Should().Be(6);
            Value(observations, ProxyAndNetworkCheckSource.QueueCurrentMaximum, "jube_api / jube-api-1").Should().Be(4);
            Value(observations, ProxyAndNetworkCheckSource.ServerErrorShare, "jube_api / jube-api-1").Should().Be(10);

            observations.Should().NotContain(o => o.CheckKey == ProxyAndNetworkCheckSource.ServerErrorShare
                                                  && o.Subject == "jube_api / jube-api-2");
        }

        [Fact]
        public void ReachabilityAndOverlayValuesAreSharesOfTheSamplesInTheWindow()
        {
            var reachability = ProxyAndNetworkCheckSource.ObserveReachability(
            [
                new GetFirstResponderHaProxyReachabilityObservationsQueryDto
                {
                    Target = "JubeApi", Samples = 20, Failures = 5, ConnectMicrosecondsMaximum = 250000
                }
            ]);

            Value(reachability, ProxyAndNetworkCheckSource.ReachabilityFailureShare, "JubeApi").Should().Be(25);
            Value(reachability, ProxyAndNetworkCheckSource.ConnectMillisecondsMaximum, "JubeApi").Should().Be(250);

            var overlay = ProxyAndNetworkCheckSource.ObserveOverlay(
            [
                new GetFirstResponderOverlayNetworkObservationsQueryDto
                {
                    ServiceName = "jube-api", Samples = 10, Inconsistent = 1
                }
            ]);

            Value(overlay, ProxyAndNetworkCheckSource.OverlayInconsistentShare, "jube-api").Should().Be(10);
        }

        private static GetFirstResponderBackgroundQueueObservationsQueryDto Queue(string name, double depth,
            double? dropped = null, double? oldest = null, double? maximum = null)
        {
            return new GetFirstResponderBackgroundQueueObservationsQueryDto
            {
                Instance = "node-a", Queue = name, Samples = 15, DepthLatest = depth, DepthMaximum = maximum ?? depth,
                Dropped = dropped, OldestMillisecondsMaximum = oldest
            };
        }

        private static double Value(
            System.Collections.Generic.IEnumerable<Jube.Service.Query.FirstResponder.Models.FirstResponderObservation>
                observations,
            string key, string subject)
        {
            return observations.Single(s => s.CheckKey == key && s.Subject == subject).Value;
        }
    }
}