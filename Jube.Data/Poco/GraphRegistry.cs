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
using System.Collections.Generic;
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class GraphRegistry
    {
        [Column]
        [PrimaryKey]
        [Identity]
        [Key(0)]
        public int Id { get; set; }

        [Column][Nullable][Key(1)] public Guid Guid { get; set; }
        [Column][Nullable][Key(2)] public int? TenantRegistryId { get; set; }
        [Column][Nullable][Key(3)] public string Name { get; set; }
        [Column][Nullable][Key(4)] public byte? Active { get; set; }
        [Column][Nullable][Key(5)] public byte? Locked { get; set; }
        [Column][Nullable][Key(6)] public byte? ContextKindId { get; set; }
        [Column][Nullable][Key(7)] public byte? DefaultLayoutId { get; set; }
        [Column][Nullable][Key(8)] public byte? DefaultHops { get; set; }
        [Column][Nullable][Key(9)] public int? DefaultWindowDays { get; set; }
        [Column][Nullable][Key(10)] public int? RenderCap { get; set; }
        [Column][Nullable][Key(11)] public byte? HubPolicyId { get; set; }
        [Column][Nullable][Key(12)] public DateTime? CreatedDate { get; set; }
        [Column][Nullable][Key(13)] public string CreatedUser { get; set; }
        [Column][Nullable][Key(14)] public DateTime? UpdatedDate { get; set; }
        [Column][Nullable][Key(15)] public string UpdatedUser { get; set; }
        [Column][Nullable][Key(16)] public byte? Deleted { get; set; }
        [Column][Nullable][Key(17)] public DateTime? DeletedDate { get; set; }
        [Column][Nullable][Key(18)] public string DeletedUser { get; set; }
        [Column][Nullable][Key(19)] public int? Version { get; set; }
        [Column][Nullable][Key(20)] public int? InheritedId { get; set; }
        [Column][Nullable][Key(21)] public int? ImportId { get; set; }

        [Association(ThisKey = "TenantRegistryId", OtherKey = "Id", CanBeNull = true)]
        [Key(22)]
        public TenantRegistry TenantRegistry { get; set; }

        [Association(ThisKey = "Id", OtherKey = "GraphRegistryId", CanBeNull = true)]
        [Key(23)]
        public IEnumerable<GraphRegistryEdge> GraphRegistryEdge { get; set; }

        [Association(ThisKey = "Guid", OtherKey = "GraphRegistryGuid", CanBeNull = true)]
        [Key(24)]
        public IEnumerable<GraphRegistryRole> GraphRegistryRole { get; set; }
    }
}
