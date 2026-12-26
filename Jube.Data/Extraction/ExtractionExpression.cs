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
    using Newtonsoft.Json.Linq;

    public sealed class ExtractionExpression
    {
        public const string JsonColumn = "\"Json\"";

        private readonly List<ExtractionConditionGroup> conditions = [];
        private readonly ExtractionComposition composition;
        private readonly IReadOnlyDictionary<string, CaseField> fields;
        private readonly CaseField single;
        private readonly ExtractionValueType start;

        private ExtractionExpression(CaseField single)
        {
            this.single = single;
            start = ExtractionValues.TypeOf(single);
            ValueType = start;
            DataTypeId = single.DataTypeId;
            Parts = [single];
        }

        private ExtractionExpression(CompositionKind kind, ExtractionComposition composition,
            IReadOnlyDictionary<string, CaseField> fields)
        {
            Kind = kind;
            this.composition = composition;
            this.fields = fields;
            var parts = new List<CaseField>();

            if (composition is null)
            {
                start = ExtractionValueType.Text;
                ValueType = start;
                DataTypeId = 1;
                Parts = parts;

                return;
            }

            start = ExtractionCompositionParser.Start(kind, composition, fields);
            ValueType = start;
            int? dataTypeId = null;

            if (kind is CompositionKind.Calculate or CompositionKind.FirstPresent && composition.Inputs.Count > 0
                && composition.Inputs.All(id => fields.TryGetValue(id, out var inputField) && inputField.DataTypeId == 2))
            {
                dataTypeId = 2;
            }

            foreach (var step in composition.Steps)
            {
                if (!ExtractionSteps.All.TryGetValue(step.Operator, out var definition))
                {
                    continue;
                }

                ValueType = definition.Output;
                dataTypeId = definition.DataTypeId;
            }

            DataTypeId = kind == CompositionKind.Count
                ? 2
                : dataTypeId ?? ExtractionValues.DataTypeOf(ValueType);

            parts.AddRange(composition.Inputs.Concat(composition.Steps.Select(s => s.Field).Where(f => f is not null))
                .Where(fields.ContainsKey).Select(id => fields[id]));

            foreach (var item in composition.Cases)
            {
                var condition = ExtractionConditionBuilder.Build(item.When, fields);
                conditions.Add(condition);

                if (condition is not null)
                {
                    Collect(condition, parts);
                }
            }

            Parts = [.. parts.Distinct()];
        }

        public CompositionKind Kind { get; } = CompositionKind.Single;

        public ExtractionValueType ValueType { get; }

        public int DataTypeId { get; }

        public IReadOnlyList<CaseField> Parts { get; }

        public static ExtractionExpression ForField(CaseField field)
        {
            ArgumentNullException.ThrowIfNull(field);

            return new ExtractionExpression(field);
        }

        public static ExtractionExpression Compose(CompositionKind kind, string json,
            IReadOnlyDictionary<string, CaseField> fields)
        {
            ArgumentNullException.ThrowIfNull(fields);

            return new ExtractionExpression(kind, ExtractionCompositionParser.Read(json), fields);
        }

        public static IReadOnlyDictionary<string, CaseField> ById(IEnumerable<CaseField> catalogue)
        {
            return catalogue.GroupBy(f => f.Id, StringComparer.Ordinal)
                .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);
        }

        public JToken Evaluate(JObject json)
        {
            if (single is not null)
            {
                return Helpers.BoundedJsonPath.Select(json, single.SelectTokenPath);
            }

            return Value(json) switch
            {
                null => null,
                decimal number when number == decimal.Truncate(number) => new JValue((long)number),
                decimal number => new JValue((double)number),
                DateTime instant => new JValue(instant),
                bool flag => new JValue(flag),
                var other => new JValue((string)other)
            };
        }

        public object Value(JObject json)
        {
            if (single is not null)
            {
                return ExtractionValues.Read(json, single);
            }

            if (composition is null)
            {
                return null;
            }

            switch (Kind)
            {
                case CompositionKind.FirstPresent:
                    return Steps(json, composition.Inputs.Select(id => Input(json, id, start))
                        .FirstOrDefault(v => v is not null));
                case CompositionKind.Calculate:
                    return composition.Inputs.Count == 0
                        ? null
                        : Steps(json, Input(json, composition.Inputs[0], start));
                case CompositionKind.Join:
                    var parts = composition.Inputs.Select(id => Input(json, id, ExtractionValueType.Text))
                        .Where(v => v is not null).Cast<string>().ToList();

                    return Steps(json, parts.Count == 0
                        ? null
                        : string.Join(composition.Separator ?? ExtractionCompositionParser.DefaultSeparator, parts));
                case CompositionKind.Cases:
                    for (var i = 0; i < composition.Cases.Count; i++)
                    {
                        if (conditions[i] is not null && ExtractionCondition.Evaluate(conditions[i], json))
                        {
                            return composition.Cases[i].Label;
                        }
                    }

                    return string.IsNullOrEmpty(composition.Otherwise) ? null : composition.Otherwise;
                case CompositionKind.Count:
                    return (decimal)composition.Inputs.Count(id =>
                        fields.TryGetValue(id, out var field)
                        && ExtractionValues.Read(json, field) is not (null or false));
                case CompositionKind.List:
                    var items = composition.Inputs.Select(id => Item(json, id)).Where(v => v is not null).ToList();

                    return items.Count == 0 ? null : string.Join(ExtractionCompositionParser.DefaultSeparator, items);
                case CompositionKind.Single:
                default:
                    return null;
            }
        }

        public string Sql(Func<object, string> bind, string json = JsonColumn)
        {
            ArgumentNullException.ThrowIfNull(bind);

            if (single is not null)
            {
                return ExtractionSql.Field(single, bind, json);
            }

            if (composition is null)
            {
                return ExtractionSql.Null(ValueType);
            }

            switch (Kind)
            {
                case CompositionKind.FirstPresent:
                {
                    var candidates = composition.Inputs.Select(id => InputSql(id, start, bind, json)).ToList();

                    return StepsSql(candidates.Count == 0
                        ? ExtractionSql.Null(start)
                        : $"coalesce({string.Join(", ", candidates)})", bind, json);
                }
                case CompositionKind.Calculate:
                    return StepsSql(composition.Inputs.Count == 0
                        ? ExtractionSql.Null(start)
                        : InputSql(composition.Inputs[0], start, bind, json), bind, json);
                case CompositionKind.Join:
                {
                    var parts = composition.Inputs.Select(id => InputSql(id, ExtractionValueType.Text, bind, json));
                    var separator = composition.Separator ?? ExtractionCompositionParser.DefaultSeparator;

                    return StepsSql(JoinSql(parts, separator, bind), bind, json);
                }
                case CompositionKind.Cases:
                {
                    var otherwise = string.IsNullOrEmpty(composition.Otherwise)
                        ? ExtractionSql.Null(ExtractionValueType.Text)
                        : ExtractionSql.Literal(composition.Otherwise, bind);
                    var branches = composition.Cases.Select((item, i) => conditions[i] is null
                        ? null
                        : $" when {ExtractionCondition.Sql(conditions[i], bind, json)} " +
                          $"then {ExtractionSql.Literal(item.Label, bind)}").Where(b => b is not null).ToList();

                    return branches.Count == 0 ? otherwise : $"(case{string.Concat(branches)} else {otherwise} end)";
                }
                case CompositionKind.Count:
                {
                    var terms = composition.Inputs.Select(id => !fields.TryGetValue(id, out var field)
                        ? "0"
                        : ExtractionValues.TypeOf(field) == ExtractionValueType.Boolean
                            ? $"(case when {ExtractionSql.Field(field, bind, json)} then 1 else 0 end)"
                            : $"(case when {ExtractionSql.Field(field, bind, json)} is not null then 1 else 0 end)");

                    return $"({string.Join(" + ", terms.DefaultIfEmpty("0"))})::numeric";
                }
                case CompositionKind.List:
                    return JoinSql(composition.Inputs.Select(id => ItemSql(id, bind, json)),
                        ExtractionCompositionParser.DefaultSeparator, bind);
                case CompositionKind.Single:
                default:
                    return ExtractionSql.Null(ValueType);
            }
        }

        private static string JoinSql(IEnumerable<string> parts, string separator, Func<object, string> bind)
        {
            var array = $"array_remove(array[{string.Join(", ", parts)}]::text[], null)";

            return $"(select case when cardinality(j.a) > 0 then array_to_string(j.a, {bind(separator)}::text) end " +
                   $"from (select {array} as a) j)";
        }

        private object Input(JObject json, string id, ExtractionValueType type)
        {
            if (!fields.TryGetValue(id, out var field))
            {
                return null;
            }

            var value = ExtractionValues.Read(json, field);

            if (value is null || ExtractionValues.TypeOf(field) == type)
            {
                return value;
            }

            return type == ExtractionValueType.Text ? ExtractionValues.Render(value) : null;
        }

        private string InputSql(string id, ExtractionValueType type, Func<object, string> bind, string json)
        {
            if (!fields.TryGetValue(id, out var field))
            {
                return ExtractionSql.Null(type);
            }

            var native = ExtractionValues.TypeOf(field);

            if (native != type && type != ExtractionValueType.Text)
            {
                return ExtractionSql.Null(type);
            }

            var value = ExtractionSql.Field(field, bind, json);

            return native == type ? value : ExtractionSql.Render(value, native);
        }

        private string Item(JObject json, string id)
        {
            if (!fields.TryGetValue(id, out var field))
            {
                return null;
            }

            return ExtractionValues.Read(json, field) switch
            {
                null or false => null,
                true => field.Key,
                var value => ExtractionValues.Render(value)
            };
        }

        private string ItemSql(string id, Func<object, string> bind, string json)
        {
            if (!fields.TryGetValue(id, out var field))
            {
                return ExtractionSql.Null(ExtractionValueType.Text);
            }

            var type = ExtractionValues.TypeOf(field);
            var value = ExtractionSql.Field(field, bind, json);

            return type == ExtractionValueType.Boolean
                ? $"(case when {value} then {bind(field.Key)}::text end)"
                : ExtractionSql.Render(value, type);
        }

        private object Steps(JObject json, object value)
        {
            var type = start;

            foreach (var step in composition.Steps)
            {
                if (!ExtractionSteps.All.TryGetValue(step.Operator, out var definition) || definition.Input != type)
                {
                    return null;
                }

                var operands = step.Field is not null
                    ? [Input(json, step.Field, definition.Input)]
                    : ExtractionCompositionParser.Literals(definition, step.Value);

                value = operands is null ? null : ExtractionStepEvaluator.Apply(step.Operator, value, operands);
                type = definition.Output;
            }

            return value;
        }

        private string StepsSql(string value, Func<object, string> bind, string json)
        {
            var type = start;

            foreach (var step in composition.Steps)
            {
                if (!ExtractionSteps.All.TryGetValue(step.Operator, out var definition) || definition.Input != type)
                {
                    return ExtractionSql.Null(ValueType);
                }

                string[] operands;

                if (step.Field is not null)
                {
                    operands = [InputSql(step.Field, definition.Input, bind, json)];
                }
                else
                {
                    var literals = ExtractionCompositionParser.Literals(definition, step.Value);

                    if (literals is null)
                    {
                        return ExtractionSql.Null(ValueType);
                    }

                    operands = [.. literals.Select(literal => ExtractionSql.Literal(literal, bind))];
                }

                value = ExtractionStepSql.Apply(step.Operator, value, operands, bind);
                type = definition.Output;
            }

            return value;
        }

        private static void Collect(ExtractionConditionGroup group, List<CaseField> parts)
        {
            parts.AddRange(group.Rules.Select(r => r.Field).Where(f => f is not null));

            foreach (var nested in group.Groups)
            {
                Collect(nested, parts);
            }
        }
    }
}