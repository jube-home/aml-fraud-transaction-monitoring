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
using LinqToDB.Mapping;
using MessagePack;

namespace Jube.Data.Poco
{
    [Table]
    [MessagePackObject]
    public class GraphRegistryRole
    {
        [Column]
        [PrimaryKey]
        [Identity]
        [Key(0)]
        public int Id { get; set; }

        [Column][Nullable][Key(1)] public Guid GraphRegistryGuid { get; set; }
        [Column][Nullable][Key(2)] public Guid Guid { get; set; }
        [Column][Nullable][Key(3)] public Guid RoleRegistryGuid { get; set; }
        [Column][Nullable][Key(4)] public DateTime? CreatedDate { get; set; }
        [Column][Nullable][Key(5)] public string CreatedUser { get; set; }
        [Column][Nullable][Key(6)] public byte? Deleted { get; set; }
        [Column][Nullable][Key(7)] public DateTime? DeletedDate { get; set; }
        [Column][Nullable][Key(8)] public string DeletedUser { get; set; }
        [Column][Nullable][Key(9)] public int? Version { get; set; }
        [Column][Nullable][Key(10)] public int? ImportId { get; set; }

        [Association(ThisKey = "GraphRegistryGuid", OtherKey = "Guid", CanBeNull = true)]
        [Key(11)]
        public GraphRegistry GraphRegistry { get; set; }

        [Association(ThisKey = "RoleRegistryGuid", OtherKey = "Guid", CanBeNull = false)]
        [Key(12)]
        public RoleRegistry RoleRegistry { get; set; }
    }
}
