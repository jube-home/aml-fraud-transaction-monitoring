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
    using System.Collections.Generic;
    using System.Linq;
    using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
    using Models;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;
    using QueryBuilder;
    using QueryBuilder.Models;

    public static class ExtractionConditionBuilder
    {
        private const string Missing = "__missing";

        public static BuilderFieldType FieldType(CaseField field)
        {
            return ExtractionValues.TypeOf(field) switch
            {
                ExtractionValueType.Number => field.DataTypeId == 2
                    ? BuilderFieldType.Integer
                    : BuilderFieldType.Double,
                ExtractionValueType.Date => BuilderFieldType.DateTime,
                ExtractionValueType.Boolean => BuilderFieldType.Boolean,
                _ => BuilderFieldType.String
            };
        }

        public static BuilderParseResult Parse(string when, IReadOnlyDictionary<string, CaseField> fields)
        {
            return BuilderProfile.Parse(when,
                fields.ToDictionary(f => f.Key, f => new BuilderField(f.Key, FieldType(f.Value)),
                    StringComparer.Ordinal),
                BuilderTarget.Extraction);
        }

        public static ExtractionConditionGroup Build(string when, IReadOnlyDictionary<string, CaseField> fields)
        {
            JObject root;

            try
            {
                using var reader = new JsonTextReader(new System.IO.StringReader(when ?? "{}"));
                reader.DateParseHandling = DateParseHandling.None;
                root = JObject.Load(reader);
            }
            catch (JsonException)
            {
                return null;
            }

            Replace(root, fields);

            var types = fields.ToDictionary(f => f.Key, f => new BuilderField(f.Key, FieldType(f.Value)),
                StringComparer.Ordinal);
            types[Missing] = new BuilderField(Missing, BuilderFieldType.String);

            var parsed = BuilderProfile.Parse(root.ToString(Formatting.None), types, BuilderTarget.Extraction);

            return parsed.Valid ? Convert(parsed.Group, fields) : null;
        }

        private static void Replace(JObject group, IReadOnlyDictionary<string, CaseField> fields)
        {
            if (group["rules"] is not JArray rules)
            {
                return;
            }

            foreach (var rule in rules.OfType<JObject>())
            {
                if (rule["rules"] is JArray)
                {
                    Replace(rule, fields);

                    continue;
                }

                var id = rule["id"]?.ToString() ?? rule["field"]?.ToString();

                if (id is null || fields.ContainsKey(id))
                {
                    continue;
                }

                var isNull = rule["operator"]?.ToString() == BuilderProfile.IsNull;

                rule.RemoveAll();
                rule["id"] = Missing;
                rule["operator"] = isNull ? BuilderProfile.IsNull : BuilderProfile.IsNotNull;
            }
        }

        private static ExtractionConditionGroup Convert(BuilderGroup group,
            IReadOnlyDictionary<string, CaseField> fields)
        {
            return new ExtractionConditionGroup(
                string.Equals(group.Condition, "OR", StringComparison.OrdinalIgnoreCase),
                group.Not,
                [.. group.Rules.OfType<BuilderGroup>().Select(nested => Convert(nested, fields))],
                [
                    .. group.Rules.OfType<BuilderRule>().Select(rule =>
                    {
                        var field = fields.GetValueOrDefault(rule.Id);
                        var type = field is null ? ExtractionValueType.Text : ExtractionValues.TypeOf(field);

                        return new ExtractionConditionRule(field, rule.Operator,
                        [
                            .. rule.Arguments
                                .SelectMany(a => a.Literals)
                                .Select(literal => ExtractionValues.Coerce(literal, type))
                        ]);
                    })
                ]);
        }
    }
}