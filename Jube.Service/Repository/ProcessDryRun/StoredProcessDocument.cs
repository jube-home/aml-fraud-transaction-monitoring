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

using System.Security.Cryptography;
using System.Text;
using FluentValidation.Results;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Process.Abstractions.Models;
using Jube.Resources;
using Jube.Service.Exceptions.Repository.Process;
using Microsoft.Extensions.Localization;

namespace Jube.Service.Repository.ProcessDryRun
{
    public static class StoredProcessDocument
    {
        public static bool Matches(string content, string contentHash)
        {
            return string.Equals(Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(content))), contentHash,
                StringComparison.OrdinalIgnoreCase);
        }

        internal static async Task<string> LoadAsync(DbContext dbContext, int tenantRegistryId, string userName,
            int versionId, IStringLocalizer strings, CancellationToken token)
        {
            var version = await new ProcessDefinitionVersionRepository(dbContext, userName)
                              .GetByIdAsync(versionId, token).ConfigureAwait(false)
                          ?? throw new NotFoundException(strings[ProcessDryRunResources.VersionNotFound]);

            var definition = await new ProcessDefinitionRepository(dbContext, tenantRegistryId, userName)
                                 .GetByIdAsync(version.ProcessDefinitionId, token).ConfigureAwait(false)
                             ?? throw new NotFoundException(strings[ProcessDryRunResources.VersionNotFound]);

            if (definition.KindId != (byte)ProcessDefinitionKind.Bpmn)
            {
                throw new DtoValidationException(new ValidationResult(
                [
                    new ValidationFailure("VersionId", strings[ProcessDryRunResources.NotAProcess])
                    {
                        ErrorCode = "NotAProcess"
                    }
                ]));
            }

            return Matches(version.Content, version.ContentHash)
                ? version.Content
                : throw new ConflictException(strings[ProcessDryRunResources.ContentChanged]);
        }
    }
}
