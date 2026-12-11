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

    internal static class AskJoobyAnalyticsInstanceVersionMapper
    {
        public static AskJoobyAnalyticsInstanceVersion ToVersion(AskJoobyAnalyticsInstance source)
        {
            return new AskJoobyAnalyticsInstanceVersion
            {
                Id = source.Id,
                CreatedDate = source.CreatedDate,
                Guid = source.Guid,
                TenantRegistryId = source.TenantRegistryId,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Name = source.Name,
                Active = source.Active,
                ResponsePayload = source.ResponsePayload,
                ReportTable = source.ReportTable,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                Version = source.Version,
                Deleted = source.Deleted,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                MonitoringThreshold = source.MonitoringThreshold,
                Description = source.Description
            };
        }

        public static AskJoobyAnalyticsInstance ToEntity(AskJoobyAnalyticsInstanceVersion version)
        {
            return new AskJoobyAnalyticsInstance
            {
                Guid = version.Guid,
                TenantRegistryId = version.TenantRegistryId.GetValueOrDefault(),
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Name = version.Name,
                Active = version.Active.GetValueOrDefault(),
                ResponsePayload = version.ResponsePayload.GetValueOrDefault(),
                ReportTable = version.ReportTable.GetValueOrDefault(),
                CreatedDate = version.CreatedDate.GetValueOrDefault(),
                CreatedUser = version.CreatedUser,
                UpdatedDate = version.UpdatedDate,
                Version = version.Version.GetValueOrDefault(),
                Deleted = version.Deleted.GetValueOrDefault(),
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                MonitoringThreshold = version.MonitoringThreshold,
                Description = version.Description
            };
        }
    }
}
