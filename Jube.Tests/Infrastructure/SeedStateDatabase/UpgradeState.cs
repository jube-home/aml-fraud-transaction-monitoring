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
    public sealed record UpgradeState(
        string Name,
        string Dump,
        string Fixture,
        short ExpectedTarget,
        bool Strict = false)
    {
        public const string Golden = "golden.sql.gz";
        public const string Client = "../UpgradeStates/client.sql.gz";

        public static readonly UpgradeState[] All =
        [
            new("fresh-master", Golden, "01-intact.sql", 1),
            new("client-example-untouched", Client, "01-intact.sql", 1),
            new("client-example-edited", Client, "02-model-edited.sql", 3),
            new("client-example-logically-deleted", Client, "04-model-logically-deleted.sql", 3),
            new("client-only-no-example", Client, "05-model-physically-gone.sql", 3),
            new("client-model-is-id-1", Client, "../UpgradeStates/client-model-is-id-1.sql", 1),
            new("example-in-tenant-2", Client, "../UpgradeStates/example-in-tenant-2.sql", 3),
            new("client-already-upgraded", Client, "08-already-seeded.sql", 1, true)
        ];

        public SeedState AsSeedState()
        {
            return new SeedState(Name, ExpectedTarget, Strict);
        }

        public static UpgradeState Named(string name)
        {
            return All.Single(s => s.Name == name);
        }
    }
}