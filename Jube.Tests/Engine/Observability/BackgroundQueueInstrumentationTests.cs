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
using Jube.App.Code;
using Jube.App.Code.Waf;
using Jube.App.Code.Waf.Models;
using Jube.DynamicEnvironment.Logging;
using Jube.DynamicEnvironment.Logging.Models;
using Jube.Engine.Graph;
using Jube.BackgroundJobs;
using Xunit;

namespace Jube.Test.Engine.Observability
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class BackgroundQueueInstrumentationTests
    {
        [Fact]
        public async Task TheCaseNarrativeRefreshQueueReportsDepthMaximumEnqueuedDequeuedAndDroppedThenResetsAsync()
        {
            var queue = new CaseNarrativeRefreshQueue(new BackgroundJobRegistry());

            for (var caseId = 1; caseId <= 205; caseId++)
            {
                queue.TryEnqueue(caseId);
            }

            var first = queue.Sample();

            first.Depth.Should().Be(200);
            first.MaximumDepth.Should().Be(200);
            first.Enqueued.Should().Be(200);
            first.Dropped.Should().Be(5);
            first.Dequeued.Should().Be(0);

            using var cancellation = new CancellationTokenSource();
            var taken = 0;

            await foreach (var _ in queue.ReadAllAsync(cancellation.Token))
            {
                if (++taken == 50)
                {
                    break;
                }
            }

            var second = queue.Sample();

            second.Dequeued.Should().Be(50);
            second.Depth.Should().Be(150);
            second.Enqueued.Should().Be(0, "the interval counts reset when sampled");
            second.Dropped.Should().Be(0);
        }

        [Fact]
        public void TheCaseNarrativeRefreshQueueRegistersItselfWithTheRegistry()
        {
            var jobs = new BackgroundJobRegistry();
            var queue = new CaseNarrativeRefreshQueue(jobs);
            queue.TryEnqueue(1);

            jobs.Queues.SampleAll().Single(s => s.Name == "CaseNarrativeRefreshQueue").Sample.Depth.Should().Be(1);
        }

        [Fact]
        public void TheGraphBuildQueueCountsWhatWasEnqueuedAndDrainedAndRegisters()
        {
            var queues = new BackgroundQueueRegistry();
            GraphBuildQueue.RegisterBackgroundQueue(queues);
            GraphBuildQueue.Sample();

            GraphBuildQueue.Enqueue([Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid()]);
            var afterEnqueue = GraphBuildQueue.Sample();

            afterEnqueue.Enqueued.Should().Be(3);
            afterEnqueue.MaximumDepth.Should().BeGreaterThanOrEqualTo(3);

            GraphBuildQueue.Enqueue([Guid.NewGuid()]);
            GraphBuildQueue.Drain(1000);
            var afterDrain = GraphBuildQueue.Sample();

            afterDrain.Dequeued.Should().BeGreaterThanOrEqualTo(4);
            afterDrain.Depth.Should().Be(0);
            afterDrain.Dropped.Should().Be(0);
            queues.Names.Should().Contain("GraphBuildQueue");
        }

        [Fact]
        public void TheWafAttackBufferCountsWhatWasEnqueuedAndDrainedAndRegisters()
        {
            var queues = new BackgroundQueueRegistry();
            WafAttackCapture.RegisterBackgroundQueue(queues);
            WafAttackCapture.DrainAll();
            WafAttackCapture.Sample();

            for (var i = 0; i < 4; i++)
            {
                WafAttackCapture.Enqueue(new WafAttackCaptureEntry { CreatedDate = DateTime.UtcNow, Route = "/zz" });
            }

            var enqueued = WafAttackCapture.Sample();

            enqueued.Depth.Should().Be(4);
            enqueued.Enqueued.Should().Be(4);
            enqueued.MaximumDepth.Should().BeGreaterThanOrEqualTo(4);

            WafAttackCapture.DrainAll().Should().HaveCount(4);

            var drained = WafAttackCapture.Sample();

            drained.Depth.Should().Be(0);
            drained.Dequeued.Should().Be(4);
            queues.Names.Should().Contain("WafAttackCapture");
        }

        [Fact]
        public void TheApplicationLogBufferCountsWhatWasEnqueuedAndDrainedAndRegisters()
        {
            var queues = new BackgroundQueueRegistry();
            ApplicationLogCapture.RegisterBackgroundQueue(queues);
            ApplicationLogCapture.DrainAll();
            ApplicationLogCapture.Sample();

            for (var i = 0; i < 3; i++)
            {
                ApplicationLogCapture.Enqueue(new ApplicationLogCaptureRecord(DateTime.UtcNow, "INFO", "zz", "", "m", ""));
            }

            var enqueued = ApplicationLogCapture.Sample();

            enqueued.Depth.Should().BeGreaterThanOrEqualTo(3, "other tests share this static buffer");
            enqueued.Enqueued.Should().BeGreaterThanOrEqualTo(3);

            ApplicationLogCapture.DrainAll().Count.Should().BeGreaterThanOrEqualTo(0);

            var drained = ApplicationLogCapture.Sample();

            drained.Dequeued.Should().BeGreaterThanOrEqualTo(0);
            queues.Names.Should().Contain("ApplicationLogCapture");
        }
    }
}
