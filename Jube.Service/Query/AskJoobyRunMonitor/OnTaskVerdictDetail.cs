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

using System.Text.Json;

namespace Jube.Service.Query.AskJoobyRunMonitor
{
    public static class OnTaskVerdictDetail
    {
        public static bool IsOffAsk(string? detailJson)
        {
            return Addresses(detailJson) is "Partial" or "No";
        }

        public static string? Addresses(string? detailJson)
        {
            if (string.IsNullOrWhiteSpace(detailJson))
            {
                return null;
            }

            try
            {
                using var document = JsonDocument.Parse(detailJson);

                return document.RootElement.TryGetProperty("addresses", out var value)
                       && value.ValueKind == JsonValueKind.String
                       && value.GetString() is "Yes" or "Partial" or "No"
                    ? value.GetString()
                    : null;
            }
            catch (JsonException)
            {
                return null;
            }
        }
    }
}
