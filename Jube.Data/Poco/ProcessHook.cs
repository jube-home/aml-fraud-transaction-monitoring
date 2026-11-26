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
    public class ProcessHook
    {
        [Column][PrimaryKey][Identity][Key(0)] public int Id { get; set; }
        [Column][NotNull][Key(1)] public Guid Guid { get; set; }
        [Column][NotNull][Key(2)] public int TenantRegistryId { get; set; }
        [Column][NotNull][Key(3)] public string Name { get; set; }
        [Column][NotNull][Key(4)] public short EventKindId { get; set; }
        [Column][Nullable][Key(5)] public int? ScopeId { get; set; }
        [Column][NotNull][Key(6)] public short ModeId { get; set; }
        [Column][NotNull][Key(7)] public string DefinitionKey { get; set; }
        [Column][Nullable][Key(8)] public string MessageName { get; set; }
        [Column][Nullable][Key(9)] public string VariableMappingJson { get; set; }
        [Column][NotNull][Key(10)] public bool ReEntrant { get; set; }
        [Column][NotNull][Key(11)] public bool Enabled { get; set; }
        [Column][NotNull][Key(12)] public bool DedupePerBusinessKey { get; set; }
        [Column][NotNull][Key(13)] public int MaxStartsPerMinute { get; set; }
        [Column][NotNull][Key(14)] public int MaxConcurrentInstances { get; set; }
        [Column][Nullable][Key(15)] public DateTime? CreatedDate { get; set; }
        [Column][Nullable][Key(16)] public string CreatedUser { get; set; }
        [Column][Nullable][Key(17)] public DateTime? UpdatedDate { get; set; }
        [Column][Nullable][Key(18)] public string UpdatedUser { get; set; }
        [Column][Nullable][Key(19)] public int? BindingId { get; set; }
        [Column][NotNull][Key(20)] public short CompletionPolicyId { get; set; }
        [Column][NotNull][Key(21)] public byte Deleted { get; set; }
        [Column][Nullable][Key(22)] public DateTime? DeletedDate { get; set; }
        [Column][Nullable][Key(23)] public string DeletedUser { get; set; }
        [Column][Nullable][Key(24)] public int? ImportId { get; set; }
        [Column][Nullable][Key(25)] public string Description { get; set; }
    }
}
