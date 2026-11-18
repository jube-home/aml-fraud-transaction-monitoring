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
using Jube.Dto.Repository.ProcessTool;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Process.Tools;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Security;
using log4net;

namespace Jube.Service.Repository.ProcessTool
{
    public sealed class ProcessToolService
    {
        private static readonly int[] permissions = [ProcessDefinitionService.AuthorPermission];

        private readonly PermissionValidation permissionValidation;

        private ProcessToolService(PermissionValidation permissionValidation)
        {
            this.permissionValidation = permissionValidation;
        }

        public static IReadOnlyList<int> RequiredPermissions => permissions;

        public static async Task<ProcessToolService> CreateAsync(
            DbContext dbContext, string? userName, ILog log, CancellationToken token = default)
        {
            if (string.IsNullOrWhiteSpace(userName))
            {
                throw new NotAuthenticatedException("The request is not authenticated.");
            }

            _ = await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, userName, token)
                .ConfigureAwait(false) ?? throw new NotAuthenticatedException("The request is not authenticated.");

            return new ProcessToolService(
                await PermissionValidation.CreateAsync(dbContext, userName, log, token).ConfigureAwait(false));
        }

        public Task<List<ProcessToolDto>> ListAsync(CancellationToken token = default)
        {
            token.ThrowIfCancellationRequested();

            if (!permissionValidation.ActiveUser || !permissionValidation.Validate(permissions))
            {
                throw new ForbiddenException("The permission needed for this is not held.", permissions);
            }

            return Task.FromResult(ProcessToolRegistry.Default.Entries.Select(entry => new ProcessToolDto(
                entry.Name, entry.Group, entry.Title, entry.Description, entry.IsWrite ? "Write" : "Read",
                entry.RequiredPermissions,
                [.. entry.Parameters.Select(p => new ProcessToolParameterDto(p.Name, p.Description, p.JsonType,
                    p.Required, p.Values))],
                entry.Output)).ToList());
        }
    }
}
