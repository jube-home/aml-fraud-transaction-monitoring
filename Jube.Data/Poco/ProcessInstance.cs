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
    public class ProcessInstance
    {
        [Column][PrimaryKey][Identity][Key(0)] public long Id { get; set; }
        [Column][NotNull][Key(1)] public Guid Guid { get; set; }
        [Column][NotNull][Key(2)] public int TenantRegistryId { get; set; }
        [Column][NotNull][Key(3)] public string DefinitionKey { get; set; }
        [Column][NotNull][Key(4)] public int DefinitionVersionId { get; set; }
        [Column][NotNull][Key(5)] public string BusinessKey { get; set; }
        [Column][NotNull][Key(6)] public string DedupKey { get; set; }
        [Column][Nullable][Key(7)] public string EngineInstanceId { get; set; }
        [Column][NotNull][Key(8)] public string StartedUser { get; set; }
        [Column][Nullable][Key(9)] public string RunAsUser { get; set; }
        [Column][Nullable][Key(10)] public int? HookId { get; set; }
        [Column][Nullable][Key(11)] public long? OutboxId { get; set; }
        [Column][NotNull][Key(12)] public DateTime CreatedDate { get; set; }
        [Column][NotNull][Key(13)] public short StateId { get; set; }
        [Column][Nullable][Key(14)] public DateTime? EndedDate { get; set; }
        [Column][Nullable][Key(15)] public string EndedUser { get; set; }
        [Column][Nullable][Key(16)] public string EndedNote { get; set; }
        [Column][Nullable][Key(17)] public string CurrentStepKey { get; set; }
        [Column][Nullable][Key(18)] public string CurrentStepName { get; set; }
        [Column][Nullable][Key(19)] public short? WaitingOnKindId { get; set; }
        [Column][Nullable][Key(20)] public string WaitingOnName { get; set; }
        [Column][Nullable][Key(21)] public DateTime? WaitingSince { get; set; }
        [Column][Nullable][Key(22)] public DateTime? DueDate { get; set; }
        [Column][NotNull][Key(23)] public bool Overdue { get; set; }
        [Column][NotNull][Key(24)] public bool HasIncident { get; set; }
        [Column][Nullable][Key(25)] public DateTime? LastChangeDate { get; set; }
        [Column][Nullable][Key(26)] public string Outcome { get; set; }
        [Column][Nullable][Key(27)] public DateTime? MirroredDate { get; set; }
        [Column][Nullable][Key(28)] public string StartedVia { get; set; }
    }
}
