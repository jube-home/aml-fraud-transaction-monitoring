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

using System.Data.Common;
using System.Diagnostics;
using System.Net.Sockets;
using System.Security.Cryptography;
using Jube.BackgroundJobs.Models;

namespace Jube.BackgroundJobs
{
    public static class BackgroundJobErrors
    {
        private static string? DefaultSqlStateReader(Exception exception)
        {
            return (exception as DbException)?.SqlState;
        }

        public static BackgroundJobErrorCategory Classify(Exception? exception,
            Func<Exception, string?>? sqlStateReader = null)
        {
            try
            {
                if (exception == null)
                {
                    return BackgroundJobErrorCategory.Unexpected;
                }

                var chain = Flatten(exception);

                foreach (var state in chain.Where(IsDatabase).Select(e => ReadSqlState(e, sqlStateReader)))
                {
                    if (state != null)
                    {
                        if (state == "57014")
                        {
                            return BackgroundJobErrorCategory.DatabaseTimeout;
                        }

                        if (state.StartsWith("08", StringComparison.Ordinal) ||
                            state.StartsWith("53", StringComparison.Ordinal) ||
                            state is "57P01" or "57P02" or "57P03")
                        {
                            return BackgroundJobErrorCategory.DatabaseUnavailable;
                        }
                    }

                    if (chain.Any(c => c is TimeoutException))
                    {
                        return BackgroundJobErrorCategory.DatabaseTimeout;
                    }

                    return chain.Any(c => c is SocketException or IOException)
                        ? BackgroundJobErrorCategory.DatabaseUnavailable
                        : BackgroundJobErrorCategory.DatabaseError;
                }

                if (chain.Any(e => e is TimeoutException))
                {
                    return BackgroundJobErrorCategory.Timeout;
                }

                if (chain.Any(e => e is OperationCanceledException))
                {
                    return BackgroundJobErrorCategory.Cancelled;
                }

                if (chain.Any(e => e is SocketException or IOException or HttpRequestException))
                {
                    return BackgroundJobErrorCategory.Network;
                }

                if (chain.Any(e => e.GetType().Name.Contains("Configuration", StringComparison.Ordinal)))
                {
                    return BackgroundJobErrorCategory.Configuration;
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                Trace.TraceError($"Background job error classification failed with {ex.GetType().Name}.");
            }

            return BackgroundJobErrorCategory.Unexpected;
        }

        public static string NewReference()
        {
            return Convert.ToHexString(RandomNumberGenerator.GetBytes(4)).ToLowerInvariant();
        }

        public static string Format(BackgroundJobErrorCategory category, string reference)
        {
            return category + " (ref " + reference + ")";
        }

        private static string? ReadSqlState(Exception exception, Func<Exception, string?>? sqlStateReader)
        {
            try
            {
                var state = (sqlStateReader ?? DefaultSqlStateReader).Invoke(exception);

                return string.IsNullOrWhiteSpace(state) || state.Length != 5 ? null : state.ToUpperInvariant();
            }
            catch (Exception caught) when (caught is not OutOfMemoryException)
            {
                return null;
            }
        }

        private static bool IsDatabase(Exception exception)
        {
            var type = exception.GetType();
            var ns = type.Namespace ?? string.Empty;

            return ns.StartsWith("Npgsql", StringComparison.Ordinal) ||
                   ns.StartsWith("LinqToDB", StringComparison.Ordinal) ||
                   ns.StartsWith("System.Data", StringComparison.Ordinal) ||
                   type.Name is "PostgresException" or "NpgsqlException" or "DbException" or "SqlException";
        }

        private static List<Exception> Flatten(Exception exception)
        {
            var list = new List<Exception>();
            Add(exception, list, 0);

            return list;
        }

        private static void Add(Exception exception, List<Exception> list, int depth)
        {
            while (true)
            {
                if (depth > 10 || list.Count > 50)
                {
                    return;
                }

                list.Add(exception);

                if (exception is AggregateException aggregate)
                {
                    foreach (var inner in aggregate.InnerExceptions)
                    {
                        Add(inner, list, depth + 1);
                    }

                    return;
                }

                if (exception.InnerException == null)
                {
                    return;
                }

                exception = exception.InnerException;
                depth++;
            }
        }
    }
}