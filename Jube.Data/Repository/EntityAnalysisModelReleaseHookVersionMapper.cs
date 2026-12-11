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

namespace Jube.Data.Repository
{
    using Poco;

    internal static class EntityAnalysisModelReleaseHookVersionMapper
    {
        public static EntityAnalysisModelReleaseHookVersion ToVersion(EntityAnalysisModelReleaseHook source)
        {
            return new EntityAnalysisModelReleaseHookVersion
            {
                Id = source.Id,
                Guid = source.Guid,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Name = source.Name,
                Active = source.Active,
                Locked = source.Locked,
                SourceField = source.SourceField,
                SourceValue = source.SourceValue,
                ReleaseUrl = source.ReleaseUrl,
                RefuseUrl = source.RefuseUrl,
                HttpEndpointTypeId = source.HttpEndpointTypeId,
                HeaderName = source.HeaderName,
                CredentialVariable = source.CredentialVariable,
                Body = source.Body,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Version = source.Version,
                InheritedId = source.InheritedId,
                ImportId = source.ImportId,
                Description = source.Description,
                EnableNotification = source.EnableNotification,
                NotificationTypeId = source.NotificationTypeId,
                NotificationDestination = source.NotificationDestination,
                ReleaseNotificationSubject = source.ReleaseNotificationSubject,
                ReleaseNotificationBody = source.ReleaseNotificationBody,
                RefuseNotificationSubject = source.RefuseNotificationSubject,
                RefuseNotificationBody = source.RefuseNotificationBody
            };
        }

        public static EntityAnalysisModelReleaseHook ToEntity(EntityAnalysisModelReleaseHookVersion version)
        {
            return new EntityAnalysisModelReleaseHook
            {
                Guid = version.Guid,
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Name = version.Name,
                Active = version.Active,
                Locked = version.Locked,
                SourceField = version.SourceField,
                SourceValue = version.SourceValue,
                ReleaseUrl = version.ReleaseUrl,
                RefuseUrl = version.RefuseUrl,
                HttpEndpointTypeId = version.HttpEndpointTypeId,
                HeaderName = version.HeaderName,
                CredentialVariable = version.CredentialVariable,
                Body = version.Body,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser,
                Deleted = version.Deleted,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Version = version.Version,
                InheritedId = version.InheritedId,
                ImportId = version.ImportId,
                Description = version.Description,
                EnableNotification = version.EnableNotification,
                NotificationTypeId = version.NotificationTypeId,
                NotificationDestination = version.NotificationDestination,
                ReleaseNotificationSubject = version.ReleaseNotificationSubject,
                ReleaseNotificationBody = version.ReleaseNotificationBody,
                RefuseNotificationSubject = version.RefuseNotificationSubject,
                RefuseNotificationBody = version.RefuseNotificationBody
            };
        }
    }
}
