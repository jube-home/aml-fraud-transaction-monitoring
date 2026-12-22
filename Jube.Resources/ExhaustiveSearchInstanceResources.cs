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

namespace Jube.Resources
{
    public sealed class ExhaustiveSearchInstanceResources
    {
        public const string PermissionDenied = nameof(PermissionDenied);
        public const string NotAuthenticated = nameof(NotAuthenticated);
        public const string EntityAnalysisModelIdInvalid = nameof(EntityAnalysisModelIdInvalid);
        public const string NameRequired = nameof(NameRequired);
        public const string NameMaxLength = nameof(NameMaxLength);
        public const string NameAlreadyExists = nameof(NameAlreadyExists);
        public const string AnomalyProbabilityRange = nameof(AnomalyProbabilityRange);
        public const string BaseRateRange = nameof(BaseRateRange);
        public const string BootstrapWeightFactorRange = nameof(BootstrapWeightFactorRange);
        public const string ChallengerModelBaseProbabilityRange = nameof(ChallengerModelBaseProbabilityRange);
        public const string AnomalyContaminationRange = nameof(AnomalyContaminationRange);
        public const string AnomalyAlgorithmInvalid = nameof(AnomalyAlgorithmInvalid);
        public const string AnomalyParametersInvalid = nameof(AnomalyParametersInvalid);
        public const string FilterJsonRequired = nameof(FilterJsonRequired);
        public const string FilterSqlRequired = nameof(FilterSqlRequired);
        public const string FilterTokensRequired = nameof(FilterTokensRequired);
        public const string FilterJsonInvalid = nameof(FilterJsonInvalid);
        public const string FilterJsonNotCompilable = nameof(FilterJsonNotCompilable);
        public const string CategoricalOptionsInvalid = nameof(CategoricalOptionsInvalid);
        public const string FilterSqlInvalid = nameof(FilterSqlInvalid);
        public const string FilterTokensInvalid = nameof(FilterTokensInvalid);
        public const string DataSourceInvalid = nameof(DataSourceInvalid);
        public const string CalibrationMethodInvalid = nameof(CalibrationMethodInvalid);
        public const string DatasetRequired = nameof(DatasetRequired);
        public const string DatasetAmbiguous = nameof(DatasetAmbiguous);
        public const string DatasetNotFound = nameof(DatasetNotFound);
        public const string DatasetNotPermitted = nameof(DatasetNotPermitted);
        public const string DatasetFilterRequired = nameof(DatasetFilterRequired);
        public const string DescriptionMaxLength = nameof(DescriptionMaxLength);
        public const string MonitoringThresholdInvalid = nameof(MonitoringThresholdInvalid);
    }
}