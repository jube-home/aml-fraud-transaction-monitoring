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
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Engine.Helpers;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Repository.Case;
using log4net;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Process
{
    public sealed class ProcessTaskCaseLockRelease(
        DynamicEnvironment.DynamicEnvironment dynamicEnvironment,
        ILog log,
        IStringLocalizerFactory stringLocalizerFactory,
        IServiceChangeBus serviceChangeBus)
    {
        public async Task ReleaseAsync(string user, int caseId)
        {
            await using var dbContext = DataConnectionDbContext.GetResilientDbContextDataConnection(
                dynamicEnvironment.AppSettings("ConnectionString"), log);

            var pending = (short)CaseDecisionState.Pending;

            if (await new CaseDecisionRequestRepository(dbContext, user).ExistsByCaseIdStateIdAsync(caseId, pending)
                    .ConfigureAwait(false))
            {
                return;
            }

            var cases = await CaseService.CreateAsync(dbContext, user, log, stringLocalizerFactory, serviceChangeBus,
                dynamicEnvironment, new JsonSerializationHelper()).ConfigureAwait(false);

            var found = await cases.GetByIdAsync(caseId).ConfigureAwait(false);

            if (found is null || !found.Locked || !string.Equals(found.LockedUser, user, StringComparison.Ordinal))
            {
                return;
            }

            found.Locked = false;
            found.LockedUser = null;

            await cases.UpdateAsync(found).ConfigureAwait(false);
        }
    }
}
