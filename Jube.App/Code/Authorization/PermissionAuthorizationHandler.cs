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

namespace Jube.App.Code.Authorization
{
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Interfaces;
    using log4net;
    using Microsoft.AspNetCore.Authorization;
    using Microsoft.AspNetCore.Http;
    using Models;

    public sealed class PermissionAuthorizationHandler(IPermissionValidationReader reader, ILog log)
        : IAuthorizationHandler
    {
        public async Task HandleAsync(AuthorizationHandlerContext context)
        {
            var pending = context.PendingRequirements
                .Where(w => w is PermissionRequirement or LandlordRequirement)
                .ToList();

            if (pending.Count == 0)
            {
                return;
            }

            var userName = context.User.Identity is { IsAuthenticated: true } identity ? identity.Name : null;

            if (string.IsNullOrWhiteSpace(userName))
            {
                return;
            }

            var token = context.Resource is HttpContext httpContext
                ? httpContext.RequestAborted
                : CancellationToken.None;

            var permissionValidation = await reader.ReadAsync(userName, token).ConfigureAwait(false);

            if (!permissionValidation.InTenant)
            {
                if (log.IsWarnEnabled)
                {
                    log.Warn($"Authorization: refused user={userName} (the user is in no tenant)");
                }

                return;
            }

            foreach (var requirement in pending)
            {
                var met = requirement switch
                {
                    PermissionRequirement permission => permissionValidation.Validate(permission.AnyOf),
                    LandlordRequirement => permissionValidation.Landlord,
                    _ => false
                };

                if (met)
                {
                    context.Succeed(requirement);
                }
                else if (log.IsWarnEnabled)
                {
                    log.Warn($"Authorization: {Describe(requirement)} refused user={userName}");
                }
            }
        }

        private static string Describe(IAuthorizationRequirement requirement)
        {
            return requirement is PermissionRequirement permission
                ? $"permission specs=[{string.Join(",", permission.AnyOf)}]"
                : "landlord";
        }
    }
}
