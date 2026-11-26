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

    internal static class CaseWorkflowActionVersionMapper
    {
        public static CaseWorkflowActionVersion ToVersion(CaseWorkflowAction source)
        {
            return new CaseWorkflowActionVersion
            {
                Id = source.Id,
                CaseWorkflowId = source.CaseWorkflowId,
                Name = source.Name,
                Active = source.Active,
                Locked = source.Locked,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                Deleted = source.Deleted,
                DeletedUser = source.DeletedUser,
                DeletedDate = source.DeletedDate,
                InheritedId = source.InheritedId,
                Version = source.Version,
                EnableHttpEndpoint = source.EnableHttpEndpoint,
                HttpEndpoint = source.HttpEndpoint,
                HttpEndpointTypeId = source.HttpEndpointTypeId,
                EnableNotification = source.EnableNotification,
                NotificationTypeId = source.NotificationTypeId,
                NotificationDestination = source.NotificationDestination,
                NotificationSubject = source.NotificationSubject,
                NotificationBody = source.NotificationBody,
                Guid = source.Guid,
                Sql = source.Sql,
                Description = source.Description
            };
        }
    }
}
