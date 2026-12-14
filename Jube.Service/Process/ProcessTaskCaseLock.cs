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
using Jube.Dto.Options;
using Jube.Dto.Query.CaseSupervision;
using Jube.Engine.Helpers;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Query.CaseSupervision;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Case;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Process
{
    public static class ProcessTaskCaseLock
    {
        public static Func<int, string?, Task> Create(
            DbContext dbContext, string? user, ILog log, IStringLocalizerFactory stringLocalizerFactory,
            IServiceChangeBus serviceChangeBus, DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
            JsonSerializationHelper jsonSerializationHelper, CancellationToken token)
        {
            return async (caseId, lockTo) =>
            {
                var cases = await CaseService.CreateAsync(dbContext, user, log, stringLocalizerFactory,
                    serviceChangeBus, dynamicEnvironment, jsonSerializationHelper, token);

                var found = await cases.GetByIdAsync(caseId, token)
                            ?? throw new NotFoundException("The case of this task no longer exists.");

                const short pending = (short)CaseDecisionState.Pending;

                if (await new CaseDecisionRequestRepository(dbContext, user)
                        .ExistsByCaseIdStateIdAsync(caseId, pending, token))
                {
                    return;
                }

                if (lockTo is not null)
                {
                    if (found.Locked && string.Equals(found.LockedUser, lockTo, StringComparison.Ordinal))
                    {
                        return;
                    }

                    if (!string.Equals(lockTo, user, StringComparison.Ordinal))
                    {
                        var supervision = await CaseSupervisionService.CreateAsync(dbContext, user, log,
                            stringLocalizerFactory, serviceChangeBus, token);

                        await supervision.ReassignAsync(
                            new CaseSupervisionReassignDto { CaseId = caseId, ToUser = lockTo },
                            token);

                        return;
                    }

                    found.Locked = true;
                    found.LockedUser = lockTo;
                }
                else
                {
                    if (!found.Locked)
                    {
                        return;
                    }

                    found.Locked = false;
                    found.LockedUser = null;
                }

                await cases.UpdateAsync(found, token);
            };
        }
    }
}