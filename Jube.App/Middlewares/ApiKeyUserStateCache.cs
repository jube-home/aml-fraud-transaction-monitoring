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

namespace Jube.App.Middlewares
{
    using System;
    using System.Collections.Concurrent;
    using System.Globalization;
    using System.Threading;
    using System.Threading.Tasks;
    using Cache;
    using Data.Context;
    using DynamicEnvironment;
    using log4net;
    using ResilientNpgsqlConnection;
    using Service.Invoke;
    using Service.Invoke.Interfaces;
    using Service.Invoke.Models;

    public sealed class ApiKeyUserStateCache : IInvokeUserStateSource
    {
        public const int DefaultSeconds = 60;
        public const int MaximumSeconds = 3600;
        private const int MaximumEntries = 10_000;
        private static readonly TimeSpan warningInterval = TimeSpan.FromSeconds(30);

        private readonly DynamicEnvironment dynamicEnvironment;

        private readonly ConcurrentDictionary<string, (InvokeUserState State, long ExpiresAt, bool Expired)> entries =
            new(StringComparer.Ordinal);

        private readonly Func<string, Task<InvokeUserState>> loader;
        private readonly ILog log;
        private readonly TimeProvider time;
        private long warnedAt;

        public ApiKeyUserStateCache(DynamicEnvironment dynamicEnvironment, ILog log,
            CacheService cacheService = null, TimeProvider timeProvider = null,
            Func<string, Task<InvokeUserState>> loader = null)
        {
            this.dynamicEnvironment = dynamicEnvironment;
            this.log = log;
            time = timeProvider ?? TimeProvider.System;
            this.loader = loader ?? LoadFromDatabaseAsync;

            if (cacheService != null)
            {
                cacheService.CacheUserStateRepository.OnUserStateChangedEvent +=
                    (_, e) => Invalidate(e.UserName);
            }
        }

        public int Seconds =>
            int.TryParse(dynamicEnvironment.AppSettings("ApiKeyUserStateCacheSeconds"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
                ? Math.Clamp(seconds, 0, MaximumSeconds)
                : DefaultSeconds;

        public Task<InvokeUserState> GetAsync(string userName)
        {
            return GetAsync(userName, true);
        }

        public async Task<InvokeUserState> GetAsync(string userName, bool serveHeldStateWhenUnreachable)
        {
            var seconds = Seconds;

            if (seconds == 0)
            {
                return await loader(userName).ConfigureAwait(false);
            }

            var now = time.GetTimestamp();
            var held = entries.TryGetValue(userName, out var known);

            if (held && known.ExpiresAt > now && (serveHeldStateWhenUnreachable || !known.Expired))
            {
                return known.State;
            }

            try
            {
                var state = await loader(userName).ConfigureAwait(false);
                Store(userName, state, now, seconds);

                return state;
            }
            catch (Exception ex) when (held && serveHeldStateWhenUnreachable
                                            && PostgresErrorClassification.IsUnavailable(ex)
                                            && !PostgresErrorClassification.IsConnectionAcquisitionTimeout(ex))
            {
                Warn(ex, now);
                entries[userName] = (known.State, now + seconds * time.TimestampFrequency, true);

                return known.State;
            }
        }

        public void Invalidate(string userName)
        {
            if (string.IsNullOrEmpty(userName))
            {
                entries.Clear();

                return;
            }

            entries.TryRemove(userName, out _);
        }

        private async Task<InvokeUserState> LoadFromDatabaseAsync(string userName)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                ShortTimeoutConnectionString.From(dynamicEnvironment.AppSettings("ConnectionString")), log, 0);

            return await InvokeUserStateLoader.LoadAsync(dbContext, userName, log).ConfigureAwait(false);
        }

        private void Store(string userName, InvokeUserState state, long now, int seconds)
        {
            if (entries.Count >= MaximumEntries)
            {
                Evict(now);
            }

            entries[userName] = (state, now + seconds * time.TimestampFrequency, false);
        }

        private void Evict(long now)
        {
            foreach (var entry in entries)
            {
                if (entry.Value.ExpiresAt <= now)
                {
                    entries.TryRemove(entry.Key, out _);
                }
            }

            if (entries.Count >= MaximumEntries)
            {
                entries.Clear();
            }
        }

        private void Warn(Exception exception, long now)
        {
            var last = Interlocked.Read(ref warnedAt);

            if (last != 0 && time.GetElapsedTime(last, now) < warningInterval
                || Interlocked.CompareExchange(ref warnedAt, now, last) != last)
            {
                return;
            }

            log.Warn("The database could not be reached to refresh the state of a user who authenticates by API " +
                     "Key. Continuing on the last state held for that user until it can be read again: " +
                     exception.Message);
        }
    }
}