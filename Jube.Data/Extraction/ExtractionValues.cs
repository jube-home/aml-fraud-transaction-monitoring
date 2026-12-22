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

namespace Jube.Data.Extraction
{
    using System;
    using System.Globalization;
    using System.Text.RegularExpressions;
    using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
    using Models;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    public static class ExtractionValues
    {
        public const int Scale = 10;
        public const decimal Limit = 1_000_000_000_000_000_000m;

        public const string NumberPattern = @"^\s*[+-]?([0-9]+(\.[0-9]*)?|\.[0-9]+)([eE][+-]?[0-9]{1,2})?\s*$";

        public const string DatePattern =
            @"^[12][0-9]{3}-(0[1-9]|1[0-2])-(0[1-9]|[12][0-9]|3[01])([T ]([01][0-9]|2[0-3]):[0-5][0-9](:[0-5][0-9](\.[0-9]{1,9})?)?)?(Z|[+-](0[0-9]|1[0-4])(:?[0-5][0-9])?)?$";

        private static readonly TimeSpan matchTimeout = TimeSpan.FromMilliseconds(250);

        private static readonly Regex number = new(NumberPattern, RegexOptions.CultureInvariant, matchTimeout);

        private static readonly Regex date = new(
            @"^(?<y>\d{4})-(?<m>\d\d)-(?<d>\d\d)([T ](?<h>\d\d):(?<n>\d\d)(:(?<s>\d\d)(\.(?<f>\d+))?)?)?" +
            @"(?<z>Z|(?<sign>[+-])(?<zh>\d\d)(:?(?<zm>\d\d))?)?$", RegexOptions.CultureInvariant, matchTimeout);

        private static readonly Regex strictDate = new(DatePattern, RegexOptions.CultureInvariant, matchTimeout);

        public static ExtractionValueType TypeOf(CaseField field)
        {
            return field.Extraction != CaseFieldExtraction.Value
                ? ExtractionValueType.Boolean
                : TypeOf(field.DataTypeId);
        }

        public static ExtractionValueType TypeOf(int dataTypeId)
        {
            return dataTypeId switch
            {
                2 or 3 or 6 or 7 => ExtractionValueType.Number,
                4 => ExtractionValueType.Date,
                5 => ExtractionValueType.Boolean,
                _ => ExtractionValueType.Text
            };
        }

        public static int DataTypeOf(ExtractionValueType type)
        {
            return type switch
            {
                ExtractionValueType.Number => 3,
                ExtractionValueType.Date => 4,
                ExtractionValueType.Boolean => 5,
                _ => 1
            };
        }

        public static object Read(JObject json, CaseField field)
        {
            JToken token;

            try
            {
                token = json is null ? null : Helpers.BoundedJsonPath.Select(json, field.SelectTokenPath);
            }
            catch (JsonException)
            {
                return null;
            }

            if (token is null || token.Type is JTokenType.Null or JTokenType.Undefined)
            {
                return null;
            }

            if (field.Extraction != CaseFieldExtraction.Value)
            {
                return true;
            }

            return Coerce(token, TypeOf(field));
        }

        public static object Coerce(JToken token, ExtractionValueType type)
        {
            if (token is null || token.Type is JTokenType.Null or JTokenType.Undefined)
            {
                return null;
            }

            var raw = Native(token);

            return type switch
            {
                ExtractionValueType.Number => raw switch
                {
                    decimal value => Bounded(value),
                    string text => ParseNumber(text),
                    _ => null
                },
                ExtractionValueType.Date => raw switch
                {
                    DateTime value => value,
                    string text => ParseDate(text),
                    _ => null
                },
                ExtractionValueType.Boolean => raw switch
                {
                    bool value => value,
                    decimal value => value != 0m,
                    string text => ParseBoolean(text),
                    _ => null
                },
                _ => raw is null ? null : Render(raw)
            };
        }

        public static string Render(object value)
        {
            return value switch
            {
                null => null,
                string text => text,
                bool flag => flag ? bool.TrueString : bool.FalseString,
                decimal number1 => (number1 / 1.000000000000000000000000000000000m).ToString(CultureInfo
                    .InvariantCulture),
                DateTime instant => instant.ToString("yyyy-MM-dd'T'HH:mm:ss.FFFFFF'Z'", CultureInfo.InvariantCulture),
                _ => Convert.ToString(value, CultureInfo.InvariantCulture)
            };
        }

        public static decimal? BoundedOrNull(decimal value)
        {
            return Math.Abs(value) < Limit ? Math.Round(value, Scale, MidpointRounding.AwayFromZero) : null;
        }

        private static decimal? Bounded(decimal value)
        {
            return BoundedOrNull(value);
        }

        private static object Native(JToken token)
        {
            return token.Type switch
            {
                JTokenType.Object or JTokenType.Array => true,
                JTokenType.Boolean => token.Value<bool>(),
                JTokenType.Integer or JTokenType.Float => decimal.TryParse(Convert.ToString(
                        ((JValue)token).Value is double real
                            ? real.ToString("R", CultureInfo.InvariantCulture)
                            : ((JValue)token).Value, CultureInfo.InvariantCulture), NumberStyles.Float,
                    CultureInfo.InvariantCulture, out var numeric)
                    ? numeric
                    : null,
                JTokenType.Date => ((JValue)token).Value switch
                {
                    DateTimeOffset offset => offset.UtcDateTime,
                    DateTime { Kind: DateTimeKind.Local } local => DateTime.SpecifyKind(local.ToUniversalTime(),
                        DateTimeKind.Utc),
                    DateTime instant => DateTime.SpecifyKind(instant, DateTimeKind.Utc),
                    _ => null
                },
                _ => token.Value<string>()
            };
        }

        private static decimal? ParseNumber(string text)
        {
            return number.IsMatch(text) && decimal.TryParse(text.Trim(), NumberStyles.Float,
                CultureInfo.InvariantCulture, out var value)
                ? Bounded(value)
                : null;
        }

        private static object ParseBoolean(string text)
        {
            return text.ToLowerInvariant() switch
            {
                "true" or "1" => true,
                "false" or "0" => false,
                _ => null
            };
        }

        public static object ParseDate(string text)
        {
            if (text is null || !strictDate.IsMatch(text))
            {
                return null;
            }

            var match = date.Match(text);
            var year = Part(match, "y");
            var month = Part(match, "m");
            var day = Part(match, "d");

            if (day > DateTime.DaysInMonth(year, month))
            {
                return null;
            }

            var value = new DateTime(year, month, day, Part(match, "h"), Part(match, "n"), Part(match, "s"),
                DateTimeKind.Utc);
            var fraction = match.Groups["f"].Value;

            if (fraction.Length > 0)
            {
                var microseconds = Math.Round(decimal.Parse("0." + fraction, CultureInfo.InvariantCulture) * 1_000_000m,
                    MidpointRounding.ToEven);
                value = value.AddTicks((long)microseconds * 10);
            }

            if (!match.Groups["sign"].Success)
            {
                return value;
            }

            var offset = new TimeSpan(Part(match, "zh"), Part(match, "zm"), 0);
            value = match.Groups["sign"].Value == "+" ? value - offset : value + offset;

            return value;
        }

        private static int Part(Match match, string name)
        {
            return match.Groups[name].Success
                ? int.Parse(match.Groups[name].Value, CultureInfo.InvariantCulture)
                : 0;
        }
    }
}