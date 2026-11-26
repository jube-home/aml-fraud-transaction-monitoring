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

using Jube.AskJooby.Control;
using Jube.AskJooby.Governance.Models;
using Jube.Data.Context;
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Data.Repository;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Query.AskJoobyRunMonitor;

namespace Jube.Service.AskJoobyTurnControl
{
    public static class AskJoobyTurnHealthWriter
    {
        public static async Task<int> WriteAsync(DbContext dbContext, int rootRunId, TurnStopReason? reason,
            CancellationToken token = default)
        {
            var facts = await new GetAskJoobyRunMonitorTurnFactsQuery(dbContext)
                .ExecuteAsync([rootRunId], false, token).ConfigureAwait(false);

            var root = facts.Runs.First(f => f.Id == rootRunId);

            var turn = AskJoobyRunMonitorTurnBuilder.Assemble(root, facts,
                DateTime.UtcNow.AddSeconds(-TurnLiveness.StaleSeconds));

            var flags = turn.Flags;

            if (reason is not null and not TurnStopReason.Completed and not TurnStopReason.UserStopped
                and not TurnStopReason.Cancelled and not TurnStopReason.Error)
            {
                flags |= AskJoobyRunHealthFlag.WrapUp;
            }

            await new AskJoobyRunRepository(dbContext).UpdateHealthFlagsAsync(rootRunId, (int)flags, token)
                .ConfigureAwait(false);

            return (int)flags;
        }
    }
}
