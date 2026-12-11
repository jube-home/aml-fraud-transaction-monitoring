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

using Jube.Data.Poco;
using Newtonsoft.Json.Linq;

namespace Jube.Service.Query.PaymentHold
{
    internal static class PaymentHoldHooks
    {
        public static Dictionary<string, string?> PayloadOf(string json)
        {
            var values = new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);

            if (JObject.Parse(json)["payload"] is not JObject payload)
            {
                return values;
            }

            foreach (var property in payload.Properties())
            {
                values[$"Payload.{property.Name}"] = property.Value.Type == JTokenType.Null
                    ? null
                    : property.Value.ToString();
            }

            return values;
        }

        public static EntityAnalysisModelReleaseHook? Select(IReadOnlyList<EntityAnalysisModelReleaseHook> hooks,
            IReadOnlyDictionary<string, string?> payload)
        {
            var specific = hooks.FirstOrDefault(f => !string.IsNullOrWhiteSpace(f.SourceField) &&
                                                     payload.TryGetValue($"Payload.{f.SourceField}", out var value) &&
                                                     string.Equals(value, f.SourceValue,
                                                         StringComparison.OrdinalIgnoreCase));

            return specific ?? hooks.FirstOrDefault(f => string.IsNullOrWhiteSpace(f.SourceField));
        }
    }
}
