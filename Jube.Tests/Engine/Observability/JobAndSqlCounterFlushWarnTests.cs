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
using System.Threading;
using FluentAssertions;
using Jube.Engine.Observability;
using Jube.BackgroundJobs;
using Jube.Test.Infrastructure;
using log4net;
using log4net.Core;
using Xunit;

namespace Jube.Test.Engine.Observability
{
    [Trait("Category", "Unit")]
    public sealed class JobAndSqlCounterFlushWarnTests
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(JobAndSqlCounterFlushWarnTests));

        private readonly BackgroundJobRegistry registry = new();

        private static string Name() => "ZzTestWarn" + Guid.NewGuid().ToString("N");

        [Fact]
        public void ADeadJobIsWarnedAboutNamingTheJobInstanceAndLastError()
        {
            using var capture = new Log4NetCapture(typeof(JobAndSqlCounterFlushWarnTests), Level.Warn);
            var job = registry.Register(Name());
            job.Started();
            job.Ended(new InvalidOperationException("queue gone"));

            JobAndSqlCounterFlush.Warn(log, "node-1", job.Sample(), registry.Options);

            var warn = capture.At(Level.Warn).Should().ContainSingle().Subject.RenderedMessage;
            warn.Should().Contain(job.Name).And.Contain("node-1").And.Contain("ended unexpectedly")
                .And.Contain("Unexpected (ref ");
        }

        [Fact]
        public void AStuckCycleIsWarnedAboutOnceItExceedsItsThresholdAndNotBefore()
        {
            using var capture = new Log4NetCapture(typeof(JobAndSqlCounterFlushWarnTests), Level.Warn);
            var job = registry.Register(Name(), TimeSpan.FromMilliseconds(100));
            using var run = job.Start();

            JobAndSqlCounterFlush.Warn(log, "node-1", job.Sample(), registry.Options);
            capture.At(Level.Warn).Should().BeEmpty();

            Thread.Sleep(200);
            JobAndSqlCounterFlush.Warn(log, "node-1", job.Sample(), registry.Options);

            capture.At(Level.Warn).Should().ContainSingle().Which.RenderedMessage
                .Should().Contain(job.Name).And.Contain("looks stuck").And.Contain("node-1");
        }

        [Fact]
        public void ThreeConsecutiveFailuresAreWarnedAboutButTwoAreNot()
        {
            using var capture = new Log4NetCapture(typeof(JobAndSqlCounterFlushWarnTests), Level.Warn);
            var job = registry.Register(Name());

            for (var i = 0; i < 2; i++)
            {
                using var run = job.Start();
                run.Failed(new Exception("db down"));
            }

            JobAndSqlCounterFlush.Warn(log, "node-1", job.Sample(), registry.Options);
            capture.At(Level.Warn).Should().BeEmpty();

            using (var run = job.Start())
            {
                run.Failed(new Exception("db down"));
            }

            JobAndSqlCounterFlush.Warn(log, "node-1", job.Sample(), registry.Options);

            capture.At(Level.Warn).Should().ContainSingle().Which.RenderedMessage
                .Should().Contain("3 runs in a row").And.Contain("Unexpected (ref ");
        }

        [Fact]
        public void AHealthyJobAndAFinishedOneShotAreNeverWarnedAbout()
        {
            using var capture = new Log4NetCapture(typeof(JobAndSqlCounterFlushWarnTests), Level.Warn);
            var healthy = registry.Register(Name());
            healthy.Started();
            using (healthy.Start())
            {
            }

            var oneShot = registry.Register(Name(), oneShot: true);
            oneShot.Started();
            oneShot.Ended();

            JobAndSqlCounterFlush.Warn(log, "node-1", healthy.Sample(), registry.Options);
            JobAndSqlCounterFlush.Warn(log, "node-1", oneShot.Sample(), registry.Options);

            capture.At(Level.Warn).Should().BeEmpty();
        }

        [Fact]
        public void ARepeatedConditionIsThrottledToOneLine()
        {
            using var capture = new Log4NetCapture(typeof(JobAndSqlCounterFlushWarnTests), Level.Warn);
            var job = registry.Register(Name());
            job.Started();
            job.Ended(new Exception("x"));

            for (var i = 0; i < 5; i++)
            {
                JobAndSqlCounterFlush.Warn(log, "node-1", job.Sample(), registry.Options);
            }

            capture.At(Level.Warn).Should().HaveCount(1);
        }
    }
}