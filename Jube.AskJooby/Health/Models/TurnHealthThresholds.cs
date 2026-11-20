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

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.AskJooby.Health.Models
{
    public sealed record TurnHealthThresholds(
        bool Enabled = true,
        int WatchPercent = 60,
        int OffTrackPercent = 90,
        int HeavyRagSearches = 6,
        int HeavyToolCalls = 15,
        int HeavyDelegations = 4,
        int HeavyWastedCalls = 4,
        int HeavyCallsAfterEvidence = 6,
        int HeavyTokensPerEvidence = 40000,
        int HeavySpawnsOverPlan = 2,
        double ExtremeMultiplier = 2.0,
        int EvidenceSufficientItems = 8)
    {
        public static readonly TurnHealthThresholds Default = new();
    }
}
