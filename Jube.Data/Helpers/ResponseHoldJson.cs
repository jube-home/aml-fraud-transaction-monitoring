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

using Jube.Dto.Hold;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;

namespace Jube.Data.Helpers
{
    public static class ResponseHoldJson
    {
        public const string Key = "hold";

        public static readonly string[] PreservedKeys = [Key, "responseElevationOutcomeId"];

        private static readonly JsonSerializer serializer = JsonSerializer.Create(new JsonSerializerSettings
        {
            ContractResolver = new CamelCasePropertyNamesContractResolver(),
            NullValueHandling = NullValueHandling.Ignore
        });

        public static ResponseHold Read(string json)
        {
            return string.IsNullOrWhiteSpace(json) ? null : Read(JObject.Parse(json));
        }

        public static ResponseHold Read(JObject json)
        {
            return json[Key] is JObject hold ? hold.ToObject<ResponseHold>(serializer) : null;
        }

        public static string Write(string json, ResponseHold hold)
        {
            var jObject = JObject.Parse(json);
            jObject[Key] = JObject.FromObject(hold, serializer);

            return jObject.ToString(Formatting.None);
        }

        public static string Preserve(string existingJson, string json)
        {
            if (string.IsNullOrWhiteSpace(existingJson))
            {
                return json;
            }

            var existing = JObject.Parse(existingJson);
            var jObject = JObject.Parse(json);
            var preserved = false;

            foreach (var key in PreservedKeys)
            {
                if (existing[key] is not { } token)
                {
                    continue;
                }

                jObject[key] = token.DeepClone();
                preserved = true;
            }

            return preserved ? jObject.ToString(Formatting.None) : json;
        }
    }
}