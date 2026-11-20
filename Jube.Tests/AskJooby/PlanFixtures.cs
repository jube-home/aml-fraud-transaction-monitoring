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

using System.Collections.Generic;
using System.Linq;
using Jube.AskJooby.Observability.Interfaces;
using Jube.AskJooby.Planning.Models;

namespace Jube.Test.AskJooby
{
    public static class PlanFixtures
    {
        public static void WritePlan(ITurnActivityLedger turn, string? owner,
            params (string Step, string? Specialist, string? Stable)[] steps)
        {
            turn.PlanOf(owner).Apply(
                steps.Select((s, i) => new PlanStepState(i + 1, s.Step, s.Specialist, s.Stable, "It is observed",
                    PlanStepStatus.Pending)).ToList(), null, 2);
        }
    }
}
