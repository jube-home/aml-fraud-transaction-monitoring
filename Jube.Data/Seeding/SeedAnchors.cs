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

using System.IO;
using System.Linq;

namespace Jube.Data.Seeding
{
    public static class SeedAnchors
    {
        public const string ExampleModelGuid = "90c425fd-101a-420b-91d1-cb7a24a969cc";
        public const string ExampleModelName = "Detailed Account Financial Transactions";
        public const string ExampleWorkflowName = "Detailed Account Financial Transactions Cases";

        private static readonly string sql = ReadResource("Jube.Data.Seeding.SeedAnchors.sql");

        public static string Sql => sql;

        public static string Key(string seedName)
        {
            return $"jube-seed:Seed:{seedName}";
        }

        public static string Done(string seedName)
        {
            return $"SELECT pg_temp.seed_done('{Key(seedName)}');";
        }

        public static string Refresh(string table, params string[] columns)
        {
            var list = string.Join(", ", columns.Select(c => $"'{c}'"));

            return $"SELECT pg_temp.seed_refresh('{table}', ARRAY[{list}]);";
        }

        internal static string ReadResource(string name)
        {
            using var stream = typeof(SeedAnchors).Assembly.GetManifestResourceStream(name)
                               ?? throw new FileNotFoundException(name);
            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        }
    }
}
