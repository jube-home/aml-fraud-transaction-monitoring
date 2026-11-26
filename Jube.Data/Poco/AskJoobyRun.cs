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

using System;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class AskJoobyRun
    {
        [Column]
        [PrimaryKey]
        [Identity]
        [Key(0)]
        public int Id { get; set; }

        [Column] [Nullable] [Key(1)] public int? AskJoobyConversationId { get; set; }
        [Column] [Nullable] [Key(2)] public int? ParentAskJoobyRunId { get; set; }
        [Column] [Nullable] [Key(3)] public int? TenantRegistryId { get; set; }
        [Column] [Nullable] [Key(4)] public string AgentType { get; set; }
        [Column] [Nullable] [Key(5)] public int? Depth { get; set; }
        [Column] [Nullable] [Key(6)] public string Task { get; set; }
        [Column] [Nullable] [Key(7)] public string Result { get; set; }
        [Column] [Nullable] [Key(8)] public byte? StatusId { get; set; }
        [Column] [Nullable] [Key(9)] public long? DurationMs { get; set; }
        [Column] [Nullable] [Key(10)] public DateTime? CreatedDate { get; set; }
        [Column] [Nullable] [Key(11)] public string CreatedUser { get; set; }
        [Column] [Nullable] [Key(12)] public int? AskJoobyRoutingId { get; set; }
        [Column] [Nullable] [Key(13)] public byte? StopReasonId { get; set; }
        [Column] [Nullable] [Key(14)] public string SettingsStamp { get; set; }
        [Column] [Nullable] [Key(15)] public DateTime? LastActivityDate { get; set; }
        [Column] [Nullable] [Key(16)] public DateTime? StopRequestedDate { get; set; }
        [Column] [Nullable] [Key(17)] public string StopRequestedUser { get; set; }
        [Column] [Nullable] [Key(18)] public int? HealthFlags { get; set; }
        [Column] [Nullable] [Key(19)] public byte? PlanAlignmentId { get; set; }
        [Column] [Nullable] [Key(20)] public int? PlanStepNumber { get; set; }
        [Column] [Nullable] [Key(21)] public string ResumePlanJson { get; set; }
        [Column] [Nullable] [Key(22)] public string ResumeDigest { get; set; }
        [Column] [Nullable] [Key(23)] public int? ResumeFromRunId { get; set; }
        [Column] [Nullable] [Key(24)] public byte? HealthLevelId { get; set; }
        [Column] [Nullable] [Key(25)] public byte? HealthEffortId { get; set; }
        [Column] [Nullable] [Key(26)] public byte? PeakHealthLevelId { get; set; }
        [Column] [Nullable] [Key(27)] public byte? PeakHealthEffortId { get; set; }
        [Column] [Nullable] [Key(28)] public long? ProcessInstanceId { get; set; }
        [Column] [Nullable] [Key(29)] public string PromptAdditionsHash { get; set; }
    }
}