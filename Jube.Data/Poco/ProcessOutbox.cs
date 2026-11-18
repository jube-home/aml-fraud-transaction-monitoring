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
    public class ProcessOutbox
    {
        [Column][PrimaryKey][Identity][Key(0)] public long Id { get; set; }
        [Column][NotNull][Key(1)] public int TenantRegistryId { get; set; }
        [Column][NotNull][Key(2)] public short EventKindId { get; set; }
        [Column][Nullable][Key(3)] public int? ScopeId { get; set; }
        [Column][NotNull][Key(4)] public string BusinessKey { get; set; }
        [Column][Nullable][Key(5)] public string VariablesJson { get; set; }
        [Column][Nullable][Key(6)] public string Actor { get; set; }
        [Column][Nullable][Key(7)] public string OriginProcessInstanceId { get; set; }
        [Column][NotNull][Key(8)] public Guid CorrelationId { get; set; }
        [Column][NotNull][Key(9)] public DateTime CreatedDate { get; set; }
        [Column][NotNull][Key(10)] public short StatusId { get; set; }
        [Column][NotNull][Key(11)] public int Attempts { get; set; }
        [Column][NotNull][Key(12)] public DateTime NextAttemptDate { get; set; }
        [Column][Nullable][Key(13)] public DateTime? LockedUntilDate { get; set; }
        [Column][Nullable][Key(14)] public string ReasonCode { get; set; }
        [Column][Nullable][Key(15)] public int? HooksMatched { get; set; }
        [Column][Nullable][Key(16)] public int? HooksFired { get; set; }
        [Column][Nullable][Key(17)] public DateTime? CompletedDate { get; set; }
    }
}
