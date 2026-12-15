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

using System.Globalization;

namespace Jube.Service.Query.CaseTriage
{
    public sealed record ReplayThresholds(
        int MinimumScored,
        double MaximumUnusableRate,
        double MaximumMissedRiskRate,
        double MaximumOverEscalationRate,
        double MaximumInconclusiveRate,
        double MinimumAgreementRate)
    {
        public static readonly ReplayThresholds Default = new(30, 0.1, 0, 0.2, 0.25, 0.8);

        public static ReplayThresholds From(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            return new ReplayThresholds(
                int.TryParse(dynamicEnvironment.AppSettings("CaseTriageReplayMinimumScored"), NumberStyles.Integer,
                    CultureInfo.InvariantCulture, out var scored) && scored >= 0
                    ? scored
                    : Default.MinimumScored,
                Rate(dynamicEnvironment, "CaseTriageReplayMaximumUnusableRate", Default.MaximumUnusableRate),
                Rate(dynamicEnvironment, "CaseTriageReplayMaximumMissedRiskRate", Default.MaximumMissedRiskRate),
                Rate(dynamicEnvironment, "CaseTriageReplayMaximumOverEscalationRate",
                    Default.MaximumOverEscalationRate),
                Rate(dynamicEnvironment, "CaseTriageReplayMaximumInconclusiveRate", Default.MaximumInconclusiveRate),
                Rate(dynamicEnvironment, "CaseTriageReplayMinimumAgreementRate", Default.MinimumAgreementRate));
        }

        private static double Rate(DynamicEnvironment.DynamicEnvironment dynamicEnvironment, string key,
            double fallback)
        {
            return double.TryParse(dynamicEnvironment.AppSettings(key), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var parsed) && parsed is >= 0 and <= 1
                ? parsed
                : fallback;
        }
    }
}