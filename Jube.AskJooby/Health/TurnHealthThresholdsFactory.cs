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

using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Settings;

namespace Jube.AskJooby.Health
{
    public static class TurnHealthThresholdsFactory
    {
        public static TurnHealthThresholds From(AskJoobySettingsSnapshot settings)
        {
            return new TurnHealthThresholds(
                settings.Flag("AskJoobyHealthEnabled"),
                settings.Int32("AskJoobyHealthWatchPercent"),
                settings.Int32("AskJoobyHealthOffTrackPercent"),
                settings.Int32("AskJoobyEffortHeavyRagSearches"),
                settings.Int32("AskJoobyEffortHeavyToolCalls"),
                settings.Int32("AskJoobyEffortHeavyDelegations"),
                settings.Int32("AskJoobyEffortHeavyWastedCalls"),
                settings.Int32("AskJoobyEffortHeavyCallsAfterEvidence"),
                settings.Int32("AskJoobyEffortHeavyTokensPerEvidence"),
                settings.Int32("AskJoobyEffortHeavySpawnsOverPlan"),
                settings.Real("AskJoobyEffortExtremeMultiplier"),
                settings.Int32("AskJoobyEvidenceSufficientItems"));
        }
    }
}
