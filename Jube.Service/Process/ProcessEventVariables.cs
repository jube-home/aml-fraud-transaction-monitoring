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

using System.Globalization;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process
{
    public static class ProcessEventVariables
    {
        public static string Serialise(IReadOnlyDictionary<string, object?> variables)
        {
            return JsonConvert.SerializeObject(variables);
        }

        public static Dictionary<string, object?> Deserialise(string? json)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(json) || JToken.Parse(json) is not JObject root)
            {
                return result;
            }

            foreach (var property in root.Properties())
            {
                result[property.Name] = property.Value.Type switch
                {
                    JTokenType.Null or JTokenType.Undefined => null,
                    JTokenType.Integer => property.Value.Value<long>(),
                    JTokenType.Float => property.Value.Value<double>(),
                    JTokenType.Boolean => property.Value.Value<bool>(),
                    JTokenType.String => property.Value.Value<string>(),
                    _ => property.Value.ToString(Formatting.None)
                };
            }

            return result;
        }

        public static IReadOnlyDictionary<string, ProcessVariable> ToProcessVariables(
            IReadOnlyDictionary<string, object?> variables)
        {
            return variables.ToDictionary(
                pair => pair.Key,
                pair => ToProcessVariable(pair.Value),
                StringComparer.Ordinal);
        }

        public static ProcessVariable ToProcessVariable(object? value)
        {
            return value switch
            {
                null => ProcessVariable.Empty,
                bool flag => ProcessVariable.Boolean(flag),
                int or long or short or byte => ProcessVariable.Integer(Convert.ToInt64(value,
                    CultureInfo.InvariantCulture)),
                float or double or decimal => ProcessVariable.Decimal(Convert.ToDouble(value,
                    CultureInfo.InvariantCulture)),
                string { Length: <= ProcessVariable.MaxTextCharacters } text => ProcessVariable.Text(text),
                string text => ProcessVariable.Json(JsonConvert.SerializeObject(text)),
                _ => ProcessVariable.Json(JsonConvert.SerializeObject(value))
            };
        }

        public static Dictionary<string, object?> Map(
            string? mappingJson, ProcessEventKind kind, IReadOnlyDictionary<string, object?> available)
        {
            var allowed = ProcessEventCatalogue.Variables(kind);
            var exposed = available.Where(pair => allowed.Contains(pair.Key, StringComparer.Ordinal))
                .ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(mappingJson))
            {
                return exposed;
            }

            var mapped = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var (target, source) in ParseMapping(mappingJson))
            {
                if (exposed.TryGetValue(source, out var value))
                {
                    mapped[target] = value;
                }
            }

            return mapped;
        }

        public static IReadOnlyDictionary<string, string> ParseMapping(string? mappingJson)
        {
            var result = new Dictionary<string, string>(StringComparer.Ordinal);

            if (string.IsNullOrWhiteSpace(mappingJson) || JToken.Parse(mappingJson) is not JObject root)
            {
                return result;
            }

            foreach (var property in root.Properties())
            {
                if (property.Value.Type == JTokenType.String)
                {
                    result[property.Name] = property.Value.Value<string>()!;
                }
            }

            return result;
        }
    }
}