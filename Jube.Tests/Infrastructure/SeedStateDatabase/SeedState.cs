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

using System.Linq;

namespace Jube.Test.Infrastructure.SeedStateDatabase
{
    public sealed record SeedState(string Name, short ExpectedTarget, bool Strict = false)
    {
        public static readonly SeedState[] All =
        [
            new("intact", 1),
            new("model-edited", 2),
            new("model-renamed", 2),
            new("model-logically-deleted", 1),
            new("model-physically-gone", 1),
            new("ids-shifted", 1),
            new("tenant-1-unusable", 1),
            new("seeded-by-hand", 1),
            new("already-seeded", 1, true)
        ];

        public static SeedState Named(string name)
        {
            return All.Single(s => s.Name == name);
        }
    }
}
