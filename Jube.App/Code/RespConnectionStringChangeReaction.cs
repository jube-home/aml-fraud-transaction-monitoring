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
using Jube.Cache;
using Jube.Cache.Models;
using log4net;

namespace Jube.App.Code
{
    public sealed class RespConnectionStringChangeReaction(
        ILog log,
        Func<string> currentValue,
        Func<string, CancellationToken, Task<RespReconnectOutcome>> reconnect,
        TimeSpan retryDelay,
        int maxAttempts) : IDisposable
    {
        public const string ConsumedKey = "RespConnectionString";

        private readonly CancellationTokenSource stopping = new();

        public Task Pending { get; private set; } = Task.CompletedTask;

        public void Dispose()
        {
            stopping.Cancel();
            stopping.Dispose();
        }

        public static RespConnectionStringChangeReaction Attach(
            DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            CacheService cacheService, ILog log)
        {
            var reaction = new RespConnectionStringChangeReaction(log,
                () => dynamicEnvironment.AppSettings(ConsumedKey),
                cacheService.ReconnectAsync,
                TimeSpan.FromSeconds(15), 20);

            dynamicEnvironment.Changed += reaction.OnChanged;

            return reaction;
        }

        public void OnChanged(IReadOnlyCollection<string> changedKeys)
        {
            if (!changedKeys.Any(a => string.Equals(DynamicEnvironment.LegacyRespSettingAliases.CurrentName(a) ?? a,
                    ConsumedKey,
                    StringComparison.Ordinal)))
            {
                return;
            }

            if (log.IsInfoEnabled)
            {
                log.Info(
                    $"The RESP connection string setting changed ({ConsumedKey}); the cache is being reconnected to the new server.");
            }

            Pending = Task.Run(() => ReactAsync(stopping.Token));
        }

        private async Task ReactAsync(CancellationToken token)
        {
            try
            {
                var target = currentValue();

                for (var attempt = 1; attempt <= maxAttempts; attempt++)
                {
                    var outcome = await reconnect(target, token).ConfigureAwait(false);

                    if (outcome != RespReconnectOutcome.Failed)
                    {
                        return;
                    }

                    if (attempt == maxAttempts)
                    {
                        break;
                    }

                    await Task.Delay(retryDelay, token).ConfigureAwait(false);

                    if (!string.Equals(currentValue(), target, StringComparison.Ordinal))
                    {
                        return;
                    }
                }

                log.Error(
                    $"The RESP connection string change could not be applied after {maxAttempts} attempts; the platform keeps running on the previous RESP server.");
            }
            // codeql[cs/empty-catch-block]
            catch (OperationCanceledException)
            {
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error("The RESP connection string change reaction failed while reconnecting the cache.", ex);
            }
        }
    }
}