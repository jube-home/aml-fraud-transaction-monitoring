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
using Jube.Dto.Repository.EntityAnalysisModelReleaseHook;
using HookPoco = Jube.Data.Poco.EntityAnalysisModelReleaseHook;

namespace Jube.Service.Repository.EntityAnalysisModelReleaseHook
{
    internal static class EntityAnalysisModelReleaseHookMapper
    {
        [return: NotNullIfNotNull(nameof(hook))]
        public static EntityAnalysisModelReleaseHookDto? ToDto(HookPoco? hook)
        {
            return hook is null
                ? null
                : new EntityAnalysisModelReleaseHookDto
                {
                    Id = hook.Id,
                    EntityAnalysisModelId = hook.EntityAnalysisModelId.GetValueOrDefault(),
                    Name = hook.Name,
                    Description = hook.Description,
                    Active = hook.Active == 1,
                    Locked = hook.Locked == 1,
                    SourceField = hook.SourceField,
                    SourceValue = hook.SourceValue,
                    ReleaseUrl = hook.ReleaseUrl,
                    RefuseUrl = hook.RefuseUrl,
                    HttpEndpointTypeId = hook.HttpEndpointTypeId.GetValueOrDefault(),
                    HeaderName = hook.HeaderName,
                    CredentialVariable = hook.CredentialVariable,
                    Body = hook.Body,
                    EnableNotification = hook.EnableNotification == 1,
                    NotificationTypeId = hook.NotificationTypeId.GetValueOrDefault(),
                    NotificationDestination = hook.NotificationDestination,
                    ReleaseNotificationSubject = hook.ReleaseNotificationSubject,
                    ReleaseNotificationBody = hook.ReleaseNotificationBody,
                    RefuseNotificationSubject = hook.RefuseNotificationSubject,
                    RefuseNotificationBody = hook.RefuseNotificationBody,
                    Guid = hook.Guid,
                    CreatedDate = ToOffset(hook.CreatedDate),
                    CreatedUser = hook.CreatedUser,
                    UpdatedUser = hook.UpdatedUser,
                    UpdatedDate = ToOffset(hook.UpdatedDate),
                    Version = hook.Version.GetValueOrDefault(),
                    DeletedUser = hook.DeletedUser,
                    DeletedDate = ToOffset(hook.DeletedDate)
                };
        }

        public static List<EntityAnalysisModelReleaseHookDto> ToDto(IEnumerable<HookPoco> source)
        {
            return [.. source.Select(hook => ToDto(hook))];
        }

        public static HookPoco ToPoco(EntityAnalysisModelReleaseHookDto dto)
        {
            return new HookPoco
            {
                Version = dto.Version,
                Id = dto.Id,
                EntityAnalysisModelId = dto.EntityAnalysisModelId,
                Name = dto.Name,
                Description = dto.Description,
                Active = (byte)(dto.Active ? 1 : 0),
                Locked = (byte)(dto.Locked ? 1 : 0),
                SourceField = dto.SourceField,
                SourceValue = dto.SourceValue,
                ReleaseUrl = dto.ReleaseUrl,
                RefuseUrl = dto.RefuseUrl,
                HttpEndpointTypeId = (byte)dto.HttpEndpointTypeId,
                HeaderName = dto.HeaderName,
                CredentialVariable = dto.CredentialVariable,
                Body = dto.Body,
                EnableNotification = (byte)(dto.EnableNotification ? 1 : 0),
                NotificationTypeId = (byte)dto.NotificationTypeId,
                NotificationDestination = dto.NotificationDestination,
                ReleaseNotificationSubject = dto.ReleaseNotificationSubject,
                ReleaseNotificationBody = dto.ReleaseNotificationBody,
                RefuseNotificationSubject = dto.RefuseNotificationSubject,
                RefuseNotificationBody = dto.RefuseNotificationBody
            };
        }

        private static DateTimeOffset? ToOffset(DateTime? value)
        {
            return value.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                : null;
        }
    }
}