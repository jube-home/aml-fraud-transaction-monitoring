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
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Process.Fluxnova
{
    internal static partial class FluxnovaJson
    {
        private static readonly JsonSerializerSettings parseSettings = new()
        {
            DateParseHandling = DateParseHandling.None,
            FloatParseHandling = FloatParseHandling.Double
        };

        public static JToken? Parse(string text)
        {
            return JsonConvert.DeserializeObject<JToken>(text, parseSettings);
        }

        public static string? Text(JToken? token, string name)
        {
            var value = token?[name];

            return value is null || value.Type == JTokenType.Null ? null : value.Value<string>();
        }

        public static bool Flag(JToken? token, string name)
        {
            var value = token?[name];

            return value is not null && value.Type == JTokenType.Boolean && value.Value<bool>();
        }

        public static int Number(JToken? token, string name)
        {
            var value = token?[name];

            return value is null || value.Type == JTokenType.Null ? 0 : value.Value<int>();
        }

        public static long? Long(JToken? token, string name)
        {
            var value = token?[name];

            return value is null || value.Type == JTokenType.Null ? null : value.Value<long>();
        }

        public static DateTimeOffset? Date(JToken? token, string name)
        {
            var text = Text(token, name);

            if (string.IsNullOrWhiteSpace(text))
            {
                return null;
            }

            var normalised = OffsetWithoutColon().Replace(text, "$1:$2");

            return DateTimeOffset.TryParse(normalised, CultureInfo.InvariantCulture,
                DateTimeStyles.AssumeUniversal, out var parsed)
                ? parsed
                : null;
        }

        public static string Query(IEnumerable<KeyValuePair<string, string?>> parameters)
        {
            var pairs = parameters
                .Where(pair => !string.IsNullOrEmpty(pair.Value))
                .Select(pair => Uri.EscapeDataString(pair.Key) + "=" + Uri.EscapeDataString(pair.Value!))
                .ToList();

            return pairs.Count == 0 ? string.Empty : "?" + string.Join("&", pairs);
        }

        public static long Milliseconds(TimeSpan span)
        {
            return (long)span.TotalMilliseconds;
        }

        [GeneratedRegex(@"([+-]\d{2})(\d{2})$")]
        private static partial Regex OffsetWithoutColon();
    }
}