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

using System.Text.RegularExpressions;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process
{
    public static class LlmPromptOutputs
    {
        public const int MaximumFields = 20;

        private static readonly Regex fieldName = new("^[A-Za-z][A-Za-z0-9_]{0,63}$",
            RegexOptions.CultureInvariant | RegexOptions.Compiled);

        public static IReadOnlyList<string>? Fields(string? list)
        {
            var names = (list ?? string.Empty)
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
                .Distinct(StringComparer.Ordinal).ToList();

            return names.Count <= MaximumFields && names.All(fieldName.IsMatch) ? names : null;
        }

        public static string VariableName(string field)
        {
            return "result_" + field;
        }

        public static object? FieldValue(JObject answer, string field)
        {
            return answer.GetValue(field, StringComparison.Ordinal) switch
            {
                null => null,
                JValue { Type: JTokenType.Null or JTokenType.Undefined } => null,
                JValue value => value.Value,
                var nested => nested.ToString(Formatting.None)
            };
        }
    }
}
