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
using Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Data.Query.Models;

namespace Jube.Service.Query.AskJoobyRunMonitor.Models
{
    public sealed record AskJoobyRunMonitorTurn(
        GetAskJoobyRunMonitorTurnFactsQueryRunDto Root,
        IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryRunDto> Runs,
        IReadOnlyList<AskJoobyRunMonitorTurnToolCallDto> ToolCalls,
        IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryModelCallDto> ModelCalls,
        IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryGuardRejectionDto> GuardRejections,
        AskJoobyRunPathResult Path,
        RunHealthReport Health,
        AskJoobyRunHealthFlag Flags,
        IReadOnlyList<GetAskJoobyRunMonitorTurnFactsQueryEventDto> Events,
        TurnHealthReport TurnHealth);
}
