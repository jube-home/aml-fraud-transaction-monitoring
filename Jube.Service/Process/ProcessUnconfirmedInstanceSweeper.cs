/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessUnconfirmedInstanceSweeper(
        DbContext dbContext,
        IProcessEngine engine,
        IProcessTenantMapper tenantMapper,
        int tenantRegistryId,
        ILog log,
        TimeSpan? grace = null,
        int pageSize = ProcessUnconfirmedInstanceSweeper.DefaultPageSize,
        int maximumRowsPerCycle = ProcessUnconfirmedInstanceSweeper.DefaultMaximumRowsPerCycle)
    {
        public static readonly TimeSpan DefaultGrace = TimeSpan.FromMinutes(10);
        public const int DefaultPageSize = 100;
        public const int DefaultMaximumRowsPerCycle = 1000;
        public const string AbandonedNote = "The process engine never confirmed that it started the instance.";

        public async Task<ProcessUnconfirmedSweepResult> SweepAsync(long afterId = 0,
            CancellationToken token = default)
        {
            var instances = new ProcessInstanceRepository(dbContext, tenantRegistryId);
            var createdBefore = DateTime.UtcNow - (grace ?? DefaultGrace);
            var engineTenant = tenantMapper.ToEngineTenantId(tenantRegistryId);
            var settled = 0;
            var examined = 0;
            var lastId = afterId;

            while (examined < maximumRowsPerCycle)
            {
                token.ThrowIfCancellationRequested();

                var rows = await instances.ListUnconfirmedAsync(createdBefore, lastId,
                    Math.Min(pageSize, maximumRowsPerCycle - examined), token).ConfigureAwait(false);

                if (rows.Count == 0)
                {
                    return new ProcessUnconfirmedSweepResult(settled, examined, lastId, true);
                }

                foreach (var row in rows)
                {
                    token.ThrowIfCancellationRequested();

                    lastId = row.Id;
                    examined++;

                    if (await SettleAsync(instances, engineTenant, row, token).ConfigureAwait(false))
                    {
                        settled++;
                    }
                }
            }

            return new ProcessUnconfirmedSweepResult(settled, examined, lastId, false);
        }

        private async Task<bool> SettleAsync(ProcessInstanceRepository instances, string engineTenant,
            Data.Poco.ProcessInstance row, CancellationToken token)
        {
            try
            {
                var engineInstanceId = await ProcessEngineInstanceFinder.FindAsync(engine, engineTenant, row, token)
                    .ConfigureAwait(false);

                if (engineInstanceId is null)
                {
                    await instances.AbandonUnconfirmedAsync(row.Id, AbandonedNote, token).ConfigureAwait(false);
                }
                else
                {
                    await instances.SetEngineInstanceIdAsync(row.Id, engineInstanceId, token).ConfigureAwait(false);
                }

                return true;
            }
            catch (ProcessEngineException ex)
            {
                log.Warn(
                    $"ProcessUnconfirmedInstanceSweeper: instance {row.Id} could not be settled ({ex.GetType().Name}).");

                return false;
            }
        }
    }
}