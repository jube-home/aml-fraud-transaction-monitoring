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
using FluentAssertions;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Models;
using Jube.Test.Infrastructure;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.TaskCancellation
{
    [Trait("Category", "Unit")]
    public sealed class BackgroundQueueRegistryTests
    {
        private readonly BackgroundQueueRegistry queues = new();

        private static string Name() => "ZzTestQueue" + Guid.NewGuid().ToString("N");

        [Fact]
        public void ARegisteredQueueIsSampledWithItsCounts()
        {
            var name = Name();
            queues.Register(name, () => new BackgroundQueueSample(7, 12, 30, 25, 2, 4000));

            var sample = queues.SampleAll().Single(s => s.Name == name).Sample;

            sample.Depth.Should().Be(7);
            sample.MaximumDepth.Should().Be(12);
            sample.Enqueued.Should().Be(30);
            sample.Dequeued.Should().Be(25);
            sample.Dropped.Should().Be(2);
            sample.OldestMilliseconds.Should().Be(4000);
            queues.Unregister(name).Should().BeTrue();
        }

        [Fact]
        public void TheMaximumDefaultsToTheDepthAndIsNeverBelowIt()
        {
            new BackgroundQueueSample(9).EffectiveMaximumDepth.Should().Be(9);
            new BackgroundQueueSample(9, 3).EffectiveMaximumDepth.Should().Be(9);
            new BackgroundQueueSample(9, 15).EffectiveMaximumDepth.Should().Be(15);
            new BackgroundQueueSample(1).OldestMilliseconds.Should().BeNull();
        }

        [Fact]
        public void ASamplerThatThrowsIsContainedLoggedAndSkippedWhileTheOthersStillReport()
        {
            var bad = Name();
            var good = Name();
            var log = new TestLog();
            queues.Register(bad, () => throw new InvalidOperationException("sampler boom"));
            queues.Register(good, () => new BackgroundQueueSample(1));

            var results = queues.SampleAll(log);

            results.Select(r => r.Name).Should().Contain(good).And.NotContain(bad);
            log.Entries.Should().Contain(e =>
                e.Level == "WARN" && e.Message.Contains(bad) && e.Message.Contains("sampler boom"));
            queues.Unregister(bad);
            queues.Unregister(good);
        }

        [Fact]
        public void ASamplerThatThrowsDoesNotEscapeEvenWithoutALogger()
        {
            var bad = Name();
            queues.Register(bad, () => throw new InvalidOperationException("sampler boom"));

            var act = () => queues.SampleAll();

            act.Should().NotThrow();
            queues.Unregister(bad);
        }

        [Fact]
        public void RegisteringTheSameNameAgainReplacesTheSampler()
        {
            var name = Name();
            queues.Register(name, () => new BackgroundQueueSample(1));
            queues.Register(name, () => new BackgroundQueueSample(2));

            queues.SampleAll().Single(s => s.Name == name).Sample.Depth.Should().Be(2);
            queues.Unregister(name);
        }

        [Fact]
        public void ABlankNameOrANullSamplerIsRefused()
        {
            Assert.Throws<ArgumentException>(() => queues.Register(" ", () => new BackgroundQueueSample(0)));
            Assert.Throws<ArgumentNullException>(() => queues.Register(Name(), null!));
        }
    }
}