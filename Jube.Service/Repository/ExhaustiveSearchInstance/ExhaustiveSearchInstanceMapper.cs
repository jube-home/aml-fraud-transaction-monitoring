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
using Jube.Analytics.Anomaly;
using Jube.Data.Repository.Models;
using Jube.Dto.ExhaustiveSearchInstance;

namespace Jube.Service.Repository.ExhaustiveSearchInstance
{
    using ExhaustiveSearchInstancePoco = Data.Poco.ExhaustiveSearchInstance;

    internal static class ExhaustiveSearchInstanceMapper
    {
        [return: NotNullIfNotNull(nameof(exhaustiveSearchInstance))]
        public static ExhaustiveSearchInstanceDto? ToDto(ExhaustiveSearchInstancePoco? exhaustiveSearchInstance)
        {
            return exhaustiveSearchInstance is null
                ? null
                : new ExhaustiveSearchInstanceDto
                {
                    Id = exhaustiveSearchInstance.Id,
                    EntityAnalysisModelId = exhaustiveSearchInstance.EntityAnalysisModelId.GetValueOrDefault(),
                    Name = exhaustiveSearchInstance.Name,
                    MonitoringThreshold = exhaustiveSearchInstance.MonitoringThreshold,
                    Description = exhaustiveSearchInstance.Description,
                    Active = exhaustiveSearchInstance.Active == 1,
                    Locked = exhaustiveSearchInstance.Locked == 1,
                    Guid = exhaustiveSearchInstance.Guid,
                    StatusId = exhaustiveSearchInstance.StatusId.GetValueOrDefault(),
                    DataSourceId = exhaustiveSearchInstance.DataSourceId ?? 0,
                    ExhaustiveInstanceCsvId = exhaustiveSearchInstance.ExhaustiveInstanceCsvId,
                    ExhaustiveInstanceJsonId = exhaustiveSearchInstance.ExhaustiveInstanceJsonId,
                    BaseRate = exhaustiveSearchInstance.BaseRate,
                    Bootstrap = exhaustiveSearchInstance.Bootstrap is null or 1,
                    BootstrapTo = exhaustiveSearchInstance.BootstrapTo ?? 30000,
                    BootstrapWeightFactor = exhaustiveSearchInstance.BootstrapWeightFactor ?? 1,
                    ChallengerModelBaseProbability =
                        exhaustiveSearchInstance.ChallengerModelBaseProbability ?? 0.1,
                    CalibrationMethod = FormatCalibrationMethod(exhaustiveSearchInstance.CalibrationMethodId),
                    Anomaly = exhaustiveSearchInstance.Anomaly == 1,
                    AnomalyProbability = exhaustiveSearchInstance.AnomalyProbability,
                    AnomalyAlgorithmId = exhaustiveSearchInstance.AnomalyAlgorithmId,
                    AnomalyParametersJson = exhaustiveSearchInstance.AnomalyParametersJson,
                    AnomalyReportJson = exhaustiveSearchInstance.AnomalyReportJson,
                    AnomalySummary = AnomalyReport
                        .FromJson(exhaustiveSearchInstance.AnomalyReportJson)?.Summary(),
                    Filter = exhaustiveSearchInstance.Filter == 1,
                    FilterJson = exhaustiveSearchInstance.FilterJson,
                    FilterSql = exhaustiveSearchInstance.FilterSql,
                    FilterTokens = exhaustiveSearchInstance.FilterTokens,
                    CategoricalOptionsJson = exhaustiveSearchInstance.CategoricalOptionsJson,
                    Models = exhaustiveSearchInstance.Models.GetValueOrDefault(),
                    ModelsSinceBest = exhaustiveSearchInstance.ModelsSinceBest.GetValueOrDefault(),
                    Score = exhaustiveSearchInstance.Score.GetValueOrDefault(),
                    TopologyComplexity = exhaustiveSearchInstance.TopologyComplexity.GetValueOrDefault(),
                    CompletedDate = ToOffset(exhaustiveSearchInstance.CompletedDate),
                    ReportTable = exhaustiveSearchInstance.ReportTable == 1,
                    ResponsePayload = exhaustiveSearchInstance.ResponsePayload == 1,
                    CreatedUser = exhaustiveSearchInstance.CreatedUser,
                    CreatedDate = ToOffset(exhaustiveSearchInstance.CreatedDate),
                    UpdatedUser = null,
                    UpdatedDate = ToOffset(exhaustiveSearchInstance.UpdatedDate),
                    Version = exhaustiveSearchInstance.Version.GetValueOrDefault(),
                    DeletedUser = exhaustiveSearchInstance.DeletedUser,
                    DeletedDate = ToOffset(exhaustiveSearchInstance.DeletedDate)
                };
        }

        public static List<ExhaustiveSearchInstanceDto> ToDto(IEnumerable<ExhaustiveSearchInstancePoco>? source)
        {
            return [.. (source ?? []).Select(p => ToDto(p))];
        }

        public static ExhaustiveSearchInstancePoco ToPoco(ExhaustiveSearchInstanceDto dto)
        {
            return new ExhaustiveSearchInstancePoco
            {
                Version = dto.Version,
                Id = dto.Id,
                EntityAnalysisModelId = dto.EntityAnalysisModelId,
                Name = dto.Name,
                MonitoringThreshold = dto.MonitoringThreshold,
                Description = dto.Description,
                Active = (byte)(dto.Active ? 1 : 0),
                Locked = (byte)(dto.Locked ? 1 : 0),
                DataSourceId = (byte)(dto.DataSourceId ?? 0),
                ExhaustiveInstanceCsvId = dto.DataSourceId == 2 ? dto.ExhaustiveInstanceCsvId : null,
                ExhaustiveInstanceJsonId = dto.DataSourceId == 2 ? dto.ExhaustiveInstanceJsonId : null,
                BaseRate = dto.BaseRate,
                Bootstrap = (byte)(dto.Bootstrap ? 1 : 0),
                BootstrapTo = dto.BootstrapTo ?? 30000,
                BootstrapWeightFactor = dto.BootstrapWeightFactor ?? 1,
                ChallengerModelBaseProbability = dto.ChallengerModelBaseProbability ?? 0.1,
                CalibrationMethodId = ParseCalibrationMethod(dto.CalibrationMethod),
                Anomaly = (byte)(dto.Anomaly ? 1 : 0),
                AnomalyProbability = dto.AnomalyProbability,
                AnomalyAlgorithmId = dto.AnomalyAlgorithmId == 0 ? null : dto.AnomalyAlgorithmId,
                AnomalyParametersJson = string.IsNullOrWhiteSpace(dto.AnomalyParametersJson)
                    ? null
                    : dto.AnomalyParametersJson,
                Filter = (byte)(dto.Filter ? 1 : 0),
                FilterJson = dto.FilterJson,
                FilterSql = dto.FilterSql,
                FilterTokens = dto.FilterTokens,
                CategoricalOptionsJson = dto.CategoricalOptionsJson,
                ReportTable = (byte)(dto.ReportTable ? 1 : 0),
                ResponsePayload = (byte)(dto.ResponsePayload ? 1 : 0),
                StatusId = 0,
                Models = 0,
                ModelsSinceBest = 0,
                Score = 0,
                TopologyComplexity = 0
            };
        }

        private static DateTimeOffset? ToOffset(DateTime? value)
        {
            return value.HasValue
                ? new DateTimeOffset(DateTime.SpecifyKind(value.Value, DateTimeKind.Utc))
                : null;
        }

        private static string FormatCalibrationMethod(ExhaustiveCalibrationMethod? methodId)
        {
            return methodId.HasValue ? methodId.Value.ToString().ToLowerInvariant() : "automatic";
        }

        private static ExhaustiveCalibrationMethod? ParseCalibrationMethod(string? method)
        {
            return Enum.TryParse<ExhaustiveCalibrationMethod>(method, true, out var parsed)
                ? parsed
                : ExhaustiveCalibrationMethod.Automatic;
        }
    }
}