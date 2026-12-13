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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Observability;
using Jube.Service.Reactivity.Models;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Models;
using log4net;
using Xunit;
using Jube.Test.Observability.Models;

namespace Jube.Test.Observability
{
    [Trait("Category", "Unit")]
    public sealed class ObservedChangePublishTests
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ObservedChangePublishTests));

        private static ServiceChangeEvent Change()
        {
            return new ServiceChangeEvent("Area", 1, ServiceChangeKind.Updated, 1, null, "actor",
                DateTimeOffset.UtcNow, "-");
        }

        [Fact]
        public void APublishThatCompletesIsCountedAsAnItemAndNotAFailure()
        {
            var job = new BackgroundJobRegistry().Register("ZzTestPublish" + Guid.NewGuid().ToString("N"),
                oneShot: true);

            ObservedChangePublish.FireAndForget(job, new ObservedChangePublishFakeBus(Task.CompletedTask), Change(),
                log, "test");

            var sample = job.Sample();

            sample.Runs.Should().Be(1);
            sample.Items.Should().Be(1);
            sample.Failures.Should().Be(0);
        }

        [Fact]
        public async Task
            APublishThatFaultsAfterItStartedIsCountedAsAFailureWithACategoryAndAReferenceAndNotItsMessageAsync()
        {
            var job = new BackgroundJobRegistry().Register("ZzTestPublish" + Guid.NewGuid().ToString("N"),
                oneShot: true);

            var faulted = new TaskCompletionSource();

            ObservedChangePublish.FireAndForget(job, new ObservedChangePublishFakeBus(faulted.Task), Change(), log,
                "test");

            faulted.SetException(new InvalidOperationException("bus down"));

            var sample = await WaitForRunAsync(job);

            sample.Failures.Should().Be(1);
            sample.LastError.Should().MatchRegex(@"^Unexpected \(ref [0-9a-f]{8}\)$");
            sample.LastError.Should().NotContain("bus down");
        }

        [Fact]
        public void APublishThatThrowsStraightAwayIsCountedAsAFailureAndDoesNotThrowIntoTheCaller()
        {
            var job = new BackgroundJobRegistry().Register("ZzTestPublish" + Guid.NewGuid().ToString("N"),
                oneShot: true);

            var act = () => ObservedChangePublish.FireAndForget(job,
                new ObservedChangePublishFakeBus(new InvalidOperationException("boom")),
                Change(), log, "test");

            act.Should().NotThrow();

            var sample = job.Sample();

            sample.Runs.Should().Be(1);
            sample.Failures.Should().Be(1);
            sample.LastError.Should().MatchRegex(@"^Unexpected \(ref [0-9a-f]{8}\)$");
            sample.LastError.Should().NotContain("boom");
        }

        private static async Task<BackgroundJobSample> WaitForRunAsync(BackgroundJob job)
        {
            var deadline = DateTime.UtcNow.AddSeconds(10);

            do
            {
                await Task.Delay(20);
                var sample = job.Sample();

                if (sample.Runs > 0 || DateTime.UtcNow > deadline)
                {
                    return sample;
                }
            } while (true);
        }
    }
}