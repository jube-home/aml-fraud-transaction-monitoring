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
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.LoadTest;
using Jube.LoadTest.Models;
using Xunit;

namespace Jube.Test.LoadTest
{
    [Trait("Category", "Unit")]
    public sealed class RequestDispatcherTests
    {
        private const int Rate = 300;
        private const int Seconds = 30;

        private static async Task<(long Dispatched, List<ResponseSample> Rows, List<ResponseSample> Answers)> RunAsync(
            double successSampleRate)
        {
            var clock = new ManualLoadClock();
            var channel = Channel.CreateUnbounded<ResponseSample>();
            var sender = new ScriptedRequestSender(clock, 2_000_000);
            var dispatcher =
                new RequestDispatcher(clock, sender, channel.Writer, successSampleRate, "invoke", "steady");
            var scheduler = new RateScheduler(clock, Rate, (long)Rate * Seconds);
            var answers = new List<ResponseSample>();
            long dispatched = 0;

            await scheduler.RunAsync(async scheduled =>
            {
                dispatched++;
                answers.Add(await dispatcher.DispatchAsync(scheduled, scheduled.Index + 1, 7,
                    scheduled.Index.ToString(CultureInfo.InvariantCulture)));
            }, CancellationToken.None);

            channel.Writer.Complete();

            var rows = new List<ResponseSample>();

            await foreach (var row in channel.Reader.ReadAllAsync())
            {
                rows.Add(row);
            }

            return (dispatched, rows, answers);
        }

        [Fact]
        public async Task ARowIsWrittenForEveryDispatchedRequestWhateverItsOutcomeAsync()
        {
            var (dispatched, rows, answers) = await RunAsync(1);

            dispatched.Should().BeInRange(Rate * Seconds - 9, Rate * Seconds + 9);
            rows.Count.Should().Be((int)dispatched);
            answers.Count.Should().Be((int)dispatched);

            rows.Select(r => r.Outcome).Distinct().Should().BeEquivalentTo("ok", "duplicate", "timeout", "refused",
                "reset", "http_500", "other");

            rows.Select(r => r.TxnId).Distinct().Count().Should().Be(rows.Count);
            rows.Should().OnlyContain(r => r.Endpoint == "invoke" && r.Phase == "steady" && r.ScheduleLagMs >= 0);
            rows.Where(r => r.Outcome == "http_500").Should().OnlyContain(r => r.StatusCode == 500);
            rows.Where(r => r.Outcome == "ok").Should().OnlyContain(r => Math.Abs(r.ResponseMs - 2.0) < 0.001);
        }

        [Fact]
        public async Task SamplingThinsTheSuccessesAndNeverTheFailuresAsync()
        {
            var (_, rows, answers) = await RunAsync(0);

            rows.Should().NotContain(r => r.IsSuccess);
            rows.Count.Should().Be(answers.Count(a => !a.IsSuccess));
            rows.Count.Should().BeGreaterThan(0);
        }
    }
}