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
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class ProcessDefinitionVersion
    {
        [Column][PrimaryKey][Identity][Key(0)] public int Id { get; set; }
        [Column][NotNull][Key(1)] public int ProcessDefinitionId { get; set; }
        [Column][NotNull][Key(2)] public int VersionNumber { get; set; }
        [Column][NotNull][Key(3)] public byte StatusId { get; set; }
        [Column][NotNull][Key(4)] public string Content { get; set; }
        [Column][NotNull][Key(5)] public string ContentHash { get; set; }
        [Column][NotNull][Key(6)] public int GuardVersion { get; set; }
        [Column][Nullable][Key(7)] public int? HistoryTimeToLiveDays { get; set; }
        [Column][Nullable][Key(8)] public string TopicsJson { get; set; }
        [Column][Nullable][Key(9)] public string CalledKeysJson { get; set; }
        [Column][Nullable][Key(10)] public string DecisionKeysJson { get; set; }
        [Column][Nullable][Key(11)] public string RunAsUser { get; set; }
        [Column][Nullable][Key(12)] public string RequiredPermissionsJson { get; set; }
        [Column][Nullable][Key(13)] public string SubmittedUser { get; set; }
        [Column][Nullable][Key(14)] public DateTime? SubmittedDate { get; set; }
        [Column][Nullable][Key(15)] public string DecidedUser { get; set; }
        [Column][Nullable][Key(16)] public DateTime? DecidedDate { get; set; }
        [Column][Nullable][Key(17)] public string DecisionReason { get; set; }
        [Column][Nullable][Key(18)] public string DeploymentId { get; set; }
        [Column][Nullable][Key(19)] public string EngineDefinitionId { get; set; }
        [Column][Nullable][Key(20)] public DateTime? DeployedDate { get; set; }
        [Column][Nullable][Key(21)] public DateTime? RetiredDate { get; set; }
        [Column][Nullable][Key(22)] public DateTime? CreatedDate { get; set; }
        [Column][Nullable][Key(23)] public string CreatedUser { get; set; }
        [Column][NotNull][Key(24)] public byte Deleted { get; set; }
        [Column][Nullable][Key(25)] public DateTime? DeletedDate { get; set; }
        [Column][Nullable][Key(26)] public string DeletedUser { get; set; }
        [Column][Nullable][Key(27)] public int? ImportId { get; set; }
    }
}
