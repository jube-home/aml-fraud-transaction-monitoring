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
namespace Jube.Engine.CaseRisk
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using Dto.Options;
    using Models;
    using Newtonsoft.Json.Linq;

    public static class CaseScoreReader
    {
        public const string ResponseElevationName = "Response elevation";

        public static IReadOnlyList<CaseScore> Read(string caseJson)
        {
            var scores = new List<CaseScore>();

            if (string.IsNullOrWhiteSpace(caseJson))
            {
                return scores;
            }

            try
            {
                var root = JObject.Parse(caseJson);

                Add(scores, root, "exhaustiveAdaptation", ModelDriftSource.Exhaustive);
                Add(scores, root, "advancedAnalyticsAdaptation", ModelDriftSource.AdvancedAnalytics);
                Add(scores, root, "httpAdaptation", ModelDriftSource.HttpAdaptation);

                if (Number(Member(Member(root, "responseElevation") as JObject, "value")) is { } elevation)
                {
                    scores.Add(new CaseScore((short)ModelDriftSource.ResponseElevation, ResponseElevationName,
                        elevation));
                }
            }
            catch (Exception ex) when (ex is Newtonsoft.Json.JsonException or InvalidCastException)
            {
                return [];
            }

            return scores;
        }

        public static IReadOnlyList<string> ReadFiredRules(string caseJson)
        {
            if (string.IsNullOrWhiteSpace(caseJson))
            {
                return [];
            }

            try
            {
                return Member(JObject.Parse(caseJson), "activation") is JObject fired
                    ? fired.Properties().Select(p => p.Name).ToList()
                    : [];
            }
            catch (Exception ex) when (ex is Newtonsoft.Json.JsonException or InvalidCastException)
            {
                return [];
            }
        }

        private static void Add(List<CaseScore> scores, JObject root, string facet, ModelDriftSource source)
        {
            if (Member(root, facet) is not JObject values)
            {
                return;
            }

            foreach (var property in values.Properties())
            {
                var token = property.Value is JObject detail ? Member(detail, "value") : property.Value;

                if (Number(token) is { } value)
                {
                    scores.Add(new CaseScore((short)source, property.Name, value));
                }
            }
        }

        private static JToken Member(JObject parent, string name) =>
            parent?.Properties().FirstOrDefault(p => p.Name.Equals(name, StringComparison.OrdinalIgnoreCase))?.Value;

        private static double? Number(JToken token) => token?.Type is JTokenType.Integer or JTokenType.Float
            ? token.Value<double>()
            : null;
    }
}
