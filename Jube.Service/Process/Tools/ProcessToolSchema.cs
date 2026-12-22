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

using System.Text.Json;
using Jube.Service.Process.Tools.Models;

namespace Jube.Service.Process.Tools
{
    public static class ProcessToolSchema
    {
        public static List<ProcessToolParameterEntry> Parameters(JsonElement schema)
        {
            var result = new List<ProcessToolParameterEntry>();

            if (schema.ValueKind != JsonValueKind.Object
                || !schema.TryGetProperty("properties", out var properties)
                || properties.ValueKind != JsonValueKind.Object)
            {
                return result;
            }

            var required = new HashSet<string>(StringComparer.Ordinal);

            if (schema.TryGetProperty("required", out var requiredList) &&
                requiredList.ValueKind == JsonValueKind.Array)
            {
                foreach (var name in requiredList.EnumerateArray().Where(e => e.ValueKind == JsonValueKind.String))
                {
                    required.Add(name.GetString()!);
                }
            }

            foreach (var property in properties.EnumerateObject())
            {
                var description = property.Value.TryGetProperty("description", out var text)
                                  && text.ValueKind == JsonValueKind.String
                    ? text.GetString()!
                    : string.Empty;

                var values = property.Value.TryGetProperty("enum", out var enumValues)
                             && enumValues.ValueKind == JsonValueKind.Array
                    ? enumValues.EnumerateArray().Select(e => e.ToString()).ToList()
                    : [];

                result.Add(new ProcessToolParameterEntry(property.Name, description, TypeOf(property.Value),
                    required.Contains(property.Name), values));
            }

            return result;
        }

        public static string TypeOf(JsonElement property)
        {
            if (!property.TryGetProperty("type", out var type))
            {
                return "object";
            }

            if (type.ValueKind == JsonValueKind.String)
            {
                return type.GetString()!;
            }

            if (type.ValueKind != JsonValueKind.Array)
            {
                return "object";
            }

            var named = type.EnumerateArray()
                .Where(e => e.ValueKind == JsonValueKind.String && e.GetString() != "null")
                .Select(e => e.GetString()!).FirstOrDefault();

            return named ?? "object";
        }
    }
}