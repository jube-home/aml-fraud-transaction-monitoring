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
    public class AskJoobyPromptAdditionVersion
    {
        [Column][PrimaryKey][Identity][Key(0)] public int Id { get; set; }
        [Column][Nullable][Key(1)] public int? AskJoobyPromptAdditionId { get; set; }
        [Column][NotNull][Key(2)] public Guid Guid { get; set; }
        [Column][NotNull][Key(3)] public int TenantRegistryId { get; set; }
        [Column][NotNull][Key(4)] public string Scope { get; set; }
        [Column][Nullable][Key(5)] public string Body { get; set; }
        [Column][Nullable][Key(6)] public string Description { get; set; }
        [Column][NotNull][Key(7)] public bool Active { get; set; }
        [Column][NotNull][Key(8)] public int Version { get; set; }
        [Column][NotNull][Key(9)] public short ActionId { get; set; }
        [Column][Nullable][Key(10)] public int? RevertedFromVersion { get; set; }
        [Column][Nullable][Key(11)] public string ChangeNote { get; set; }
        [Column][Nullable][Key(12)] public DateTime? CreatedDate { get; set; }
        [Column][Nullable][Key(13)] public string CreatedUser { get; set; }
        [Column][NotNull][Key(14)] public byte Deleted { get; set; }
        [Column][Nullable][Key(15)] public DateTime? DeletedDate { get; set; }
        [Column][Nullable][Key(16)] public string DeletedUser { get; set; }
    }
}
