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

namespace Jube.Engine.BackgroundTasks.TaskStarters.QueueWork
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Data.Repository.Models;
    using EntityAnalysisModelInvoke.Models.Payload.EntityAnalysisModelInstanceEntryPayload;
    using RespMessageQueue;
    using RespMessageQueue.Models;

    public class TagArchiveBacklog(
        Func<RespMessageQueue<EntityAnalysisModelInstanceEntryPayload>> archive,
        Func<IReadOnlyList<EntityAnalysisModelQueueOwner>> owners)
    {
        public async Task<bool> IsDrainedAsync(int tenantRegistryId, CancellationToken token = default)
        {
            var queue = archive();
            var known = owners();

            if (queue == null || known.Count == 0)
            {
                return false;
            }

            foreach (var owner in known.Where(w => w.TenantRegistryId == tenantRegistryId))
            {
                if (await queue.HasPendingAsync(new RespMessageQueueOwner(tenantRegistryId, owner.Guid), token)
                        .ConfigureAwait(false))
                {
                    return false;
                }
            }

            return true;
        }
    }
}
