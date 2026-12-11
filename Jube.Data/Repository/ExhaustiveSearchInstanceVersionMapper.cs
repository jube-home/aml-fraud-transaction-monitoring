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

    internal static class ExhaustiveSearchInstanceVersionMapper
    {
        public static ExhaustiveSearchInstanceVersion ToVersion(ExhaustiveSearchInstance source)
        {
            return new ExhaustiveSearchInstanceVersion
            {
                Id = source.Id,
                CreatedDate = source.CreatedDate,
                EntityAnalysisModelId = source.EntityAnalysisModelId,
                Active = source.Active,
                Locked = source.Locked,
                ReportTable = source.ReportTable,
                ResponsePayload = source.ResponsePayload,
                ModelsSinceBest = source.ModelsSinceBest,
                Guid = source.Guid,
                Name = source.Name,
                StatusId = source.StatusId,
                Models = source.Models,
                Score = source.Score,
                TopologyComplexity = source.TopologyComplexity,
                CompletedDate = source.CompletedDate,
                UpdatedDate = source.UpdatedDate,
                Object = source.Object,
                Deleted = source.Deleted,
                DeletedUser = source.DeletedUser,
                DeletedDate = source.DeletedDate,
                CreatedUser = source.CreatedUser,
                Version = source.Version,
                InheritedId = source.InheritedId,
                Anomaly = source.Anomaly,
                AnomalyProbability = source.AnomalyProbability,
                Filter = source.Filter,
                FilterSql = source.FilterSql,
                FilterJson = source.FilterJson,
                FilterTokens = source.FilterTokens,
                EntityAnalysisModel = source.EntityAnalysisModel,
                AnomalyAlgorithmId = source.AnomalyAlgorithmId,
                AnomalyParametersJson = source.AnomalyParametersJson,
                MonitoringThreshold = source.MonitoringThreshold,
                Description = source.Description,
                AnomalyReportJson = source.AnomalyReportJson,
                BaseRate = source.BaseRate,
                Bootstrap = source.Bootstrap,
                BootstrapMethod = source.BootstrapMethod,
                BootstrapRowsAdded = source.BootstrapRowsAdded,
                BootstrapTo = source.BootstrapTo,
                BootstrapWeightFactor = source.BootstrapWeightFactor,
                CalibrationMethodId = source.CalibrationMethodId,
                CategoricalOptionsJson = source.CategoricalOptionsJson,
                ChallengerModelBaseProbability = source.ChallengerModelBaseProbability,
                DataSourceId = source.DataSourceId,
                ExhaustiveInstanceCsvId = source.ExhaustiveInstanceCsvId,
                ExhaustiveInstanceJsonId = source.ExhaustiveInstanceJsonId
            };
        }

        public static ExhaustiveSearchInstance ToEntity(ExhaustiveSearchInstanceVersion version)
        {
            return new ExhaustiveSearchInstance
            {
                CreatedDate = version.CreatedDate,
                EntityAnalysisModelId = version.EntityAnalysisModelId,
                Active = version.Active,
                Locked = version.Locked,
                ReportTable = version.ReportTable,
                ResponsePayload = version.ResponsePayload,
                ModelsSinceBest = version.ModelsSinceBest,
                Guid = version.Guid,
                Name = version.Name,
                StatusId = version.StatusId,
                Models = version.Models,
                Score = version.Score,
                TopologyComplexity = version.TopologyComplexity,
                CompletedDate = version.CompletedDate,
                UpdatedDate = version.UpdatedDate,
                Object = version.Object,
                Deleted = version.Deleted,
                DeletedUser = version.DeletedUser,
                DeletedDate = version.DeletedDate,
                CreatedUser = version.CreatedUser,
                Version = version.Version,
                InheritedId = version.InheritedId,
                Anomaly = version.Anomaly,
                AnomalyProbability = version.AnomalyProbability,
                Filter = version.Filter,
                FilterSql = version.FilterSql,
                FilterJson = version.FilterJson,
                FilterTokens = version.FilterTokens,
                EntityAnalysisModel = version.EntityAnalysisModel,
                CategoricalOptionsJson = version.CategoricalOptionsJson,
                AnomalyAlgorithmId = version.AnomalyAlgorithmId,
                AnomalyParametersJson = version.AnomalyParametersJson,
                AnomalyReportJson = version.AnomalyReportJson,
                DataSourceId = version.DataSourceId,
                ExhaustiveInstanceCsvId = version.ExhaustiveInstanceCsvId,
                ExhaustiveInstanceJsonId = version.ExhaustiveInstanceJsonId,
                BaseRate = version.BaseRate,
                CalibrationMethodId = version.CalibrationMethodId,
                Bootstrap = version.Bootstrap,
                BootstrapRowsAdded = version.BootstrapRowsAdded,
                BootstrapMethod = version.BootstrapMethod,
                BootstrapTo = version.BootstrapTo,
                BootstrapWeightFactor = version.BootstrapWeightFactor,
                ChallengerModelBaseProbability = version.ChallengerModelBaseProbability,
                MonitoringThreshold = version.MonitoringThreshold,
                Description = version.Description
            };
        }
    }
}
