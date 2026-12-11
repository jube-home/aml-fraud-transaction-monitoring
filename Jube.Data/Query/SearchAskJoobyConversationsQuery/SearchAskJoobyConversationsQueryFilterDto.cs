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

using System;
using Jube.Data.Query.GetAskJoobyRunMonitorListQuery.Models;
using Jube.Data.Query.SearchAskJoobyConversationsQuery.Models;

// ReSharper disable ClassNeverInstantiated.Global
// ReSharper disable UnusedAutoPropertyAccessor.Global
// ReSharper disable NotAccessedPositionalProperty.Global
// ReSharper disable RedundantAttributeUsageProperty

namespace Jube.Data.Query.SearchAskJoobyConversationsQuery
{
    public sealed class SearchAskJoobyConversationsQueryFilterDto
    {
        public int? TenantRegistryId { get; set; }
        public int? ConversationId { get; set; }
        public string TextQuery { get; set; }
        public string User { get; set; }
        public bool Automated { get; set; }
        public byte? OriginId { get; set; }
        public DateTime? From { get; set; }
        public DateTime? To { get; set; }
        public AskJoobyConversationSearchState State { get; set; } = AskJoobyConversationSearchState.Active;
        public bool Flagged { get; set; }
        public bool GuardRejected { get; set; }
        public int? AfterId { get; set; }

        public bool WithTurns { get; set; }

        public DateTime LiveSince { get; set; }

        public AskJoobyRunMonitorState? TurnState { get; set; }

        public byte? StopReasonId { get; set; }

        public int? HealthFlag { get; set; }

        public string AgentType { get; set; }

        public byte? MinimumHealthLevelId { get; set; }

        public byte? MinimumHealthEffortId { get; set; }
        public int Take { get; set; }
    }
}