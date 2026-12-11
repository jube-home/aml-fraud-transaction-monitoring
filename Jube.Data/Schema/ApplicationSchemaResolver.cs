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
using Jube.Data.Query.GetApplicationSchemaStateQuery;
using Jube.Data.Schema.Exceptions;
using Jube.Data.Schema.Models;

namespace Jube.Data.Schema
{
    public static class ApplicationSchemaResolver
    {
        private const string UserEntry = "$user";

        public static ApplicationSchemaResolution Resolve(GetApplicationSchemaStateQueryDto state)
        {
            var found = state.VersionInfoSchemas.Distinct(StringComparer.Ordinal)
                .OrderBy(o => o, StringComparer.Ordinal).ToList();

            switch (found.Count)
            {
                case > 1:
                    throw new ApplicationSchemaStateException(
                        $"The VersionInfo table exists in more than one schema ({string.Join(", ", found)}). Jube does not start until the database holds the application in exactly one schema.");
                case 0:
                {
                    var first = state.ConfiguredPath.FirstOrDefault(f =>
                        !string.IsNullOrWhiteSpace(f) && !string.Equals(f, UserEntry, StringComparison.Ordinal));

                    return new ApplicationSchemaResolution(first ?? ApplicationSchema.Default, true);
                }
            }

            var schema = found[0];

            if (string.Equals(state.CurrentSchema, schema, StringComparison.Ordinal))
            {
                return new ApplicationSchemaResolution(schema, false);
            }

            var path = string.Equals(schema, ApplicationSchema.Default, StringComparison.Ordinal)
                ? schema
                : $"{schema},{ApplicationSchema.Default}";

            throw new ApplicationSchemaStateException(
                $"The application is in schema {schema} (it holds the VersionInfo table), but the current schema of the connection is {state.CurrentSchema ?? "empty"}. Set Search Path={path} in every Jube connection string, or set the search_path of the database role to {path}.");
        }

        public static void AssertAgrees(string settingName, ApplicationSchemaResolution resolution, string schema)
        {
            if (!string.Equals(resolution.Schema, schema, StringComparison.Ordinal))
            {
                throw new ApplicationSchemaStateException(
                    $"The {settingName} setting resolves to schema {resolution.Schema}, but ConnectionString resolves to schema {schema}. Set the same Search Path in every Jube connection string.");
            }
        }
    }
}
