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

    internal static class EntityAnalysisModelResponseElevationRangeVersionMapper
    {
        public static EntityAnalysisModelResponseElevationRangeVersion ToVersion(
            EntityAnalysisModelResponseElevationRange source)
        {
            return new EntityAnalysisModelResponseElevationRangeVersion
            {
                Id = source.Id,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Name = source.Name,
                Minimum = source.Minimum,
                Maximum = source.Maximum,
                Decline = source.Decline,
                Hold = source.Hold,
                Locked = source.Locked,
                Active = source.Active,
                Content = source.Content,
                Redirect = source.Redirect,
                ForeColor = source.ForeColor,
                BackColor = source.BackColor,
                EnableHttpEndpoint = source.EnableHttpEndpoint,
                HttpEndpoint = source.HttpEndpoint,
                HttpEndpointTypeId = source.HttpEndpointTypeId,
                EnableNotification = source.EnableNotification,
                NotificationTypeId = source.NotificationTypeId,
                NotificationDestination = source.NotificationDestination,
                NotificationSubject = source.NotificationSubject,
                NotificationBody = source.NotificationBody,
                CreatedDate = source.CreatedDate,
                CreatedUser = source.CreatedUser,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Version = source.Version,
                InheritedId = source.InheritedId,
                Guid = source.Guid,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                ImportId = source.ImportId,
                HttpEndpointHeaderName = source.HttpEndpointHeaderName,
                HttpEndpointCredentialVariable = source.HttpEndpointCredentialVariable,
                Description = source.Description,
                HoldPeriodHours = source.HoldPeriodHours,
                HoldPeriodInterval = source.HoldPeriodInterval,
                HoldPeriodValue = source.HoldPeriodValue
            };
        }

        public static EntityAnalysisModelResponseElevationRange ToEntity(
            EntityAnalysisModelResponseElevationRangeVersion version)
        {
            return new EntityAnalysisModelResponseElevationRange
            {
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Name = version.Name,
                Minimum = version.Minimum,
                Maximum = version.Maximum,
                Decline = version.Decline,
                Hold = version.Hold,
                Locked = version.Locked,
                Active = version.Active,
                Content = version.Content,
                Redirect = version.Redirect,
                ForeColor = version.ForeColor,
                BackColor = version.BackColor,
                EnableHttpEndpoint = version.EnableHttpEndpoint,
                HttpEndpoint = version.HttpEndpoint,
                HttpEndpointTypeId = version.HttpEndpointTypeId,
                EnableNotification = version.EnableNotification,
                NotificationTypeId = version.NotificationTypeId,
                NotificationDestination = version.NotificationDestination,
                NotificationSubject = version.NotificationSubject,
                NotificationBody = version.NotificationBody,
                CreatedDate = version.CreatedDate,
                CreatedUser = version.CreatedUser,
                Deleted = version.Deleted,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Version = version.Version,
                InheritedId = version.InheritedId,
                Guid = version.Guid,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser,
                ImportId = version.ImportId,
                HttpEndpointHeaderName = version.HttpEndpointHeaderName,
                HttpEndpointCredentialVariable = version.HttpEndpointCredentialVariable,
                Description = version.Description,
                HoldPeriodHours = version.HoldPeriodHours,
                HoldPeriodInterval = version.HoldPeriodInterval,
                HoldPeriodValue = version.HoldPeriodValue
            };
        }
    }
}