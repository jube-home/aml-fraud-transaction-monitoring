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

using System.Collections.Generic;
using Jube.Dto.AskJoobyConversation;

namespace Jube.Test.AskJooby.Scenario
{
    public sealed record TurnScenarioResult(
        IReadOnlyList<string> Kinds,
        IReadOnlyList<string> Steps,
        string Text,
        byte? StopReasonId,
        string? SettingsStamp,
        int? RootRunId = null,
        IReadOnlyList<string>? Replayed = null,
        IReadOnlyList<string>? PlanDetails = null,
        int? ConversationId = null,
        int? ResumeOffered = null,
        int? LatestRootRunId = null,
        IReadOnlyList<AskJoobyTurnHealthDto>? Health = null)
    {
        public string Describe()
        {
            return $"kinds=[{string.Join(",", Kinds)}] steps=[{string.Join(" || ", Steps)}] stop={StopReasonId}";
        }
    }
}
