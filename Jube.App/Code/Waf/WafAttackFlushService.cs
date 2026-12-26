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

using Jube.BackgroundJobs.PlatformHold;
using Jube.BackgroundJobs.Interfaces;
using System;
using System.Globalization;
using System.Linq;
using System.Net;
using System.Threading;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.BackgroundJobs;
using log4net;

namespace Jube.App.Code.Waf
{
    public sealed class WafAttackFlushService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        private const int MaxStoredTextLength = 512;
        private static readonly TimeSpan finalFlushTimeout = TimeSpan.FromSeconds(10);

        public async Task StartAsync(CancellationToken token)
        {
            var intervalValue = int.TryParse(dynamicEnvironment.AppSettings("WafFlushIntervalValue"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0
                ? value
                : 10;

            var job = backgroundJobs.Register("WafAttackFlush:Flush");

            try
            {
                var window = ComputeWindow(dynamicEnvironment.AppSettings("WafFlushInterval"), intervalValue);

                await BackgroundJobLoop.RunAsync(job, window, window, async (run, cancellationToken) =>
                {
                    try
                    {
                        await FlushAsync(run, cancellationToken).ConfigureAwait(false);
                    }
                    catch (Exception ex) when (ex is not OperationCanceledException ||
                                               !cancellationToken.IsCancellationRequested)
                    {
                        run.Failed(ex);
                        log.Error($"Waf: A flush of captured attacks has failed as {ex}.");
                    }
                }, log, null, token).ConfigureAwait(false);
            }
            finally
            {
                await FinalFlushAsync(job).ConfigureAwait(false);
            }
        }

        private async Task FinalFlushAsync(BackgroundJob job)
        {
            if (PlatformHoldShutdown.SkipsStoreWork("WafAttackFlush", log.Info))
            {
                return;
            }

            try
            {
                using var finalRun = job.Start();
                using var bound = new CancellationTokenSource(finalFlushTimeout);

                await FlushAsync(finalRun, bound.Token).WaitAsync(finalFlushTimeout, bound.Token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Error("Waf: The final flush of captured attacks on stopping has failed.", ex);
            }
        }

        private static string Clean(string value)
        {
            var redacted = Storable(SensitiveTextRedactor.Redact(value));

            return redacted is { Length: > MaxStoredTextLength } ? redacted[..MaxStoredTextLength] : redacted;
        }

        private static string Storable(string value)
        {
            return string.IsNullOrEmpty(value) ? value : value.Replace("\0", "\\0", StringComparison.Ordinal);
        }

        private static TimeSpan ComputeWindow(string interval, int intervalValue)
        {
            return interval switch
            {
                "s" => TimeSpan.FromSeconds(intervalValue),
                "n" => TimeSpan.FromMinutes(intervalValue),
                "h" => TimeSpan.FromHours(intervalValue),
                _ => TimeSpan.FromDays(intervalValue)
            };
        }

        private async Task FlushAsync(BackgroundJobRun run, CancellationToken token)
        {
            var drained = WafAttackCapture.DrainAll();

            if (drained.Count == 0)
            {
                run.Skipped();

                return;
            }

            var instance = Dns.GetHostName();

            var models = drained.Select(record => new WafAttack
            {
                CreatedDate = record.CreatedDate,
                Transport = record.Transport,
                Route = Clean(record.Route),
                Method = Storable(record.Method),
                RemoteIp = Storable(record.RemoteIp),
                UserName = Storable(record.UserName),
                WafSignatureId = record.SignatureId,
                SignatureName = record.SignatureName,
                Category = record.Category,
                MatchedField = Clean(record.MatchedField),
                MatchedValue = Clean(record.MatchedValue),
                Action = record.Action,
                CorrelationId = Storable(record.CorrelationId),
                Instance = instance
            }).ToList();

            try
            {
                await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                    dynamicEnvironment.AppSettings("ConnectionString"), log);

                await new WafAttackRepository(dbContext).BulkCopyAsync(models, token).ConfigureAwait(false);
            }
            catch
            {
                foreach (var record in drained)
                {
                    WafAttackCapture.Enqueue(record);
                }

                throw;
            }

            run.Items(models.Count);

            if (log.IsDebugEnabled)
            {
                log.Debug($"Waf: Bulk inserted {models.Count} captured attacks.");
            }
        }
    }
}