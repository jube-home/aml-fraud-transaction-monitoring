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
using System.Text.Json;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process.Tools.Models;

namespace Jube.Service.Process.Tools
{
    public static class ProcessToolArguments
    {
        public static Dictionary<string, object?> Build(
            IReadOnlyList<ProcessToolParameterEntry> parameters, IReadOnlyDictionary<string, ProcessVariable> variables)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var parameter in parameters)
            {
                if (parameter.Name.StartsWith("jube", StringComparison.OrdinalIgnoreCase)
                    || !variables.TryGetValue(parameter.Name, out var variable))
                {
                    continue;
                }

                result[parameter.Name] = Convert(parameter, variable);
            }

            return result;
        }

        private static object? Convert(ProcessToolParameterEntry parameter, ProcessVariable variable)
        {
            try
            {
                return variable.Type switch
                {
                    ProcessVariableType.Null => null,
                    ProcessVariableType.Boolean => parameter.JsonType == "string"
                        ? variable.Raw
                        : bool.Parse(variable.Raw!),
                    ProcessVariableType.Integer => parameter.JsonType switch
                    {
                        "string" => variable.Raw,
                        "number" => double.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                        _ => long.Parse(variable.Raw!, CultureInfo.InvariantCulture)
                    },
                    ProcessVariableType.Decimal => parameter.JsonType == "string"
                        ? variable.Raw
                        : double.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                    ProcessVariableType.Json => parameter.JsonType == "string"
                        ? variable.Raw
                        : JsonDocument.Parse(variable.Raw!).RootElement.Clone(),
                    _ => FromText(parameter, variable.Raw ?? string.Empty)
                };
            }
            catch (Exception ex) when (ex is FormatException or JsonException or OverflowException)
            {
                throw new ArgumentException($"The value for '{parameter.Name}' is not a valid {parameter.JsonType}.");
            }
        }

        private static object? FromText(ProcessToolParameterEntry parameter, string text)
        {
            var trimmed = text.Trim();

            return parameter.JsonType switch
            {
                "integer" => long.Parse(trimmed, CultureInfo.InvariantCulture),
                "number" => double.Parse(trimmed, CultureInfo.InvariantCulture),
                "boolean" => bool.Parse(trimmed),
                "object" or "array" => JsonDocument.Parse(trimmed).RootElement.Clone(),
                _ => text
            };
        }
    }
}
