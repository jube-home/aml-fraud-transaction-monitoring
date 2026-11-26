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

namespace Jube.Data.Seeding
{
    public static class ExampleModelDefinition
    {
        private static readonly string json = SeedAnchors.ReadResource("Jube.Data.Seeding.ExampleModelDefinition.json");

        private static readonly string sql =
            "CREATE OR REPLACE FUNCTION pg_temp.seed_definition() RETURNS jsonb LANGUAGE sql IMMUTABLE AS "
            + "$jubeseedfunction$ SELECT $jubeseeddefinition$" + json + "$jubeseeddefinition$::jsonb $jubeseedfunction$;\n"
            + SeedAnchors.ReadResource("Jube.Data.Seeding.ExampleModelDefinition.sql");

        public static string Json => json;

        public static string Sql => sql;
    }
}
