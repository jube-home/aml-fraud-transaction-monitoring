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

namespace Jube.AskJooby.Drift.Models
{
    public sealed record DriftOptions(
        DriftMode Mode = DriftMode.Observe,
        int OffPlanSpawns = 1,
        int StallModelCalls = 8,
        int NoEvidenceCalls = 6,
        int SteerWindowCalls = 4,
        bool PlanExpected = true,
        int GraceModelCalls = 3,
        int PlanDueToolCalls = 2)
    {
        public static readonly DriftOptions Default = new();
    }
}
