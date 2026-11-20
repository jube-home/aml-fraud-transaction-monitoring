/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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

using Jube.AskJooby.Drift.Models;
using Jube.AskJooby.Health.Models;

namespace Jube.AskJooby.Governance.Models
{
    public sealed record TurnGovernorOptions(
        int RootWallClockSeconds = 600,
        int RootIdleSeconds = 180,
        int MaxModelCalls = 150,
        int MaxToolCalls = 120,
        int MaxAgentsSpawned = 24,
        int MaxHandBacks = 6,
        double SoftFraction = 0.7,
        int LoopRepeatThreshold = 3,
        bool SteerBeforeFirstSpawnWhenRetrieved = true,
        DriftOptions? Drift = null,
        TurnHealthThresholds? Health = null,
        int MaxRagSearches = 16,
        int MaxSpawnDepth = 4)
    {
        public static readonly TurnGovernorOptions Default = new();
    }
}
