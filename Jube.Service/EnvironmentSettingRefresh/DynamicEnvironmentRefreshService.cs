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

using System.Globalization;
using System.Net;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.Interfaces;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using log4net;

namespace Jube.Service.EnvironmentSettingRefresh
{
    public sealed class DynamicEnvironmentRefreshService(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IBackgroundJobRegistry backgroundJobs)
    {
        public const int DefaultRefreshSeconds = 15;
        private const int MaxValueLength = 4000;

        public async Task StartAsync(CancellationToken token)
        {
            var job = backgroundJobs.Register("DynamicEnvironmentRefreshService:Refresh");

            if (RefreshSeconds() <= 0)
            {
                return;
            }

            var instance = Dns.GetHostName();

            await BackgroundJobLoop.RunThroughPlatformHoldAsync(job, Interval,
                    async (run, cycle) => run.Items(await RefreshOnceAsync(instance, cycle).ConfigureAwait(false)),
                    log, token)
                .ConfigureAwait(false);
        }

        public async Task<int> RefreshOnceAsync(string instance, CancellationToken token = default)
        {
            List<EnvironmentSetting> carried;

            await using (var readContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                             dynamicEnvironment.AppSettings("ConnectionString"), log))
            {
                carried = await new EnvironmentSettingRepository(readContext)
                    .GetOverrideStateByInstanceAsync(instance, token).ConfigureAwait(false);
            }

            dynamicEnvironment.Apply(carried.Where(w => w.OverrideValue != null)
                .ToDictionary(w => w.Key, w => w.OverrideValue));

            var reported = dynamicEnvironment.Report().Select(r => new EnvironmentSetting
            {
                Key = r.Key,
                Value = r.Value is { Length: > MaxValueLength } ? r.Value[..MaxValueLength] : r.Value,
                SourceId = r.SourceId
            }).ToList();

            await using var writeContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            return await new EnvironmentSettingRepository(writeContext)
                .UpsertReportAsync(instance, reported, carried, token).ConfigureAwait(false);
        }

        private TimeSpan? Interval()
        {
            var seconds = RefreshSeconds();

            return seconds > 0 ? TimeSpan.FromSeconds(seconds) : null;
        }

        private int RefreshSeconds()
        {
            return int.TryParse(dynamicEnvironment.AppSettings("EnvironmentSettingRefreshSeconds"),
                NumberStyles.Integer, CultureInfo.InvariantCulture, out var seconds)
                ? seconds
                : DefaultRefreshSeconds;
        }
    }
}
