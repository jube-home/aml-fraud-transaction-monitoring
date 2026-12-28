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
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Observability;
using Jube.ResilientNpgsqlConnection;
using Jube.BackgroundJobs;
using log4net;
using Npgsql;
using Jube.Data.Observability.Models;

namespace Jube.Data.Reporting
{
    internal sealed class GuardScope(
        Jube.ResilientNpgsqlConnection.ResilientNpgsqlConnection guarded,
        string consumer,
        string sql,
        CancellationToken token) : IAsyncDisposable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(GuardScope));
        private static readonly TimeSpan slowWarnInterval = TimeSpan.FromMinutes(1);
        private readonly long startTimestamp = Stopwatch.GetTimestamp();
        private bool completed;
        private Exception failure;
        private bool rowLimitHit;
        private long rows;

        public void Complete(long returnedRows)
        {
            rows = returnedRows;
            completed = true;
        }

        public void RowLimitHit()
        {
            rowLimitHit = true;
        }

        public void Failed(Exception exception)
        {
            failure = exception;
        }

        public void Abandon(Exception exception)
        {
            failure = exception;
            Record();
        }

        private void Record()
        {
            try
            {
                var milliseconds = (long)Stopwatch.GetElapsedTime(startTimestamp).TotalMilliseconds;
                var outcome = DynamicSqlOutcome.Succeeded;
                var sqlState = string.Empty;

                if (!completed || failure != null)
                {
                    outcome = Classify(failure, token, out sqlState);
                }

                var name = consumer ?? Postgres.OtherConsumer;

                DynamicSqlPerformanceCounters.Record(name, outcome, milliseconds, rows, rowLimitHit);

                var tags = new TagList { { "consumer", name }, { "outcome", outcome.ToString() } };
                DataDiagnostics.DynamicSqlCount.Add(1, tags);
                DataDiagnostics.DynamicSqlDuration.Record(milliseconds, tags);

                var slow = milliseconds >= Postgres.SlowStatementSeconds * 1000L;

                if ((slow || outcome == DynamicSqlOutcome.TimedOut) && log.IsWarnEnabled)
                {
                    ThrottledLogger.Warn(log, "DynamicSql.Slow:" + name, slowWarnInterval,
                        $"Dynamic SQL consumer {name}: a statement took {milliseconds} ms ({outcome}), " +
                        $"{rows} row(s), SQLSTATE {(sqlState.Length == 0 ? "none" : sqlState)}, SQL hash {HashOf(sql)}. " +
                        $"The slow statement threshold is {Postgres.SlowStatementSeconds} s.");
                }
            }
            // ReSharper disable once EmptyGeneralCatchClause
            // codeql[cs/empty-catch-block]
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
            }
        }

        private static DynamicSqlOutcome Classify(Exception exception, CancellationToken token,
            out string sqlState)
        {
            sqlState = string.Empty;

            for (var inner = exception; inner != null; inner = inner.InnerException)
            {
                if (inner is not PostgresException postgres)
                {
                    continue;
                }

                sqlState = postgres.SqlState ?? string.Empty;
                break;
            }

            if (token.IsCancellationRequested || exception is OperationCanceledException)
            {
                return DynamicSqlOutcome.Cancelled;
            }

            if (exception != null && PostgresErrorDescriber.IsStatementTimeout(exception))
            {
                return DynamicSqlOutcome.TimedOut;
            }

            return DynamicSqlOutcome.Failed;
        }

        internal static string HashOf(string text)
        {
            return text == null
                ? "none"
                : Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(text)), 0, 4);
        }

        public async ValueTask DisposeAsync()
        {
            if (guarded == null)
            {
                return;
            }

            Record();

            try
            {
                await using var rollback = new ResilientNpgsqlCommand(guarded, "ROLLBACK");
                await rollback.ExecuteNonQueryAsync().ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn(
                        $"GuardScope: the ROLLBACK that ends the read only guard transaction failed ({ex.GetType().Name}: {ex.Message}). The connection is being closed so it is not reused inside an open transaction.",
                        ex);
                }

                try
                {
                    await guarded.CloseAsync().ConfigureAwait(false);
                }
                catch (Exception closeException) when (closeException is not OutOfMemoryException)
                {
                    if (log.IsWarnEnabled)
                    {
                        log.Warn("GuardScope: closing the connection after a failed ROLLBACK also failed.",
                            closeException);
                    }
                }
            }
        }
    }
}