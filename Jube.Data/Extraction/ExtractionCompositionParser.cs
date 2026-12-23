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
    using Dto.Options;
    using Models;
    using Newtonsoft.Json;
    using Newtonsoft.Json.Linq;

    public static class ExtractionCompositionParser
    {
        public const int MaximumParts = 8;
        public const int MaximumLength = 65536;
        public const int MaximumLabelLength = 256;
        public const int MaximumSeparatorLength = 16;
        public const string DefaultSeparator = ", ";

        private static readonly string[] rootKeys = ["inputs", "steps", "cases", "otherwise", "separator"];

        public static ExtractionCompositionParseResult Parse(CompositionKind kind, string json,
            IReadOnlyDictionary<string, CaseField> fields)
        {
            if (string.IsNullOrWhiteSpace(json))
            {
                return Fail(ExtractionCompositionFailure.Required);
            }

            var composition = Read(json);

            if (composition is null)
            {
                return Fail(ExtractionCompositionFailure.Invalid);
            }

            var error = Validate(kind, composition, fields);

            return error is null
                ? new ExtractionCompositionParseResult(composition, null)
                : new ExtractionCompositionParseResult(null, error);
        }

        public static ExtractionComposition Read(string json)
        {
            if (string.IsNullOrWhiteSpace(json) || json.Length > MaximumLength)
            {
                return null;
            }

            try
            {
                using var reader = new JsonTextReader(new System.IO.StringReader(json));
                reader.DateParseHandling = DateParseHandling.None;
                reader.MaxDepth = 24;
                var root = JObject.Load(reader);

                if (reader.Read() || root.Properties().Any(p => !rootKeys.Contains(p.Name)))
                {
                    return null;
                }

                var inputs = Objects(root["inputs"], "id");
                var steps = Objects(root["steps"], "operator", "value", "field");
                var cases = Objects(root["cases"], "when", "label");

                if (inputs is null || steps is null || cases is null
                    || !IsText(root["otherwise"]) || !IsText(root["separator"])
                    || inputs.Any(i => i["id"]?.Type != JTokenType.String)
                    || steps.Any(s => s["operator"]?.Type != JTokenType.String || !IsText(s["field"]))
                    || cases.Any(c => c["when"] is not JObject || !IsText(c["label"])))
                {
                    return null;
                }

                return new ExtractionComposition(
                    [.. inputs.Select(i => i["id"]!.Value<string>())],
                    [
                        .. steps.Select(s => new ExtractionStep(s["operator"]!.Value<string>(),
                            s["value"] is { Type: JTokenType.Null } ? null : s["value"], Text(s["field"])))
                    ],
                    [.. cases.Select(c => new ExtractionCase(c["when"]!.ToString(Formatting.None), Text(c["label"])))],
                    Text(root["otherwise"]),
                    Text(root["separator"]));
            }
            catch (JsonException)
            {
                return null;
            }
        }

        private static ExtractionCompositionError Validate(CompositionKind kind, ExtractionComposition composition,
            IReadOnlyDictionary<string, CaseField> fields)
        {
            var (minimum, maximum) = kind switch
            {
                CompositionKind.Calculate => (1, 1),
                CompositionKind.Cases => (0, 0),
                _ => (1, MaximumParts)
            };

            if (composition.Inputs.Count < minimum || composition.Inputs.Count > maximum)
            {
                return new ExtractionCompositionError(ExtractionCompositionFailure.Inputs, 0);
            }

            for (var i = 0; i < composition.Inputs.Count; i++)
            {
                if (!fields.ContainsKey(composition.Inputs[i]))
                {
                    return new ExtractionCompositionError(ExtractionCompositionFailure.FieldUnknown, i + 1);
                }
            }

            var steppable = kind is CompositionKind.FirstPresent or CompositionKind.Join or CompositionKind.Calculate;

            if (composition.Steps.Count > (steppable ? MaximumParts : 0)
                || (kind == CompositionKind.Calculate && composition.Steps.Count == 0))
            {
                return new ExtractionCompositionError(ExtractionCompositionFailure.Step, 0);
            }

            var type = Start(kind, composition, fields);

            for (var i = 0; i < composition.Steps.Count; i++)
            {
                var step = composition.Steps[i];

                if (!ExtractionSteps.All.TryGetValue(step.Operator, out var definition) || definition.Input != type)
                {
                    return new ExtractionCompositionError(ExtractionCompositionFailure.Step, i + 1);
                }

                if (step.Field is not null && definition.Operand == ExtractionOperandKind.Operand)
                {
                    if (!fields.TryGetValue(step.Field, out var operand))
                    {
                        return new ExtractionCompositionError(ExtractionCompositionFailure.FieldUnknown, i + 1);
                    }

                    if (step.Value is not null || ExtractionValues.TypeOf(operand) != definition.Input)
                    {
                        return new ExtractionCompositionError(ExtractionCompositionFailure.Step, i + 1);
                    }
                }
                else if (step.Field is not null || Literals(definition, step.Value) is null)
                {
                    return new ExtractionCompositionError(ExtractionCompositionFailure.Step, i + 1);
                }

                type = definition.Output;
            }

            if (kind == CompositionKind.Cases
                    ? composition.Cases.Count is 0 or > MaximumParts
                    : composition.Cases.Count > 0)
            {
                return new ExtractionCompositionError(ExtractionCompositionFailure.Case, 0);
            }

            for (var i = 0; i < composition.Cases.Count; i++)
            {
                var item = composition.Cases[i];

                if (string.IsNullOrEmpty(item.Label) || !IsPlain(item.Label, MaximumLabelLength))
                {
                    return new ExtractionCompositionError(ExtractionCompositionFailure.Text, i + 1);
                }

                if (!ExtractionConditionBuilder.Parse(item.When, fields).Valid)
                {
                    return new ExtractionCompositionError(ExtractionCompositionFailure.Case, i + 1);
                }
            }

            if (HasInvalidOtherwise(kind, composition) || HasInvalidSeparator(kind, composition))
            {
                return new ExtractionCompositionError(ExtractionCompositionFailure.Text, 0);
            }

            return null;
        }

        private static bool HasInvalidOtherwise(CompositionKind kind, ExtractionComposition composition)
        {
            return composition.Otherwise is not null && (kind != CompositionKind.Cases ||
                                                         !IsPlain(composition.Otherwise, MaximumLabelLength));
        }

        private static bool HasInvalidSeparator(CompositionKind kind, ExtractionComposition composition)
        {
            return composition.Separator is not null && (kind != CompositionKind.Join ||
                                                         !IsPlain(composition.Separator, MaximumSeparatorLength));
        }

        public static ExtractionValueType Start(CompositionKind kind, ExtractionComposition composition,
            IReadOnlyDictionary<string, CaseField> fields)
        {
            var types = composition.Inputs.Where(fields.ContainsKey)
                .Select(id => ExtractionValues.TypeOf(fields[id])).ToList();

            return kind switch
            {
                CompositionKind.Calculate => types.Count > 0 ? types[0] : ExtractionValueType.Number,
                CompositionKind.FirstPresent => types.Distinct().Count() == 1 ? types[0] : ExtractionValueType.Text,
                CompositionKind.Count => ExtractionValueType.Number,
                _ => ExtractionValueType.Text
            };
        }

        public static object[] Literals(ExtractionStepDefinition definition, JToken value)
        {
            switch (definition.Operand)
            {
                case ExtractionOperandKind.None:
                    return value is null ? [] : null;
                case ExtractionOperandKind.Operand:
                    var operand = value is null or JContainer ? null : ExtractionValues.Coerce(value, definition.Input);

                    return operand is null ? null : [operand];
                case ExtractionOperandKind.Digits:
                    var maximum = definition.Operator == "from_minor_units" ? 6 : 10;

                    return Whole(value, definition.Operator == "from_minor_units" ? 2 : 0, maximum);
                case ExtractionOperandKind.Length:
                    return value is null ? null : Whole(value, 0, 1000);
                case ExtractionOperandKind.Range:
                    if (value is not JArray { Count: 2 } range)
                    {
                        return null;
                    }

                    var low = ExtractionValues.Coerce(range[0], ExtractionValueType.Number);
                    var high = ExtractionValues.Coerce(range[1], ExtractionValueType.Number);

                    return low is decimal l && high is decimal h && l <= h ? [l, h] : null;
                case ExtractionOperandKind.Replacement:
                    if (value is not JArray { Count: 2 } pair || pair.Any(p => p.Type != JTokenType.String))
                    {
                        return null;
                    }

                    var find = pair[0].Value<string>();
                    var replacement = pair[1].Value<string>();

                    return find.Length > 0 && IsPlain(find, MaximumLabelLength) &&
                           IsPlain(replacement, MaximumLabelLength)
                        ? [find, replacement]
                        : null;
                default:
                    return null;
            }
        }

        private static object[] Whole(JToken value, int fallback, int maximum)
        {
            if (value is null)
            {
                return [(decimal)fallback];
            }

            return ExtractionValues.Coerce(value, ExtractionValueType.Number) is decimal whole
                   && whole == decimal.Truncate(whole) && whole >= 0 && whole <= maximum
                ? [decimal.Truncate(whole)]
                : null;
        }

        private static bool IsPlain(string text, int maximum)
        {
            return text.Length <= maximum && !text.Any(char.IsControl) && IsWellFormed(text);
        }

        private static bool IsWellFormed(string text)
        {
            for (var i = 0; i < text.Length; i++)
            {
                if (char.IsHighSurrogate(text[i]) && i + 1 < text.Length && char.IsLowSurrogate(text[i + 1]))
                {
                    i++;
                }
                else if (char.IsSurrogate(text[i]))
                {
                    return false;
                }
            }

            return true;
        }

        private static List<JObject> Objects(JToken token, params string[] keys)
        {
            if (token is null or { Type: JTokenType.Null })
            {
                return [];
            }

            if (token is not JArray array || array.Count > MaximumParts
                                          || array.Any(item => item is not JObject entry ||
                                                               entry.Properties().Any(p => !keys.Contains(p.Name))))
            {
                return null;
            }

            return [.. array.Cast<JObject>()];
        }

        private static bool IsText(JToken token)
        {
            return token is null || token.Type is JTokenType.String or JTokenType.Null;
        }

        private static string Text(JToken token)
        {
            return token?.Type == JTokenType.String ? token.Value<string>() : null;
        }

        private static ExtractionCompositionParseResult Fail(ExtractionCompositionFailure failure)
        {
            return new ExtractionCompositionParseResult(null, new ExtractionCompositionError(failure, 0));
        }
    }
}