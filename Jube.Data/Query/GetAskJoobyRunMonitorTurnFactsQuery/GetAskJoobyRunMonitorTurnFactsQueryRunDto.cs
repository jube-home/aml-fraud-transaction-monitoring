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

using System;
using MessagePack;

namespace Jube.Data.Query.GetAskJoobyRunMonitorTurnFactsQuery
{
    [MessagePackObject]
    public sealed class GetAskJoobyRunMonitorTurnFactsQueryRunDto
    {
        [Key(0)]
        public int Id { get; set; }

        [Key(1)]
        public int? ParentRunId { get; set; }

        [Key(2)]
        public int RootRunId { get; set; }

        [Key(3)]
        public int? ConversationId { get; set; }

        [Key(4)]
        public int? TenantRegistryId { get; set; }

        [Key(5)]
        public string AgentType { get; set; }

        [Key(6)]
        public int? Depth { get; set; }

        [Key(7)]
        public byte? StatusId { get; set; }

        [Key(8)]
        public long? DurationMs { get; set; }

        [Key(9)]
        public DateTime? CreatedDate { get; set; }

        [Key(10)]
        public string CreatedUser { get; set; }

        [Key(11)]
        public byte? StopReasonId { get; set; }

        [Key(12)]
        public int? RoutingId { get; set; }

        [Key(13)]
        public string SettingsStamp { get; set; }

        [Key(14)]
        public string Task { get; set; }

        [Key(15)]
        public string Result { get; set; }

        [Key(16)]
        public DateTime? LastActivityDate { get; set; }

        [Key(17)]
        public DateTime? StopRequestedDate { get; set; }

        [Key(18)]
        public byte? PlanAlignmentId { get; set; }

        [Key(19)]
        public int? PlanStepNumber { get; set; }

        [Key(20)]
        public byte? PeakHealthLevelId { get; set; }

        [Key(21)]
        public byte? PeakHealthEffortId { get; set; }

        [Key(22)]
        public long? ProcessInstanceId { get; set; }

        [Key(23)]
        public string PromptAdditionsHash { get; set; }

        [Key(24)]
        public int? ResumeFromRunId { get; set; }
    }
}
