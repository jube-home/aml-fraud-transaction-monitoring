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

using Jube.AskJooby.Drift.Models;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using log4net;

namespace Jube.Service.AskJoobyConversation
{
    internal sealed class AskJoobyDriftEventWriter(
        string? connectionString,
        DbContext sharedContext,
        ILog log,
        int tenantRegistryId,
        int rootRunId,
        string userName)
    {
        private readonly SemaphoreSlim gate = new(1, 1);

        public async Task RecordAsync(DriftEventKind kind, string detailJson)
        {
            await gate.WaitAsync().ConfigureAwait(false);

            try
            {
                var eventKind = (AskJoobyTurnEventKind)(short)kind;

                if (string.IsNullOrWhiteSpace(connectionString))
                {
                    await new AskJoobyTurnEventRepository(sharedContext).InsertAsync(tenantRegistryId, rootRunId,
                        eventKind, detailJson, userName, CancellationToken.None).ConfigureAwait(false);

                    return;
                }

                await using var eventContext = DataConnectionDbContext
                    .GetResilientDbContextDataConnection(connectionString, log);

                await new AskJoobyTurnEventRepository(eventContext).InsertAsync(tenantRegistryId, rootRunId,
                    eventKind, detailJson, userName, CancellationToken.None).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not record a {kind} event runId={rootRunId}", ex);
            }
            finally
            {
                gate.Release();
            }
        }
    }
}
