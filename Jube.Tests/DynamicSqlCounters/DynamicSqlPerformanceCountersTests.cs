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
using Jube.Data.Observability;
using Jube.Data.Reporting;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using log4net.Core;
using Npgsql;
using Xunit;
using Jube.Data.Observability.Models;

namespace Jube.Test.DynamicSqlCounters
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DynamicSqlPerformanceCountersTests(DatabaseFixture fx)
    {
        private static string Consumer() => "ZzTestSql" + Guid.NewGuid().ToString("N")[..12];

        private static DynamicSqlSample Mine(string consumer)
        {
            return DynamicSqlPerformanceCounters.Drain().Single(s => s.Consumer == consumer);
        }

        [Fact]
        public async Task ASuccessfulStatementIsCountedWithItsRowsAndTimeAsync()
        {
            var consumer = Consumer();
            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, consumer: consumer);

            var rows = await postgres.ExecuteByNamedParametersAsync("select generate_series(1, 3) as n",
                new Dictionary<string, object>());

            rows.Should().HaveCount(3);

            var sample = Mine(consumer);
            sample.Executions.Should().Be(1);
            sample.Rows.Should().Be(3);
            sample.Failures.Should().Be(0);
            sample.Timeouts.Should().Be(0);
            sample.MaximumMilliseconds.Should().BeGreaterThanOrEqualTo(0);
        }

        [Fact]
        public async Task AFailedStatementIsCountedAsAFailureNotATimeoutAsync()
        {
            var consumer = Consumer();
            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, consumer: consumer);

            // ReSharper disable once AccessToDisposedClosure
            var act = () => postgres.ExecuteByNamedParametersAsync("select 1 / 0",
                new Dictionary<string, object>());

            await act.Should().ThrowAsync<PostgresException>();

            var sample = Mine(consumer);
            sample.Executions.Should().Be(1);
            sample.Failures.Should().Be(1);
            sample.Timeouts.Should().Be(0);
        }

        [Fact]
        public async Task AStatementOverTheOneSecondLimitIsCountedAsATimeoutAndWarnedAboutWithoutItsTextAsync()
        {
            var consumer = Consumer();
            using var capture = new Log4NetCapture(typeof(Postgres).Assembly.GetType("Jube.Data.Reporting.GuardScope")!,
                Level.Warn);
            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp,
                limits: new ReportLimits(1, 1048576, 33554432), consumer: consumer);

            const string slow =
                "select count(*) from generate_series(1, 100000) a cross join generate_series(1, 100000) b";

            // ReSharper disable once AccessToDisposedClosure
            var act = () => postgres.ExecuteByNamedParametersAsync(slow, new Dictionary<string, object>());

            await act.Should().ThrowAsync<PostgresException>();

            var sample = Mine(consumer);
            sample.Timeouts.Should().Be(1);
            sample.Failures.Should().Be(0);

            var warn = capture.At(Level.Warn).Should()
                .ContainSingle(e => e.RenderedMessage != null && e.RenderedMessage.Contains(consumer)).Subject
                .RenderedMessage;
            warn.Should().Contain("57014").And.Contain("TimedOut").And.NotContain("generate_series");
        }

        [Fact]
        public async Task ACancelledStatementIsCountedAsACancellationAsync()
        {
            var consumer = Consumer();
            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, consumer: consumer);
            using var cancel = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

            // ReSharper disable once AccessToDisposedClosure
            var act = () => postgres.ExecuteByNamedParametersAsync(
                "select count(*) from generate_series(1, 100000) a cross join generate_series(1, 100000) b",
                // ReSharper disable once AccessToDisposedClosure
                new Dictionary<string, object>(), cancel.Token);

            await act.Should().ThrowAsync<Exception>();

            var sample = Mine(consumer);
            sample.Cancellations.Should().Be(1);
            sample.Timeouts.Should().Be(0);
        }

        [Fact]
        public async Task AResultTruncatedByTheRowCapIsCountedAsARowLimitHitAsync()
        {
            var consumer = Consumer();
            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, consumer: consumer);

            var result = await postgres.ExecuteLimitedByNamedParametersAsync("select generate_series(1, 10) as n",
                new Dictionary<string, object>(), null, 3);

            result.Truncated.Should().BeTrue();

            var sample = Mine(consumer);
            sample.RowLimitHits.Should().Be(1);
            sample.Rows.Should().Be(3);
            sample.Failures.Should().Be(0);
        }

        [Fact]
        public async Task AFastStatementIsNotWarnedAboutAsync()
        {
            var consumer = Consumer();
            using var capture = new Log4NetCapture(typeof(Postgres).Assembly.GetType("Jube.Data.Reporting.GuardScope")!,
                Level.Warn);
            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp, consumer: consumer);

            await postgres.ExecuteByNamedParametersAsync("select 1 as n", new Dictionary<string, object>());

            capture.At(Level.Warn).Should()
                .NotContain(e => e.RenderedMessage != null && e.RenderedMessage.Contains(consumer));
            Mine(consumer).Executions.Should().Be(1);
        }

        [Fact]
        public async Task ACallerThatNamesNoConsumerIsCountedAsOtherAsync()
        {
            using var postgres = new Postgres(fx.ConnectionString, TestLog.NoOp);

            await postgres.ExecuteByNamedParametersAsync("select 1 as n", new Dictionary<string, object>());

            DynamicSqlPerformanceCounters.Drain().Should().Contain(s => s.Consumer == Postgres.OtherConsumer);
        }

        [Fact]
        public void AConsumerThatRanNothingProducesNoSampleAndTheCountersResetOnDrain()
        {
            var consumer = Consumer();

            DynamicSqlPerformanceCounters.Record(consumer, DynamicSqlOutcome.Succeeded, 12, 4, false);
            DynamicSqlPerformanceCounters.Record(consumer, DynamicSqlOutcome.Failed, 30, 0, false);

            var sample = Mine(consumer);

            sample.Executions.Should().Be(2);
            sample.MaximumMilliseconds.Should().Be(30);
            sample.TotalMilliseconds.Should().Be(42);
            DynamicSqlPerformanceCounters.Drain().Should().NotContain(s => s.Consumer == consumer);
        }
    }
}