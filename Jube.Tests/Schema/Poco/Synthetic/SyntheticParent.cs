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

using System.Collections.Generic;
using LinqToDB.Mapping;

namespace Jube.Test.Schema.Poco.Synthetic
{
    [Table]
    public class SyntheticParent
    {
        [Column] [PrimaryKey] [Identity] public int Id { get; set; }
        [Column] [Nullable] public string? Name { get; set; }
        [Column] [NotNull] public string Required { get; set; } = string.Empty;
        [Column] public int Plain { get; set; }
        public string NotMapped { get; set; } = string.Empty;

        [Association(ThisKey = "Id", OtherKey = "ParentId", CanBeNull = true)]
        public IEnumerable<SyntheticChild> Children { get; set; } = [];
    }
}