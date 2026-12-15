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
using System.Linq;
using Jube.Schema.Fold.Models;

namespace Jube.Test.Schema.PocoSchema.Support
{
    public static class CanonicalOrder
    {
        public static SchemaDescription Of(SchemaDescription description)
        {
            return description with
            {
                Schemas = [.. description.Schemas.Order(StringComparer.Ordinal)],
                Extensions = [.. description.Extensions.Order(StringComparer.Ordinal)],
                Relations =
                [
                    .. description.Relations.OrderBy(r => r.Schema, StringComparer.Ordinal)
                        .ThenBy(r => r.Name, StringComparer.Ordinal).Select(r => r with
                        {
                            Constraints =
                            [.. r.Constraints.OrderBy(c => c.Kind).ThenBy(c => c.Name, StringComparer.Ordinal)],
                            Indexes = [.. r.Indexes.OrderBy(i => i.Name, StringComparer.Ordinal)],
                            StorageOptions = [.. r.StorageOptions.Order(StringComparer.Ordinal)]
                        })
                ]
            };
        }
    }
}