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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Settings;
using Jube.Service.Query.JobAwait;
using Xunit;

namespace Jube.Test.Service.Query.JobAwait
{
    [Trait("Category", "Unit")]
    public sealed class JobAwaiterTests
    {
        private static readonly TimeSpan interval = TimeSpan.FromMilliseconds(5);

        [Fact]
        public async Task AJobThatIsAlreadyFinishedIsReturnedAfterOneReadAsync()
        {
            var reads = 0;

            var value = await JobAwaiter.WaitAsync(_ => Task.FromResult(++reads), _ => true,
                TimeSpan.FromSeconds(30), interval);

            value.Should().Be(1);
        }

        [Fact]
        public async Task AJobThatFinishesDuringTheWaitIsReturnedFinishedAsync()
        {
            var reads = 0;

            var value = await JobAwaiter.WaitAsync(_ => Task.FromResult(++reads), read => read >= 3,
                TimeSpan.FromSeconds(30), interval);

            value.Should().Be(3);
        }

        [Fact]
        public async Task AJobThatOutlastsTheWaitIsReturnedAsItStandsAsync()
        {
            var value = await JobAwaiter.WaitAsync(_ => Task.FromResult("running"), _ => false,
                TimeSpan.FromMilliseconds(30), interval);

            value.Should().Be("running");
        }

        [Fact]
        public async Task AWaitOfNothingReadsOnceAndReturnsAsync()
        {
            var reads = 0;

            await JobAwaiter.WaitAsync(_ => Task.FromResult(++reads), _ => false, TimeSpan.Zero, interval);

            reads.Should().Be(1);
        }

        [Fact]
        public async Task ACancelledWaitThrowsAsync()
        {
            using var stopping = new CancellationTokenSource();

            var waiting = JobAwaiter.WaitAsync(_ => Task.FromResult(0), _ => false, TimeSpan.FromSeconds(30),
                interval, stopping.Token);

            await stopping.CancelAsync();

#pragma warning disable VSTHRD003
            await ((Func<Task>)(() => waiting)).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003
        }

        [Theory]
        [InlineData(-5, 0)]
        [InlineData(0, 0)]
        [InlineData(120, 120)]
        [InlineData(100000, JobAwaiter.MaximumWaitSeconds)]
        public void AWaitIsClampedBetweenNothingAndTheMaximum(int asked, int expected)
        {
            JobAwaiter.Clamp(asked).Should().Be(TimeSpan.FromSeconds(expected));
        }

        [Fact]
        public void TheLongestWaitIsShorterThanTheTimeAnAgentMayGoWithoutOutput()
        {
            var settings = AskJoobySettingsSnapshot.FromEnvironment(null);

            JobAwaiter.MaximumWaitSeconds.Should().BeLessThan(settings.Int32("AskJoobyRootIdleSeconds"));
            JobAwaiter.MaximumWaitSeconds.Should().BeLessThan(settings.Int32("AskJoobyAgentIdleTimeoutSeconds"));
            JobAwaiter.DefaultWaitSeconds.Should().BeLessThanOrEqualTo(JobAwaiter.MaximumWaitSeconds);
        }
    }
}