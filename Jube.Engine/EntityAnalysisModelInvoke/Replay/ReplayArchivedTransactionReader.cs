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

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using Jube.Data.Reporting.Models;
using Jube.HttpAdaptationProtocol;
using Jube.Svirfd;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Newtonsoft.Json.Serialization;
using Svirfd;

namespace Jube.Engine.EntityAnalysisModelInvoke.Replay
{
    public static class ReplayArchivedTransactionReader
    {
        private static readonly JsonSerializer serializer = new()
        {
            ContractResolver = new DefaultContractResolver { NamingStrategy = new CamelCaseNamingStrategy() }
        };

        public static JObject Parse(string json)
        {
            using var reader = new JsonTextReader(new StringReader(json));
            reader.DateParseHandling = DateParseHandling.None;
            reader.FloatParseHandling = FloatParseHandling.Double;

            return JObject.Load(reader);
        }

        public static ReplayArchivedTransaction Read(ArchivedTransactionRow row, JObject document)
        {
            return new ReplayArchivedTransaction
            {
                EntityAnalysisModelInstanceEntryGuid = row.EntityAnalysisModelInstanceEntryGuid,
                ReferenceDate = row.ReferenceDate,
                CreatedDate = ReadDate(document["createdDate"]) ?? row.CreatedDate ?? DateTime.UtcNow,
                ResponseElevationCreatedDate = ReadDate(document.SelectToken("responseElevation.createdDate")),
                Tag = document["tag"] is JArray tags
                    ? [.. tags.Where(t => t.Type == JTokenType.String).Select(t => t.Value<string>())]
                    : [],
                TtlCounter = ReadCounters(document["ttlCounter"] as JObject),
                HttpAdaptation = ReadAdaptations(document["httpAdaptation"] as JObject),
                Svirfd = ReadSvirfd(document["svirfd"] as JObject),
                ArchivedDate = row.CreatedDate ?? ReadDate(document["createdDate"]),
                Abstraction = ReadCounters(document["abstraction"] as JObject),
                Activation = ReadActivations(document["activation"] as JObject),
                ShadowActivation = ReadActivations(document["shadowActivation"] as JObject),
                ResponseElevation = ReadElevation(row, document["responseElevation"] as JObject),
                PrevailingActivationRuleId = row.ActivationRuleId,
                PrevailingActivationRuleName = document["prevailingEntityAnalysisModelActivationRuleName"] is
                    { Type: JTokenType.String } name
                    ? name.Value<string>()
                    : null,
                ActivationRuleCount = row.ActivationRuleCount ??
                                      (document["entityAnalysisModelActivationRuleCount"] is
                                          {
                                              Type: JTokenType.Integer
                                          }
                                          count
                                          ? count.Value<int>()
                                          : 0)
            };
        }

        private static Dictionary<string, ReplayArchivedActivation> ReadActivations(JObject section)
        {
            var activations = new Dictionary<string, ReplayArchivedActivation>(StringComparer.Ordinal);

            if (section == null)
            {
                return activations;
            }

            foreach (var property in section.Properties())
            {
                if (property.Value is not JObject value)
                {
                    continue;
                }

                activations[property.Name] = new ReplayArchivedActivation(
                    value["visible"] is { Type: JTokenType.Boolean } visible && visible.Value<bool>(),
                    value["forced"] is { Type: JTokenType.Boolean } forced && forced.Value<bool>());
            }

            return activations;
        }

        private static ReplayArchivedElevation ReadElevation(ArchivedTransactionRow row, JObject section)
        {
            var value = row.ResponseElevation;

            if (!value.HasValue && section?["value"] is { } token &&
                ReplayFieldConverter.TryDouble(token, out var parsed))
            {
                value = parsed;
            }

            return new ReplayArchivedElevation(value ?? 0, ReadText(section, "content"), ReadText(section, "redirect"),
                ReadText(section, "foreColor"), ReadText(section, "backColor"));
        }

        private static string ReadText(JObject section, string name)
        {
            return section?[name] is { Type: JTokenType.String } token ? token.Value<string>() : null;
        }

        private static DateTime? ReadDate(JToken token)
        {
            return token is { Type: JTokenType.String } &&
                   DateTime.TryParse(token.Value<string>(), CultureInfo.InvariantCulture,
                       DateTimeStyles.RoundtripKind, out var date)
                ? date
                : null;
        }

        private static Dictionary<string, double> ReadCounters(JObject section)
        {
            var counters = new Dictionary<string, double>();

            if (section == null)
            {
                return counters;
            }

            foreach (var property in section.Properties())
            {
                if (ReplayFieldConverter.TryDouble(property.Value, out var value))
                {
                    counters[property.Name] = value;
                }
            }

            return counters;
        }

        private static Dictionary<string, Adaptation> ReadAdaptations(JObject section)
        {
            var adaptations = new Dictionary<string, Adaptation>();

            if (section == null)
            {
                return adaptations;
            }

            foreach (var property in section.Properties())
            {
                if (property.Value.Type != JTokenType.Object)
                {
                    continue;
                }

                var adaptation = property.Value.ToObject<Adaptation>(serializer);

                if (adaptation != null)
                {
                    adaptations[property.Name] = adaptation;
                }
            }

            return adaptations;
        }

        private static Dictionary<string, IpResponse> ReadSvirfd(JObject section)
        {
            var records = new Dictionary<string, IpResponse>();

            if (section == null)
            {
                return records;
            }

            foreach (var property in section.Properties())
            {
                var record = SvirfdJson.Deserialize(property.Value.ToString(Formatting.None));

                if (record != null)
                {
                    records[property.Name] = record;
                }
            }

            return records;
        }
    }
}