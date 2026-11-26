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

using System.Diagnostics.CodeAnalysis;
using Jube.Dto.Repository.TenantRegistry;
using RulePoco = Jube.Data.Poco.TenantRegistry;

namespace Jube.Service.Repository.TenantRegistry
{
    internal static class TenantRegistryMapper
    {
        [return: NotNullIfNotNull(nameof(rulePoco))]
        public static TenantRegistryDto? ToDto(RulePoco? rulePoco) => rulePoco is null
            ? null
            : new TenantRegistryDto
            {
                Id = rulePoco.Id,
                Name = rulePoco.Name,
                Description = rulePoco.Description,
                Active = rulePoco.Active == 1,
                Locked = rulePoco.Locked == 1,
                CreatedDate = ToOffset(rulePoco.CreatedDate),
                CreatedUser = rulePoco.CreatedUser,
                UpdatedUser = rulePoco.UpdatedUser,
                UpdatedDate = ToOffset(rulePoco.UpdatedDate),
                Version = rulePoco.Version.GetValueOrDefault(),
                HttpAdaptationUrl = rulePoco.HttpAdaptationUrl,
                HttpAdaptationTimeoutMilliseconds = rulePoco.HttpAdaptationTimeoutMilliseconds.GetValueOrDefault(),
                HttpAdaptationValidateSsl = rulePoco.HttpAdaptationValidateSsl != 0,
                SvirfdRemoteLookupsEnabled = rulePoco.SvirfdRemoteLookupsEnabled != 0,
                ProcessTaskEmailModeId = rulePoco.ProcessTaskEmailModeId.GetValueOrDefault(),
                ProcessTaskEmailLanguageId = rulePoco.ProcessTaskEmailLanguageId.GetValueOrDefault(),
                DeletedUser = rulePoco.DeletedUser,
                DeletedDate = ToOffset(rulePoco.DeletedDate)
            };

        public static List<TenantRegistryDto> ToDto(IEnumerable<RulePoco> source) =>
            source.Select(rulePoco => ToDto(rulePoco)).ToList();

        public static RulePoco ToPoco(TenantRegistryDto dto) => new()
        {
            Version = dto.Version,
            Id = dto.Id,
            Name = dto.Name,
            Description = dto.Description,
            Active = (byte)(dto.Active ? 1 : 0),
            Locked = (byte)(dto.Locked ? 1 : 0),
            HttpAdaptationUrl = string.IsNullOrWhiteSpace(dto.HttpAdaptationUrl) ? null : dto.HttpAdaptationUrl.Trim(),
            HttpAdaptationTimeoutMilliseconds = dto.HttpAdaptationTimeoutMilliseconds == 0
                ? null
                : dto.HttpAdaptationTimeoutMilliseconds,
            HttpAdaptationValidateSsl = (byte)(dto.HttpAdaptationValidateSsl ? 1 : 0),
            SvirfdRemoteLookupsEnabled = (byte)(dto.SvirfdRemoteLookupsEnabled ? 1 : 0),
            ProcessTaskEmailModeId = (byte)dto.ProcessTaskEmailModeId,
            ProcessTaskEmailLanguageId = (byte)dto.ProcessTaskEmailLanguageId
        };

        private static DateTimeOffset? ToOffset(DateTime? value) =>
            value.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                : null;
    }
}