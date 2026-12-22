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

namespace Jube.Test.CaseFields
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading.Tasks;
    using FluentAssertions;
    using Jube.Data.Extraction;
    using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
    using Jube.Data.Reporting;
    using Jube.Dto.Options;
    using Jube.Test.Infrastructure.DatabaseFixture;
    using Jube.Test.Infrastructure.Transient;
    using Newtonsoft.Json.Linq;
    using Npgsql;
    using Xunit;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ExtractionExpressionParityTests(DatabaseFixture fx)
    {
        private const string Document = """
                                        {"payload":{"Amount":1234.567,"Fee":0.5,"Zero":0,"Padded":"  Héllo World  ","Name":"alice","Empty":"",
                                        "NumberText":"42.10","Bad":"abc","When":"2025-03-05T14:30:15.5Z","Offset":"2025-03-05T23:30:00+02:00",
                                        "Plain":"2025-02-28","Impossible":"2025-02-30","Flag":true,"Big":1e19,"Negative":-2.5,"Half":2.5,
                                        "Card":"4111111111111234","Emoji":"ab😀cd","Trailing":12.50,"Nothing":null},
                                        "activation":{"Velocity":{"visible":true,"forced":false}},"shadowActivation":{"Velocity":{}},
                                        "tag":["Fraud"],"graph":{"Device":{"edge":{"count":3}}}}
                                        """;

        private static readonly IReadOnlyDictionary<string, CaseField> fields = ExtractionExpression.ById(
        [
            Field("Amount", 3), Field("Fee", 3), Field("Zero", 2), Field("Padded", 1), Field("Name", 1),
            Field("Empty", 1), Field("NumberText", 3), Field("Bad", 3), Field("When", 4), Field("Offset", 4),
            Field("Plain", 4), Field("Impossible", 4), Field("Flag", 5), Field("Big", 3), Field("Negative", 3),
            Field("Half", 3), Field("Card", 1), Field("Emoji", 1), Field("Trailing", 1), Field("Nothing", 1),
            Field("Absent", 3),
            Other("Activation.Velocity", "Velocity", 5, CaseFieldExtraction.Presence, "activation", "Velocity"),
            Other("ShadowActivation.Velocity", "Velocity", 5, CaseFieldExtraction.Presence, "shadowActivation",
                "Velocity"),
            Other("Activation.Velocity.Visible", "Visible", 5, CaseFieldExtraction.Value, "activation", "Velocity",
                "visible"),
            Other("Tag.Fraud", "Fraud", 5, CaseFieldExtraction.ArrayContains, "tag", "Fraud"),
            Other("Tag.Other", "Other", 5, CaseFieldExtraction.ArrayContains, "tag", "Other"),
            Other("Graph.Device.Count", "Count", 2, CaseFieldExtraction.Value, "graph", "Device", "edge", "count")
        ]);

        private static CaseField Field(string name, int dataTypeId)
        {
            return Other($"Payload.{name}", name, dataTypeId, CaseFieldExtraction.Value, "payload", name);
        }

        private static CaseField Other(string id, string key, int dataTypeId, CaseFieldExtraction extraction,
            params string[] path)
        {
            return new CaseField(CaseFieldSourceKind.EntityAnalysisModelRequestXPath, Guid.NewGuid(),
                ExtractionSourceMember.Value, id, "Payload", key, dataTypeId, 0, path, extraction, false, null);
        }

        private static string Calculate(string input, string steps)
        {
            return "{\"inputs\":[{\"id\":\"Payload." + input + "\"}],\"steps\":[" + steps + "]}";
        }

        private static string Step(string name, string? value = null, string? field = null)
        {
            return "{\"operator\":\"" + name + "\"" + (value == null ? "" : ",\"value\":" + value) +
                   (field == null ? "" : ",\"field\":\"Payload." + field + "\"") + "}";
        }

        private static string Inputs(params string[] ids)
        {
            return "\"inputs\":[" + string.Join(",", ids.Select(id => "{\"id\":\"" + id + "\"}")) + "]";
        }

        private static string When(string id, string op, string? value, bool not = false)
        {
            return "{\"cases\":[{\"when\":{\"condition\":\"AND\",\"not\":" + (not ? "true" : "false") +
                   ",\"rules\":[{\"id\":\"" + id + "\",\"operator\":\"" + op + "\"" +
                   (value == null ? "" : ",\"value\":" + value) + "}]},\"label\":\"yes\"}],\"otherwise\":\"no\"}";
        }

        public static TheoryData<CompositionKind, string, string?> Calculations()
        {
            var rows = new (string Input, string? Steps, string? Expected)[]
            {
                ("Amount", Step("add", "0.433"), "1235"),
                ("Amount", Step("add", field: "Fee"), "1235.067"),
                ("Amount", Step("subtract", "1000"), "234.567"),
                ("Amount", Step("multiply", field: "Fee"), "617.2835"),
                ("Amount", Step("divide", "3"), "411.5223333333"),
                ("Fee", Step("divide", "3"), "0.1666666667"),
                ("Amount", Step("divide", field: "Zero"), null),
                ("Amount", Step("divide", field: "Absent"), null),
                ("Amount", Step("percent_of", "2000"), "61.72835"),
                ("Amount", Step("percent_of", "0"), null),
                ("Negative", Step("absolute"), "2.5"),
                ("Half", Step("round"), "2"),
                ("Negative", Step("round"), "-2"),
                ("Amount", Step("round", "2"), "1234.57"),
                ("Amount", Step("min_with", "5"), "5"),
                ("Amount", Step("min_with", field: "Absent"), null),
                ("Amount", Step("max_with", field: "Fee"), "1234.567"),
                ("Amount", Step("clamp", "[0,100]"), "100"),
                ("Negative", Step("clamp", "[0,100]"), "0"),
                ("Amount", Step("from_minor_units"), "12.34567"),
                ("Amount", Step("from_minor_units", "3"), "1.234567"),
                ("NumberText", Step("add", "1"), "43.1"),
                ("Bad", Step("add", "1"), null),
                ("Big", Step("add", "1"), null),
                ("Absent", Step("add", "1"), null),
                ("Amount", Step("multiply", "1000000000000") + "," + Step("multiply", "1000000000000"), null),
                ("Padded", Step("trim"), "Héllo World"),
                ("Padded", Step("trim") + "," + Step("upper"), "HÉLLO WORLD"),
                ("Padded", Step("lower") + "," + Step("trim"), "héllo world"),
                ("Name", Step("left", "3"), "ali"),
                ("Name", Step("right", "3"), "ice"),
                ("Name", Step("right", "30"), "alice"),
                ("Name", Step("right", "0"), ""),
                ("Emoji", Step("left", "3"), "ab😀"),
                ("Emoji", Step("length"), "5"),
                ("Card", Step("keep_last", "4"), "************1234"),
                ("Name", Step("keep_last", "9"), "alice"),
                ("Name", Step("replace", "[\"li\",\"'; drop table x;--\"]"), "a'; drop table x;--ce"),
                ("Name", Step("replace", "[\"zz\",\"\"]"), "alice"),
                ("Trailing", Step("upper"), "12.5"),
                ("Nothing", Step("upper"), null),
                ("When", Step("start_of_day"), "2025-03-05T00:00:00Z"),
                ("When", Step("start_of_month"), "2025-03-01T00:00:00Z"),
                ("When", Step("start_of_year"), "2025-01-01T00:00:00Z"),
                ("Offset", Step("hour_of_day"), "21"),
                ("Offset", Step("day_of_week"), "3"),
                ("Plain", Step("days_between", field: "When"), "5.6043460648"),
                ("When", Step("hours_between", "\"2025-03-05T00:00:00Z\""), "-14.5043055556"),
                ("Impossible", Step("start_of_day"), null),
                ("Absent", null, null)
            };

            var data = new TheoryData<CompositionKind, string, string?>();

            foreach (var row in rows.Where(r => r.Steps != null))
            {
                data.Add(CompositionKind.Calculate, Calculate(row.Input, row.Steps!), row.Expected);
            }

            return data;
        }

        public static TheoryData<CompositionKind, string, string?> Compositions()
        {
            var data = new TheoryData<CompositionKind, string, string?>
            {
                {
                    CompositionKind.FirstPresent, "{" + Inputs("Payload.Absent", "Payload.Fee", "Payload.Amount") + "}",
                    "0.5"
                },
                { CompositionKind.FirstPresent, "{" + Inputs("Payload.Gone", "Payload.Name") + "}", "alice" },
                { CompositionKind.FirstPresent, "{" + Inputs("Payload.Nothing", "Payload.Absent") + "}", null },
                {
                    CompositionKind.FirstPresent, "{" + Inputs("Payload.Absent", "Payload.Fee", "Payload.Name") + "}",
                    "0.5"
                },
                {
                    CompositionKind.Join,
                    "{" + Inputs("Payload.Name", "Payload.Absent", "Payload.Trailing", "Payload.Flag", "Payload.Plain",
                        "Payload.When", "Payload.Amount") + ",\"separator\":\"|\"}",
                    "alice|12.5|True|2025-02-28T00:00:00Z|2025-03-05T14:30:15.5Z|1234.567"
                },
                { CompositionKind.Join, "{" + Inputs("Payload.Name", "Payload.Card") + "}", "alice, 4111111111111234" },
                { CompositionKind.Join, "{" + Inputs("Payload.Absent", "Payload.Gone") + "}", null },
                {
                    CompositionKind.Join,
                    "{" + Inputs("Payload.Name", "Payload.Name") + ",\"separator\":\"'\",\"steps\":[" + Step("upper") +
                    "]}",
                    "ALICE'ALICE"
                },
                {
                    CompositionKind.Count,
                    "{" + Inputs("Activation.Velocity", "Tag.Fraud", "Tag.Other", "Payload.Absent", "Payload.Amount",
                        "Payload.Gone") + "}",
                    "3"
                },
                { CompositionKind.Count, "{" + Inputs("Payload.Gone") + "}", "0" },
                {
                    CompositionKind.List,
                    "{" + Inputs("Activation.Velocity", "Tag.Fraud", "Tag.Other", "ShadowActivation.Velocity",
                        "Payload.Name", "Graph.Device.Count", "Activation.Velocity.Visible") + "}",
                    "Velocity, Fraud, Velocity, alice, 3, Visible"
                },
                { CompositionKind.List, "{" + Inputs("Tag.Other") + "}", null },
                {
                    CompositionKind.Cases,
                    "{\"cases\":[{\"when\":{\"condition\":\"AND\",\"rules\":[{\"id\":\"Payload.Amount\",\"operator\":\"greater\",\"value\":5000}]},\"label\":\"huge\"}," +
                    "{\"when\":{\"condition\":\"OR\",\"rules\":[{\"id\":\"Payload.Absent\",\"operator\":\"greater\",\"value\":1},{\"condition\":\"AND\",\"rules\":[{\"id\":\"Tag.Fraud\",\"operator\":\"equal\",\"value\":\"True\"}]}]},\"label\":\"it's \\\"tagged\\\"\"}],\"otherwise\":\"none\"}",
                    "it's \"tagged\""
                },
                {
                    CompositionKind.Cases,
                    "{\"cases\":[{\"when\":{\"condition\":\"AND\",\"rules\":[{\"id\":\"Payload.Absent\",\"operator\":\"less\",\"value\":1}]},\"label\":\"x\"}]}",
                    null
                }
            };

            var conditions = new (string Id, string Operator, string? Value, bool Not, string Expected)[]
            {
                ("Payload.Name", "equal", "\"alice\"", false, "yes"),
                ("Payload.Name", "equal", "\"Alice\"", false, "no"),
                ("Payload.Name", "not_equal", "\"bob\"", false, "yes"),
                ("Payload.Name", "in", "[\"bob\",\"alice\"]", false, "yes"),
                ("Payload.Name", "contains", "\"lic\"", false, "yes"),
                ("Payload.Name", "contains", "\"%\"", false, "no"),
                ("Payload.Name", "begins_with", "\"al\"", false, "yes"),
                ("Payload.Name", "begins_with", "\"li\"", false, "no"),
                ("Payload.Name", "ends_with", "\"ce\"", false, "yes"),
                ("Payload.Name", "ends_with", "\"al\"", false, "no"),
                ("Payload.Name", "is_null", null, false, "no"),
                ("Payload.Name", "is_not_null", null, false, "yes"),
                ("Payload.Nothing", "is_null", null, false, "yes"),
                ("Payload.Nothing", "not_equal", "\"bob\"", false, "no"),
                ("Payload.Nothing", "not_equal", "\"bob\"", true, "yes"),
                ("Payload.Amount", "equal", "1234.567", false, "yes"),
                ("Payload.Amount", "less", "1234.567", false, "no"),
                ("Payload.Amount", "less_or_equal", "1234.567", false, "yes"),
                ("Payload.Amount", "greater", "1000", false, "yes"),
                ("Payload.Amount", "greater_or_equal", "1234.568", false, "no"),
                ("Payload.Amount", "between", "[1000,2000]", false, "yes"),
                ("Payload.Amount", "in", "[1,1234.567]", false, "yes"),
                ("Payload.Zero", "equal", "0", false, "yes"),
                ("Payload.Flag", "equal", "\"True\"", false, "yes"),
                ("Payload.Flag", "not_equal", "\"True\"", false, "no"),
                ("Payload.When", "greater", "\"2025-03-05T14:00:00Z\"", false, "yes"),
                ("Payload.When", "between", "[\"2025-03-01T00:00:00Z\",\"2025-03-04T00:00:00Z\"]", false, "no"),
                ("Payload.Offset", "equal", "\"2025-03-05T21:30:00Z\"", false, "yes"),
                ("Payload.Impossible", "is_null", null, false, "yes"),
                ("Payload.Gone", "is_null", null, false, "yes"),
                ("Payload.Gone", "equal", "\"x\"", false, "no"),
                ("Graph.Device.Count", "greater", "2", false, "yes")
            };

            foreach (var c in conditions)
            {
                var json = When(c.Id, c.Operator, c.Value, c.Not);

                if (c.Id == "Payload.Gone")
                {
                    json = json.Replace("Payload.Gone", "Payload.Removed");
                }

                data.Add(CompositionKind.Cases, json, c.Expected);
            }

            return data;
        }

        [Theory]
        [MemberData(nameof(Calculations))]
        [MemberData(nameof(Compositions))]
        public async Task TheEvaluatorAndTheSqlAgreeAsync(CompositionKind kind, string composition, string? expected)
        {
            var expression = ExtractionExpression.Compose(kind, composition, fields);

            var evaluated = ExtractionValues.Render(expression.Value(JObject.Parse(Document)));
            var queried = await QueryAsync(expression);

            evaluated.Should().Be(expected);
            queried.Should().Be(expected);
        }

        [Fact]
        public async Task EverySingleFieldReadsTheSameBothWaysAsync()
        {
            foreach (var field in fields.Values)
            {
                var expression = ExtractionExpression.ForField(field);

                (await QueryAsync(expression)).Should().Be(
                    ExtractionValues.Render(expression.Value(JObject.Parse(Document))), field.Id);
            }
        }

        [Fact]
        public async Task TheSqlOfAGraphMemberGuidMatchesTheCatalogueGuidAsync()
        {
            var owner = Guid.NewGuid();
            var script = await System.IO.File.ReadAllTextAsync(SeedScriptPath());
            var functions = script[..script.IndexOf("DO $demo$", StringComparison.Ordinal)];

            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(
                functions + "select pg_temp.seed_member_guid(@owner, 'DistanceToConfirmed')", connection);
            command.Parameters.AddWithValue("owner", owner);
            await using var reader = await command.ExecuteReaderAsync();

            while (reader.FieldCount == 0)
            {
                await reader.NextResultAsync();
            }

            await reader.ReadAsync();

            reader.GetGuid(0).Should()
                .Be(Data.Helpers.InlineScriptPropertyGuid.Of(owner, "DistanceToConfirmed"));
        }

        private static string SeedScriptPath()
        {
            var directory = new System.IO.DirectoryInfo(AppContext.BaseDirectory);

            while (!System.IO.File.Exists(System.IO.Path.Combine(directory.FullName, "Jube.sln")))
            {
                directory = directory.Parent!;
            }

            return System.IO.Path.Combine(directory.FullName,
                "Jube.Migrations/Branches/VueVapor/Seeds/SeedDerivedCaseWorkflowXPath.sql");
        }

        [Fact]
        public void EveryStepOperatorHasAParityRow()
        {
            var covered = string.Join(" ", Calculations().Select(row => (string)row[1]));

            foreach (var name in ExtractionSteps.All.Keys)
            {
                covered.Should().Contain($"\"operator\":\"{name}\"");
            }
        }

        private async Task<string?> QueryAsync(ExtractionExpression expression)
        {
            var parameters = new List<object>();

            var value = expression.Sql(Bind);
            var rendered = ExtractionSql.Render(value, expression.ValueType);
            var sql = $"select {rendered} from (select {Bind(Document)}::jsonb as \"Json\") d";

            PostgresSqlValidator.AssertSelectOnly(sql);

            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            for (var i = 0; i < parameters.Count; i++)
            {
                command.Parameters.AddWithValue("@" + (i + 1), parameters[i]);
            }

            var result = await command.ExecuteScalarAsync();

            return result is DBNull ? null : (string?)result;

            string Bind(object parameter)
            {
                parameters.Add(parameter);

                return $"(@{parameters.Count})";
            }
        }
    }
}