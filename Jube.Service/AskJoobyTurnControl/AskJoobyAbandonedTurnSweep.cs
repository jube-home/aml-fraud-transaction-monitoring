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

using Jube.BackgroundJobs.PlatformHold;
using Jube.AskJooby.Control;
using Jube.AskJooby.Governance.Models;
using Jube.Data.Context;
using Jube.Data.Repository;

namespace Jube.Service.AskJoobyTurnControl
{
    public static class AskJoobyAbandonedTurnSweep
    {
        public static Task<int> RunAsync(DbContext dbContext, CancellationToken token = default)
        {
            return new AskJoobyRunRepository(dbContext).AbandonStaleAsync(
                (int)PlatformHoldStale.Window(DateTime.UtcNow, TimeSpan.FromSeconds(TurnLiveness.StaleSeconds * 2))
                    .TotalSeconds,
                (byte)TurnStopReason.Abandoned, token);
        }
    }
}
