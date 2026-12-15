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
using Jube.Data.Query;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityAnalysisModel;

namespace Jube.Service.EntityAnalysisModel
{
    using ModelPoco = Data.Poco.EntityAnalysisModel;

    internal static class EntityAnalysisModelMapper
    {
        [return: NotNullIfNotNull(nameof(entityAnalysisModel))]
        public static EntityAnalysisModelDto? ToDto(ModelPoco? entityAnalysisModel)
        {
            return entityAnalysisModel is null
                ? null
                : new EntityAnalysisModelDto
                {
                    Id = entityAnalysisModel.Id,
                    Name = entityAnalysisModel.Name,
                    Description = entityAnalysisModel.Description,
                    Guid = entityAnalysisModel.Guid,
                    Active = entityAnalysisModel.Active == 1,
                    Locked = entityAnalysisModel.Locked == 1,
                    EntryXPath = entityAnalysisModel.EntryXPath,
                    EntryName = entityAnalysisModel.EntryName,
                    ReferenceDateXPath = entityAnalysisModel.ReferenceDateXPath,
                    ReferenceDateName = entityAnalysisModel.ReferenceDateName,
                    EntryPayloadLocationTypeId = entityAnalysisModel.EntryPayloadLocationTypeId.GetValueOrDefault(1),
                    ApprovalRequirements = ApprovalRequirementsOf(entityAnalysisModel.ApprovalRequirements),
                    ReferenceDatePayloadLocationTypeId =
                        entityAnalysisModel.ReferenceDatePayloadLocationTypeId.GetValueOrDefault(),
                    CacheFetchLimit = entityAnalysisModel.CacheFetchLimit.GetValueOrDefault(),
                    CacheTtlInterval = entityAnalysisModel.CacheTtlInterval.GetValueOrDefault('h'),
                    CacheTtlIntervalValue = entityAnalysisModel.CacheTtlIntervalValue.GetValueOrDefault(),
                    MaxResponseElevation = entityAnalysisModel.MaxResponseElevation.GetValueOrDefault(),
                    MaxResponseElevationInterval =
                        entityAnalysisModel.MaxResponseElevationInterval.GetValueOrDefault('d'),
                    MaxResponseElevationValue = entityAnalysisModel.MaxResponseElevationValue.GetValueOrDefault(),
                    MaxResponseElevationThreshold =
                        entityAnalysisModel.MaxResponseElevationThreshold.GetValueOrDefault(),
                    EnableResponseElevationLimit = entityAnalysisModel.EnableResponseElevationLimit == 1,
                    MaxActivationWatcherInterval =
                        entityAnalysisModel.MaxActivationWatcherInterval.GetValueOrDefault('d'),
                    MaxActivationWatcherValue = entityAnalysisModel.MaxActivationWatcherValue.GetValueOrDefault(),
                    MaxActivationWatcherThreshold =
                        entityAnalysisModel.MaxActivationWatcherThreshold.GetValueOrDefault(),
                    ActivationWatcherSample = entityAnalysisModel.ActivationWatcherSample.GetValueOrDefault(),
                    EnableCache = entityAnalysisModel.EnableCache == 1,
                    EnableSanctionCache = entityAnalysisModel.EnableSanctionCache == 1,
                    EnableTtlCounter = entityAnalysisModel.EnableTtlCounter == 1,
                    EnableRdbmsArchive = entityAnalysisModel.EnableRdbmsArchive == 1,
                    EnableActivationWatcher = entityAnalysisModel.EnableActivationWatcher == 1,
                    EnableImplicitAsync = entityAnalysisModel.EnableImplicitAsync == 1,
                    ImplicitAsyncTimeoutMilliseconds =
                        entityAnalysisModel.ImplicitAsyncTimeoutMilliseconds.GetValueOrDefault(),
                    EnableTrace = entityAnalysisModel.EnableTrace == 1,
                    EnableLogs = entityAnalysisModel.EnableLogs == 1,
                    EnableLogsInfo = entityAnalysisModel.EnableLogsInfo == 1,
                    EnableLogsWarnThreshold = entityAnalysisModel.EnableLogsWarnThreshold == 1,
                    LogsWarnThresholdMilliseconds =
                        entityAnalysisModel.LogsWarnThresholdMilliseconds.GetValueOrDefault(),
                    EnableLogsInResponse = entityAnalysisModel.EnableLogsInResponse == 1,
                    EnableSampling = entityAnalysisModel.EnableSampling == 1,
                    SamplePercentage = entityAnalysisModel.SamplePercentage.GetValueOrDefault(),
                    CreatedUser = entityAnalysisModel.CreatedUser,
                    CreatedDate = ToOffset(entityAnalysisModel.CreatedDate),
                    UpdatedUser = entityAnalysisModel.UpdatedUser,
                    UpdatedDate = ToOffset(entityAnalysisModel.UpdatedDate),
                    Version = entityAnalysisModel.Version.GetValueOrDefault(),
                    DeletedUser = entityAnalysisModel.DeletedUser,
                    DeletedDate = ToOffset(entityAnalysisModel.DeletedDate)
                };
        }

        public static List<EntityAnalysisModelDto> ToDto(IEnumerable<ModelPoco>? source)
        {
            return [.. (source ?? []).Select(p => ToDto(p))];
        }

        public static ModelPoco ToPoco(EntityAnalysisModelDto dto)
        {
            return new ModelPoco
            {
                Version = dto.Version,
                Id = dto.Id,
                Name = dto.Name,
                Description = dto.Description,
                Active = (byte)(dto.Active ? 1 : 0),
                Locked = (byte)(dto.Locked ? 1 : 0),
                EntryXPath = dto.EntryXPath,
                EntryName = dto.EntryName,
                ReferenceDateXPath = dto.ReferenceDateXPath,
                ReferenceDateName = dto.ReferenceDateName,
                EntryPayloadLocationTypeId =
                    dto.EntryPayloadLocationTypeId == 0 ? (byte)1 : dto.EntryPayloadLocationTypeId,
                ApprovalRequirements = ApprovalRequirementsOf(dto.ApprovalRequirements),
                ReferenceDatePayloadLocationTypeId = dto.ReferenceDatePayloadLocationTypeId,
                CacheFetchLimit = dto.CacheFetchLimit,
                CacheTtlInterval = dto.CacheTtlInterval,
                CacheTtlIntervalValue = dto.CacheTtlIntervalValue,
                MaxResponseElevation = dto.MaxResponseElevation,
                MaxResponseElevationInterval =
                    dto.MaxResponseElevationInterval == '\0' ? null : dto.MaxResponseElevationInterval,
                MaxResponseElevationValue = dto.MaxResponseElevationValue,
                MaxResponseElevationThreshold = dto.MaxResponseElevationThreshold,
                EnableResponseElevationLimit = (byte)(dto.EnableResponseElevationLimit ? 1 : 0),
                MaxActivationWatcherInterval =
                    dto.MaxActivationWatcherInterval == '\0' ? null : dto.MaxActivationWatcherInterval,
                MaxActivationWatcherValue = dto.MaxActivationWatcherValue,
                MaxActivationWatcherThreshold = dto.MaxActivationWatcherThreshold,
                ActivationWatcherSample = dto.ActivationWatcherSample,
                EnableCache = (byte)(dto.EnableCache ? 1 : 0),
                EnableSanctionCache = (byte)(dto.EnableSanctionCache ? 1 : 0),
                EnableTtlCounter = (byte)(dto.EnableTtlCounter ? 1 : 0),
                EnableRdbmsArchive = (byte)(dto.EnableRdbmsArchive ? 1 : 0),
                EnableActivationWatcher = (byte)(dto.EnableActivationWatcher ? 1 : 0),
                EnableImplicitAsync = (byte)(dto.EnableImplicitAsync ? 1 : 0),
                ImplicitAsyncTimeoutMilliseconds = dto.ImplicitAsyncTimeoutMilliseconds,
                EnableTrace = (byte)(dto.EnableTrace ? 1 : 0),
                EnableLogs = (byte)(dto.EnableLogs ? 1 : 0),
                EnableLogsInfo = (byte)(dto.EnableLogsInfo ? 1 : 0),
                EnableLogsWarnThreshold = (byte)(dto.EnableLogsWarnThreshold ? 1 : 0),
                LogsWarnThresholdMilliseconds = dto.LogsWarnThresholdMilliseconds,
                EnableLogsInResponse = (byte)(dto.EnableLogsInResponse ? 1 : 0),
                EnableSampling = (byte)(dto.EnableSampling ? 1 : 0),
                SamplePercentage = dto.SamplePercentage
            };
        }

        private static List<EntityAnalysisModelApprovalRequirementDto> ApprovalRequirementsOf(string? stored)
        {
            return
            [
                .. ApprovalRequirements.Parse(stored)
                    .OrderBy(o => (int)o.Key)
                    .Select(s => new EntityAnalysisModelApprovalRequirementDto
                    {
                        EntityApprovalKindId = (int)s.Key,
                        RequiredApprovals = s.Value
                    })
            ];
        }

        private static string? ApprovalRequirementsOf(List<EntityAnalysisModelApprovalRequirementDto>? requirements)
        {
            return requirements is null
                ? null
                : ApprovalRequirements.Format(requirements
                    .GroupBy(g => (EntityApprovalKind)g.EntityApprovalKindId)
                    .ToDictionary(k => k.Key, v => v.Last().RequiredApprovals));
        }

        private static DateTimeOffset? ToOffset(DateTime? value)
        {
            return value.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                : null;
        }
    }
}