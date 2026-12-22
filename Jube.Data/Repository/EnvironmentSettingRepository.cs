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
using Jube.Data.Context;
using Jube.Data.Extensions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;

namespace Jube.Data.Repository
{
    public class EnvironmentSettingRepository(DbContext dbContext)
    {
        public const string ReporterUser = "Administrator";

        private readonly EnvironmentSettingVersionRepository versionRepository = new(dbContext);

        public Task<List<EnvironmentSettingInstanceSummary>> GetInstanceSummariesAsync(
            CancellationToken token = default)
        {
            return dbContext.EnvironmentSetting
                .GroupBy(g => g.Instance)
                .Select(g => new EnvironmentSettingInstanceSummary
                {
                    Instance = g.Key,
                    ReportedDate = g.Max(m => m.ReportedDate),
                    SettingCount = g.Count(),
                    OverrideCount = g.Count(c => c.OverrideValue != null)
                })
                .OrderBy(o => o.Instance)
                .ToListAsync(token);
        }

        public Task<List<EnvironmentSetting>> GetByInstanceOrderByKeyAsync(string instance,
            CancellationToken token = default)
        {
            return dbContext.EnvironmentSetting
                .Where(w => w.Instance == instance)
                .OrderBy(o => o.Key)
                .ToListAsync(token);
        }

        public Task<EnvironmentSetting> GetByInstanceKeyAsync(string instance, string key,
            CancellationToken token = default)
        {
            return dbContext.EnvironmentSetting
                .Where(w => w.Instance == instance && w.Key == key)
                .FirstOrDefaultAsync(token);
        }

        public Task<List<EnvironmentSetting>> GetOverrideStateByInstanceAsync(string instance,
            CancellationToken token = default)
        {
            return dbContext.EnvironmentSetting
                .Where(w => w.Instance == instance && w.Version > 0)
                .Select(s => new EnvironmentSetting
                    { Key = s.Key, OverrideValue = s.OverrideValue, Version = s.Version })
                .ToListAsync(token);
        }

        public async Task<int> UpsertReportAsync(string instance, IReadOnlyList<EnvironmentSetting> reported,
            IReadOnlyList<EnvironmentSetting> carried, CancellationToken token = default)
        {
            var existing = (await dbContext.EnvironmentSetting
                    .Where(w => w.Instance == instance)
                    .ToListAsync(token).ConfigureAwait(false))
                .ToDictionary(r => r.Key, StringComparer.Ordinal);

            var written = 0;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var now = DateTime.UtcNow;

                    foreach (var report in reported)
                    {
                        if (existing.TryGetValue(report.Key, out var row))
                        {
                            if (row.Value == report.Value && row.SourceId == report.SourceId)

                            {
                                continue;
                            }

                            var id = row.Id;
                            var value = report.Value;
                            var sourceId = report.SourceId;

                            await dbContext.EnvironmentSetting.Where(w => w.Id == id)
                                .Set(s => s.Value, value)
                                .Set(s => s.SourceId, sourceId)
                                .Set(s => s.ReportedDate, now)
                                .UpdateAsync(token).ConfigureAwait(false);
                        }
                        else
                        {
                            await dbContext.InsertWithInt32IdentityAsync(new EnvironmentSetting
                            {
                                Guid = Guid.NewGuid(),
                                Instance = instance,
                                Key = report.Key,
                                Value = report.Value,
                                SourceId = report.SourceId,
                                ReportedDate = now,
                                Version = 0,
                                CreatedDate = now,
                                CreatedUser = ReporterUser
                            }, token: token).ConfigureAwait(false);
                        }

                        written++;
                    }

                    foreach (var carry in carried)
                    {
                        if (await CarryForwardAsync(instance, carry, existing.GetValueOrDefault(carry.Key), now, token)
                                .ConfigureAwait(false))
                        {
                            written++;
                        }
                    }
                }, token).ConfigureAwait(false);
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return 0;
            }

            return written;
        }

        private async Task<bool> CarryForwardAsync(string instance, EnvironmentSetting carry,
            EnvironmentSetting existing, DateTime now, CancellationToken token)
        {
            int id;

            if (existing is null)
            {
                var current = await GetByInstanceKeyAsync(instance, carry.Key, token).ConfigureAwait(false);

                if (current is not null)
                {
                    existing = current;
                }
            }

            if (existing is null)
            {
                id = await dbContext.InsertWithInt32IdentityAsync(new EnvironmentSetting
                {
                    Guid = Guid.NewGuid(),
                    Instance = instance,
                    Key = carry.Key,
                    Value = null,
                    SourceId = (short)EnvironmentSettingSource.Default,
                    OverrideValue = carry.OverrideValue,
                    ReportedDate = now,
                    Version = carry.Version,
                    CreatedDate = now,
                    CreatedUser = ReporterUser,
                    UpdatedDate = now,
                    UpdatedUser = ReporterUser
                }, token: token).ConfigureAwait(false);
            }
            else
            {
                id = existing.Id;
                var overrideValue = carry.OverrideValue;
                var version = carry.Version;

                var updated = await dbContext.EnvironmentSetting
                    .Where(w => w.Id == id && w.Version < version)
                    .Set(s => s.OverrideValue, overrideValue)
                    .Set(s => s.Version, version)
                    .Set(s => s.UpdatedDate, now)
                    .Set(s => s.UpdatedUser, ReporterUser)
                    .UpdateAsync(token).ConfigureAwait(false);

                if (updated == 0)
                {
                    return false;
                }
            }

            var key = carry.Key;
            var carriedVersion = carry.Version;

            var recorded = await dbContext.EnvironmentSettingVersion
                .AnyAsync(w => w.Instance == instance && w.Key == key && w.Version == carriedVersion, token)
                .ConfigureAwait(false);

            if (!recorded)
            {
                await versionRepository.InsertAsync(new EnvironmentSettingVersion
                {
                    EnvironmentSettingId = id,
                    Instance = instance,
                    Key = key,
                    OverrideValue = carry.OverrideValue,
                    Version = carriedVersion,
                    ActionId = (short)(carry.OverrideValue is null
                        ? EnvironmentSettingAction.Clear
                        : EnvironmentSettingAction.Set),
                    AllInstances = 0,
                    CreatedUser = ReporterUser
                }, token).ConfigureAwait(false);
            }

            return true;
        }

        public async Task<EnvironmentSettingWriteOutcome> SetOverrideAsync(string instance, string key,
            string overrideValue, bool allInstances, int? expectedVersion, string userName,
            CancellationToken token = default)
        {
            var outcome = EnvironmentSettingWriteOutcome.Written;

            try
            {
                await dbContext.InTransactionAsync(async () =>
                {
                    var named = await GetByInstanceKeyAsync(instance, key, token).ConfigureAwait(false);

                    if (named is null)
                    {
                        outcome = EnvironmentSettingWriteOutcome.NotFound;

                        return;
                    }

                    if (expectedVersion is not null && expectedVersion != named.Version)
                    {
                        outcome = EnvironmentSettingWriteOutcome.Conflict;

                        return;
                    }

                    var targets = allInstances
                        ? await dbContext.EnvironmentSetting.Where(w => w.Key == key)
                            .ToListAsync(token).ConfigureAwait(false)
                        : [named];

                    var action = overrideValue is null ? EnvironmentSettingAction.Clear : EnvironmentSettingAction.Set;
                    var now = DateTime.UtcNow;

                    foreach (var target in targets)
                    {
                        var id = target.Id;
                        var version = target.Version;
                        var next = version + 1;

                        var updated = await dbContext.EnvironmentSetting
                            .Where(w => w.Id == id && w.Version == version)
                            .Set(s => s.OverrideValue, overrideValue)
                            .Set(s => s.Version, next)
                            .Set(s => s.UpdatedDate, now)
                            .Set(s => s.UpdatedUser, userName)
                            .UpdateAsync(token).ConfigureAwait(false);

                        if (updated == 0)
                        {
                            outcome = EnvironmentSettingWriteOutcome.Conflict;

                            continue;
                        }

                        await versionRepository.InsertAsync(new EnvironmentSettingVersion
                        {
                            EnvironmentSettingId = id,
                            Instance = target.Instance,
                            Key = key,
                            OverrideValue = overrideValue,
                            Version = next,
                            ActionId = (short)action,
                            AllInstances = (short)(allInstances ? 1 : 0),
                            CreatedUser = userName
                        }, token).ConfigureAwait(false);
                    }

                    if (outcome == EnvironmentSettingWriteOutcome.Conflict)
                    {
                        throw new OperationCanceledException();
                    }
                }, token).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (outcome == EnvironmentSettingWriteOutcome.Conflict)
            {
                return EnvironmentSettingWriteOutcome.Conflict;
            }
            catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
            {
                return EnvironmentSettingWriteOutcome.Conflict;
            }

            return outcome;
        }
    }
}