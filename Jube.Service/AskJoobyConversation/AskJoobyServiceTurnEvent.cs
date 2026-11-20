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

using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using log4net;

namespace Jube.Service.AskJoobyConversation
{
    internal static class AskJoobyServiceTurnEvent
    {
        public static async Task RecordAsync(DbContext dbContext, ILog log, int tenantRegistryId, int rootRunId,
            AskJoobyTurnEventKind kind, string detailJson, string? userName, CancellationToken token)
        {
            try
            {
                await new AskJoobyTurnEventRepository(dbContext)
                    .InsertAsync(tenantRegistryId, rootRunId, kind, detailJson, userName ?? string.Empty, token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.Warn($"AskJoobyConversation: could not record a {kind} event runId={rootRunId}", ex);
            }
        }
    }
}
