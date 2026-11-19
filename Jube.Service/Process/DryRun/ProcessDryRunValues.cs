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
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Process.DryRun
{
    public static class ProcessDryRunValues
    {
        public const int MaximumDisplayCharacters = 500;

        public static object? ParseText(string text)
        {
            var trimmed = text.Trim();

            if (bool.TryParse(trimmed, out var flag))
            {
                return flag;
            }

            if (long.TryParse(trimmed, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var whole))
            {
                return whole;
            }

            return double.TryParse(trimmed, NumberStyles.Float, CultureInfo.InvariantCulture, out var number)
                   && double.IsFinite(number)
                ? number
                : text;
        }

        public static object? FromJson(string json)
        {
            return FromToken(JToken.Parse(json));
        }

        public static object? FromToken(JToken token)
        {
            return token switch
            {
                JValue { Type: JTokenType.Null } => null,
                JValue value => value.Value,
                _ => token
            };
        }

        public static string Display(object? value)
        {
            var text = value switch
            {
                null => "null",
                bool flag => flag ? "true" : "false",
                string s => s,
                double d => d.ToString("R", CultureInfo.InvariantCulture),
                JToken token => token.ToString(Formatting.None),
                IFormattable formattable => formattable.ToString(null, CultureInfo.InvariantCulture),
                _ => value.ToString() ?? string.Empty
            };

            return text.Length <= MaximumDisplayCharacters ? text : text[..MaximumDisplayCharacters] + "...";
        }
    }
}
