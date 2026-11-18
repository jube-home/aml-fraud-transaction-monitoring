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
using System.Text.RegularExpressions;
using Jube.Process.Abstractions.Models;
using log4net;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process
{
    public sealed record FormVariableMapping(string Variable, string Field);

    public static class ProcessFormVariables
    {
        public const string Property = "jube.formVariables";
        public const int MaximumVariables = 20;
        public const int MaximumFieldNameCharacters = 100;

        private static readonly Regex variableName = new("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.Compiled);

        public static IReadOnlyList<FormVariableMapping> Parse(string? declared)
        {
            var result = new List<FormVariableMapping>();

            if (string.IsNullOrWhiteSpace(declared))
            {
                return result;
            }

            foreach (var part in declared.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                var equals = part.IndexOf('=');

                if (equals <= 0)
                {
                    continue;
                }

                var variable = part[..equals].Trim();
                var field = part[(equals + 1)..].Trim();

                if (!variableName.IsMatch(variable)
                    || variable.StartsWith("jube", StringComparison.OrdinalIgnoreCase)
                    || field.Length is 0 or > MaximumFieldNameCharacters
                    || result.Any(r => r.Variable == variable))
                {
                    continue;
                }

                result.Add(new FormVariableMapping(variable, field));

                if (result.Count == MaximumVariables)
                {
                    break;
                }
            }

            return result;
        }

        public static Dictionary<string, ProcessVariable> Collect(
            IReadOnlyList<FormVariableMapping> mappings, IReadOnlyDictionary<string, object?>? payload, ILog log)
        {
            var result = new Dictionary<string, ProcessVariable>(StringComparer.Ordinal);

            foreach (var mapping in mappings)
            {
                if (payload is null || !payload.TryGetValue(mapping.Field, out var raw) || raw is null)
                {
                    log.Info($"ProcessTask.Complete: the form submission has no field '{mapping.Field}', so the " +
                             $"variable '{mapping.Variable}' was not set.");

                    continue;
                }

                var variable = Convert(raw);

                if (variable is not null)
                {
                    result[mapping.Variable] = variable;
                }
            }

            return result;
        }

        public static Dictionary<string, object?> CollectValues(
            IReadOnlyList<FormVariableMapping> mappings, IReadOnlyDictionary<string, object?>? payload, ILog log)
        {
            var result = new Dictionary<string, object?>(StringComparer.Ordinal);

            foreach (var (name, variable) in Collect(mappings, payload, log))
            {
                result[name] = variable.Type switch
                {
                    ProcessVariableType.Boolean => bool.Parse(variable.Raw!),
                    ProcessVariableType.Integer => long.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                    ProcessVariableType.Decimal => double.Parse(variable.Raw!, CultureInfo.InvariantCulture),
                    _ => variable.Raw
                };
            }

            return result;
        }

        private static ProcessVariable? Convert(object raw)
        {
            if (raw is JValue json)
            {
                if (json.Value is null)
                {
                    return null;
                }

                raw = json.Value;
            }

            switch (raw)
            {
                case bool flag:
                    return ProcessVariable.Boolean(flag);
                case sbyte or byte or short or ushort or int or uint or long:
                    return ProcessVariable.Integer(System.Convert.ToInt64(raw, CultureInfo.InvariantCulture));
                case float or double or decimal:
                    return ProcessVariable.Decimal(System.Convert.ToDouble(raw, CultureInfo.InvariantCulture));
                default:
                    var text = System.Convert.ToString(raw, CultureInfo.InvariantCulture) ?? string.Empty;

                    return ProcessVariable.Text(text.Length > ProcessVariable.MaxTextCharacters
                        ? text[..ProcessVariable.MaxTextCharacters]
                        : text);
            }
        }
    }
}
