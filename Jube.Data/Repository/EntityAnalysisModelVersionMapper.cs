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

    internal static class EntityAnalysisModelVersionMapper
    {
        public static EntityAnalysisModelVersion ToVersion(EntityAnalysisModel source)
        {
            return new EntityAnalysisModelVersion
            {
                Id = source.Id,
                Name = source.Name,
                CreatedDate = source.CreatedDate,
                Guid = source.Guid,
                EntryXPath = source.EntryXPath,
                ReferenceDateXPath = source.ReferenceDateXPath,
                CreatedUser = source.CreatedUser,
                UpdatedDate = source.UpdatedDate,
                UpdatedUser = source.UpdatedUser,
                DeletedDate = source.DeletedDate,
                DeletedUser = source.DeletedUser,
                Active = source.Active,
                Locked = source.Locked,
                Deleted = source.Deleted,
                EntryName = source.EntryName,
                ReferenceDateName = source.ReferenceDateName,
                TenantRegistryId = source.TenantRegistryId,
                CacheFetchLimit = source.CacheFetchLimit,
                ReferenceDatePayloadLocationTypeId = source.ReferenceDatePayloadLocationTypeId,
                MaxResponseElevation = source.MaxResponseElevation,
                MaxResponseElevationInterval = source.MaxResponseElevationInterval,
                MaxResponseElevationValue = source.MaxResponseElevationValue,
                MaxResponseElevationThreshold = source.MaxResponseElevationThreshold,
                MaxActivationWatcherInterval = source.MaxActivationWatcherInterval,
                MaxActivationWatcherValue = source.MaxActivationWatcherValue,
                MaxActivationWatcherThreshold = source.MaxActivationWatcherThreshold,
                ActivationWatcherSample = source.ActivationWatcherSample,
                PromoteActivationArchive = source.PromoteActivationArchive,
                EnableActivationArchive = source.EnableActivationArchive,
                EnableCache = source.EnableCache,
                EnableTtlCounter = source.EnableTtlCounter,
                EnableSanctionCache = source.EnableSanctionCache,
                EnableRdbmsArchive = source.EnableRdbmsArchive,
                Version = source.Version,
                EnableImplicitAsync = source.EnableImplicitAsync,
                ImplicitAsyncTimeoutMilliseconds = source.ImplicitAsyncTimeoutMilliseconds,
                EnableTrace = source.EnableTrace,
                EnableLogsInfo = source.EnableLogsInfo,
                LogsWarnThresholdMilliseconds = source.LogsWarnThresholdMilliseconds,
                EnableLogsInResponse = source.EnableLogsInResponse,
                EnableSampling = source.EnableSampling,
                SamplePercentage = source.SamplePercentage,
                EnableLogsWarnThreshold = source.EnableLogsWarnThreshold,
                EnableLogs = source.EnableLogs,
                EnablePayloadJObject = source.EnablePayloadJObject,
                Description = source.Description,
                CacheTtlInterval = source.CacheTtlInterval,
                CacheTtlIntervalValue = source.CacheTtlIntervalValue,
                EnableActivationWatcher = source.EnableActivationWatcher,
                EnableResponseElevationLimit = source.EnableResponseElevationLimit,
                EntryPayloadLocationTypeId = source.EntryPayloadLocationTypeId,
                ApprovalRequirements = source.ApprovalRequirements
            };
        }

        public static EntityAnalysisModel ToEntity(EntityAnalysisModelVersion version)
        {
            return new EntityAnalysisModel
            {
                Name = version.Name,
                CreatedDate = version.CreatedDate,
                Guid = version.Guid,
                EntryXPath = version.EntryXPath,
                ReferenceDateXPath = version.ReferenceDateXPath,
                CreatedUser = version.CreatedUser,
                UpdatedDate = version.UpdatedDate,
                UpdatedUser = version.UpdatedUser,
                DeletedDate = version.DeletedDate,
                DeletedUser = version.DeletedUser,
                Active = version.Active,
                Locked = version.Locked,
                Deleted = version.Deleted,
                EntryName = version.EntryName,
                ReferenceDateName = version.ReferenceDateName,
                TenantRegistryId = version.TenantRegistryId,
                CacheFetchLimit = version.CacheFetchLimit,
                CacheTtlInterval = version.CacheTtlInterval,
                CacheTtlIntervalValue = version.CacheTtlIntervalValue,
                ReferenceDatePayloadLocationTypeId = version.ReferenceDatePayloadLocationTypeId,
                MaxResponseElevation = version.MaxResponseElevation,
                MaxResponseElevationInterval = version.MaxResponseElevationInterval,
                MaxResponseElevationValue = version.MaxResponseElevationValue,
                MaxResponseElevationThreshold = version.MaxResponseElevationThreshold,
                MaxActivationWatcherInterval = version.MaxActivationWatcherInterval,
                MaxActivationWatcherValue = version.MaxActivationWatcherValue,
                MaxActivationWatcherThreshold = version.MaxActivationWatcherThreshold,
                ActivationWatcherSample = version.ActivationWatcherSample,
                PromoteActivationArchive = version.PromoteActivationArchive,
                EnableActivationArchive = version.EnableActivationArchive,
                EnableCache = version.EnableCache,
                EnableTtlCounter = version.EnableTtlCounter,
                EnableSanctionCache = version.EnableSanctionCache,
                EnableRdbmsArchive = version.EnableRdbmsArchive,
                EnableActivationWatcher = version.EnableActivationWatcher,
                EnableResponseElevationLimit = version.EnableResponseElevationLimit,
                Version = version.Version,
                EnableImplicitAsync = version.EnableImplicitAsync,
                ImplicitAsyncTimeoutMilliseconds = version.ImplicitAsyncTimeoutMilliseconds,
                EnableTrace = version.EnableTrace,
                EnableLogsInfo = version.EnableLogsInfo,
                LogsWarnThresholdMilliseconds = version.LogsWarnThresholdMilliseconds,
                EnableLogsInResponse = version.EnableLogsInResponse,
                EnableSampling = version.EnableSampling,
                SamplePercentage = version.SamplePercentage,
                EnableLogsWarnThreshold = version.EnableLogsWarnThreshold,
                EnableLogs = version.EnableLogs,
                EnablePayloadJObject = version.EnablePayloadJObject,
                Description = version.Description,
                EntryPayloadLocationTypeId = version.EntryPayloadLocationTypeId,
                ApprovalRequirements = version.ApprovalRequirements
            };
        }
    }
}
