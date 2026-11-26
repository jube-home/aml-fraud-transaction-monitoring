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
using Jube.Process.Abstractions.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Process.Fluxnova
{
    internal static class FluxnovaVariables
    {
        public static JObject ToWire(IReadOnlyDictionary<string, ProcessVariable>? variables)
        {
            var result = new JObject();

            if (variables is null)
            {
                return result;
            }

            foreach (var (name, variable) in variables)
            {
                result[name] = variable.Type switch
                {
                    ProcessVariableType.Text => Envelope(variable.Raw, "String"),
                    ProcessVariableType.Integer => Envelope(long.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                        "Long"),
                    ProcessVariableType.Decimal => Envelope(double.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                        "Double"),
                    ProcessVariableType.Boolean => Envelope(variable.Raw == "true", "Boolean"),
                    ProcessVariableType.Json => Envelope(variable.Raw, "Json"),
                    _ => Envelope(null, "Null")
                };
            }

            return result;
        }

        public static IReadOnlyDictionary<string, ProcessVariable> FromWire(JToken? variables)
        {
            var result = new Dictionary<string, ProcessVariable>(StringComparer.Ordinal);

            if (variables is not JObject properties)
            {
                return result;
            }

            foreach (var property in properties.Properties())
            {
                result[property.Name] = One(property.Value);
            }

            return result;
        }

        public static ProcessVariable One(JToken envelope)
        {
            var type = FluxnovaJson.Text(envelope, "type");
            var value = envelope["value"];

            if (value is null || value.Type == JTokenType.Null || type == "Null")
            {
                return ProcessVariable.Empty;
            }

            switch (type)
            {
                case "String":
                    return ProcessVariable.FromWire(ProcessVariableType.Text, value.Value<string>());
                case "Integer":
                case "Long":
                case "Short":
                    return ProcessVariable.FromWire(ProcessVariableType.Integer,
                        value.Value<long>().ToString(CultureInfo.InvariantCulture));
                case "Double":
                case "Float":
                    return ProcessVariable.FromWire(ProcessVariableType.Decimal,
                        value.Value<double>().ToString("R", CultureInfo.InvariantCulture));
                case "Boolean":
                    return ProcessVariable.FromWire(ProcessVariableType.Boolean,
                        value.Value<bool>() ? "true" : "false");
                case "Date":
                    return ProcessVariable.FromWire(ProcessVariableType.Text,
                        FluxnovaJson.Date(envelope, "value") is { } moment
                            ? moment.ToString("O", CultureInfo.InvariantCulture)
                            : value.Value<string>());
                case "Json":
                    return ProcessVariable.FromWire(ProcessVariableType.Json,
                        value.Type == JTokenType.String
                            ? value.Value<string>()
                            : value.ToString(Formatting.None));
                default:
                    return value.Type == JTokenType.String
                        ? ProcessVariable.FromWire(ProcessVariableType.Text, value.Value<string>())
                        : ProcessVariable.FromWire(ProcessVariableType.Json, value.ToString(Formatting.None));
            }
        }

        private static JObject Envelope(object? value, string type)
        {
            return new JObject { ["value"] = value is null ? JValue.CreateNull() : JToken.FromObject(value), ["type"] = type };
        }
    }
}
