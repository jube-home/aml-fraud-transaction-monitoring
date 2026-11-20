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

using Jube.AskJooby.Governance;
using Jube.AskJooby.Governance.Models;
using Jube.AskJooby.Health.Models;
using Jube.AskJooby.Observability;
using Jube.AskJooby.Observability.Interfaces;

namespace Jube.AskJooby.Validation
{
    public static class ReviserGovernance
    {
        public const int ToolCallsPerIteration = 4;

        public static (TurnGovernor Governor, ITurnActivityLedger Activity) Create(
            int wallClockSeconds, int maxIterations, ITokenBudget? budget, TimeProvider clock)
        {
            var activity = new TurnActivityLedger(budget);

            var options = new TurnGovernorOptions(
                RootWallClockSeconds: wallClockSeconds,
                RootIdleSeconds: wallClockSeconds,
                MaxModelCalls: maxIterations,
                MaxToolCalls: maxIterations * ToolCallsPerIteration,
                Health: new TurnHealthThresholds(Enabled: false));

            return (new TurnGovernor(options, activity, budget, clock), activity);
        }
    }
}
