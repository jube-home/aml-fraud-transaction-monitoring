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
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Process
{
    public sealed class ProcessIdentityResolver(Func<DbContext> contextFactory, ILog log) : IProcessIdentityResolver
    {
        public async Task<ProcessIdentity?> ResolveAsync(
            int tenantRegistryId, string? userName, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                return null;
            }

            await using var dbContext = contextFactory();

            var tenant = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false);

            if (tenant != tenantRegistryId)
            {
                return null;
            }

            var validation = await PermissionValidation.CreateAsync(dbContext, userName, log, token)
                .ConfigureAwait(false);

            return validation.ActiveUser
                ? new ProcessIdentity(userName, tenantRegistryId, validation.Holds)
                : null;
        }
    }
}
