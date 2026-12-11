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

using Jube.Dto.Options;
using Jube.Service.Query.FirstResponder.Models;

namespace Jube.Service.Query.FirstResponder
{
    public static class FirstResponderSourceChecks
    {
        public const double FreshnessThresholdSeconds = 180;
        public const double NeverSampledSeconds = 604800;

        public static string FreshnessKey(string source)
        {
            return source + ".SecondsSinceLastSample";
        }

        public static string FailedKey(string source)
        {
            return source + ".Failed";
        }

        public static bool IsFailedKey(string key)
        {
            return key.EndsWith(".Failed", StringComparison.Ordinal);
        }

        public static FirstResponderCheck Freshness(string source, FirstResponderFamily family, string what)
        {
            return new FirstResponderCheck(FreshnessKey(source), family, FirstResponderSeverity.Alert,
                FirstResponderComparison.Above, FreshnessThresholdSeconds, "seconds",
                $"{what} have stopped being sampled",
                $"The seconds between the last stored sample of {what} and the end of the window. Samples are written every minute, so a gap this long means the sampler has stopped or cannot write, and every check that reads them is blind.");
        }

        public static FirstResponderCheck Failed(string source, FirstResponderFamily family, string what)
        {
            return new FirstResponderCheck(FailedKey(source), family, FirstResponderSeverity.Alert,
                FirstResponderComparison.Above, 0, "count",
                $"The checks of {what} could not be read",
                $"1 when the checks of {what} failed or timed out while reading their data, so none of them was evaluated in this run.");
        }

        public static FirstResponderObservation? FreshnessObservation(string source, DateTime? lastSampleDate,
            FirstResponderWindow window, bool alwaysSampled)
        {
            if (lastSampleDate is null)
            {
                return alwaysSampled
                    ? new FirstResponderObservation(FreshnessKey(source), null, NeverSampledSeconds, 0)
                    : null;
            }

            return new FirstResponderObservation(FreshnessKey(source), null,
                Math.Max(0, (window.To - lastSampleDate.Value).TotalSeconds), 1);
        }
    }
}
