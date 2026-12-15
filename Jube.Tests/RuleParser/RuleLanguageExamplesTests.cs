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
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.Models;
using Jube.Data.QueryBuilder;
using Jube.Data.QueryBuilder.Models;
using Jube.Dto.EntityAnalysisModelAbstractionRule;
using Jube.Dto.EntityAnalysisModelActivationRule;
using Jube.Dto.EntityAnalysisModelGatewayRule;
using Jube.Parser;
using Jube.Test.Infrastructure;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLanguageExamplesTests
    {
        private const string CaptureVariable = "JubeRuleLanguageExamplesCapture";

        private static readonly string[] seedUnits =
        [
            "SeedDemonstrationRuleLanguageActivationRules", "SeedDemonstrationRuleLanguageGatewayRules",
            "SeedDemonstrationRuleLanguageAbstractionRules", "SeedDemonstrationRuleLanguageAbstractionCalculations",
            "SeedDemonstrationRuleLanguageInlineFunctions"
        ];

        private static readonly string[] constructs =
        [
            "if-elseif-else", "nested-if", "inline-if", "if-function", "select-case", "matched-assignment",
            "guard-return", "line-continuation", "arithmetic", "string-concatenation", "ttlcounter-reference",
            "abstraction-reference", "abstraction-calculation-reference", "dictionary-reference",
            "sanction-reference", "list-contains", "activation-reference", "inline-function-reference",
            "pipeline-match", "require-otherwise", "score", "fuzzy-list", "date-pipeline", "counter-ratio",
            "parse-double", "impossible-travel", "structuring", "z-score", "mule-fan-out", "account-takeover",
            "refund-abuse", "smurfing", "dormant-reactivation", "velocity", "high-risk-country", "round-amount",
            "night-time", "card-testing", "cross-border", "or", "not-group", "nested", "three-levels",
            "field-compare", "list-has", "gateway", "abstraction-filter", "cursor-position", "exit-for",
            "continue-for", "cursor-result", "static", "dim", "descending-order", "calculation", "zero-guard",
            "nan", "inline-function"
        ];

        private static readonly string[] taxonomy =
        [
            "Velocity and Volume", "Behavioral Baseline and Ratio", "Cardinality (Same and Different)",
            "Event Sequencing", "Geospatial and Context", "Link and Network", "Static and Match Screening",
            "Structuring or Threshold Avoidance", "Unstructured Text Screening"
        ];

        private static readonly Lazy<JObject> fixture = new(() => JObject.Parse(File.ReadAllText(FixturePath())));

        private static readonly Lazy<JObject> vocabulary = new(() =>
            JObject.Parse(File.ReadAllText(Path.Combine(FixturesDirectory(), "example-model-vocabulary.json"))));

        private static string FixturesDirectory()
        {
            return Path.Combine(AppContext.BaseDirectory, "RuleParser", "Fixtures");
        }

        private static string FixturePath()
        {
            return Path.Combine(FixturesDirectory(), "rule-language-examples.json");
        }

        private static string SourceFixturePath()
        {
            return Path.Combine(Path.GetDirectoryName(BuilderOperatorCatalogueSnapshotTests.VueTestsDirectory())!,
                "..", "..", "..", "..", "Jube.Tests", "RuleParser", "Fixtures", "rule-language-examples.json");
        }

        private static IEnumerable<JObject> Entries()
        {
            return ((JArray)fixture.Value["entries"]!).Cast<JObject>();
        }

        private static JObject Entry(string key)
        {
            return Entries().Single(e => e.Value<string>("key") == key);
        }

        public static IEnumerable<object[]> Keys()
        {
            return Entries().Select(e => new object[] { e.Value<string>("key")! });
        }

        public static IEnumerable<object[]> BuilderKeys()
        {
            return Entries().Where(e => e.Value<string>("form") == "builder")
                .Select(e => new object[] { e.Value<string>("key")! });
        }

        private static int ParseType(string kind)
        {
            return kind switch
            {
                "activation" => RuleParse.ActivationRule,
                "gateway" => RuleParse.GatewayRule,
                "abstraction" => RuleParse.AbstractionRule,
                "calculation" => RuleParse.AbstractionCalculation,
                "inline" => RuleParse.InlineFunction,
                _ => throw new InvalidOperationException(kind)
            };
        }

        private static int DataTypeId(string type)
        {
            return type switch
            {
                "string" => 1, "integer" => 2, "double" => 3, "datetime" => 4, "boolean" => 5,
                _ => throw new InvalidOperationException(type)
            };
        }

        private static List<string> Names(string key)
        {
            return [.. ((JArray)vocabulary.Value[key]!).Select(n => n.Value<string>()!)];
        }

        internal static RuleParseEnvironmentDto Environment()
        {
            var environment = new RuleParseEnvironmentDto
            {
                Tokens = ["Matched"],
                Lists = Names("lists"),
                Dictionaries = Names("dictionaries"),
                TtlCounters = Names("ttlCounters"),
                AbstractionRules = Names("abstractions"),
                AbstractionCalculations = Names("abstractionCalculations"),
                Sanctions = Names("sanctions"),
                ActivationRules = Names("activationRules"),
                HttpAdaptations = [],
                ExhaustiveAdaptations = [],
                AdvancedAnalyticsAdaptations = [],
                ThresholdBreaches = [],
                Graph = [],
                Svirfd = []
            };

            foreach (var property in ((JObject)vocabulary.Value["payload"]!).Properties())
            {
                environment.RequestXPaths[property.Name] = new RuleParseEnvironmentRequestXPathDto
                    { DataTypeId = DataTypeId(property.Value.Value<string>()!), Cache = true };
            }

            foreach (var property in ((JObject)vocabulary.Value["inlineFunctions"]!).Properties())
            {
                environment.InlineFunctions[property.Name] = DataTypeId(property.Value.Value<string>()!);
            }

            return environment;
        }

        private static IReadOnlyDictionary<string, BuilderField> Fields()
        {
            var completions = ((JObject)vocabulary.Value["payload"]!).Properties()
                .Concat(((JObject)vocabulary.Value["inlineFunctions"]!).Properties())
                .Select(p => ("Payload." + p.Name, p.Value.Value<string>()!))
                .Concat(Names("lists").Select(n => ("List." + n, "list")))
                .Concat(Names("ttlCounters").Select(n => ("TTLCounter." + n, "double")))
                .Concat(Names("abstractions").Select(n => ("Abstraction." + n, "double")))
                .Concat(Names("abstractionCalculations").Select(n => ("AbstractionCalculation." + n, "double")))
                .Concat(Names("dictionaries").Select(n => ("Dictionary." + n, "double")))
                .Concat(Names("sanctions").Select(n => ("Sanction." + n, "double")));

            return BuilderRuleTranslator.Fields(completions);
        }

        private static string Translate(JObject entry)
        {
            var parsed = BuilderProfile.Parse(entry["builderJson"]!.ToString(Formatting.None), Fields(),
                BuilderTarget.RuleText);

            parsed.Errors.Should().BeEmpty(entry.Value<string>("key"));
            parsed.Valid.Should().BeTrue(entry.Value<string>("key"));

            return BuilderRuleTranslator.Translate(parsed.Group);
        }

        [Fact]
        public void TheFixtureCoversEveryKindAndBothForms()
        {
            var entries = Entries().ToList();

            entries.Should().HaveCountGreaterThanOrEqualTo(98);
            entries.Select(e => e.Value<string>("kind")).Distinct().Should()
                .BeEquivalentTo("activation", "gateway", "abstraction", "calculation", "inline");
            entries.Count(e => e.Value<string>("form") == "builder").Should().BeGreaterThanOrEqualTo(47);
            entries.Count(e => e.Value<string>("form") == "coder").Should().BeGreaterThanOrEqualTo(51);
        }

        [Theory]
        [MemberData(nameof(Keys))]
        public void EachEntryCompilesForItsKind(string key)
        {
            var entry = Entry(key);
            var text = entry.Value<string>("text");

            text.Should().NotBeNullOrWhiteSpace(key);

            var parsed = RuleParse.Execute(text, ParseType(entry.Value<string>("kind")!), Environment(),
                TestLog.NoOp, RuleParse.DefaultReferences());

            parsed.Message.Should().Be("Compiled",
                key + ": " + string.Join(" | ", parsed.ErrorSpans.Select(s => s.Message)));
        }

        [Fact]
        public void EveryBuilderEntryTranslatesToItsTextByteForByte()
        {
            var capture = System.Environment.GetEnvironmentVariable(CaptureVariable) == "1";
            var document = JObject.Parse(File.ReadAllText(capture ? SourceFixturePath() : FixturePath()));
            var builders = ((JArray)document["entries"]!).Cast<JObject>()
                .Where(e => e.Value<string>("form") == "builder").ToList();

            if (capture)
            {
                foreach (var entry in builders)
                {
                    entry["text"] = Translate(entry);
                }

                var serialised = document.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n";

                File.WriteAllText(SourceFixturePath(), serialised, new UTF8Encoding(false));
                File.WriteAllText(FixturePath(), serialised, new UTF8Encoding(false));
            }

            builders.Should().NotBeEmpty();

            foreach (var entry in builders)
            {
                Translate(entry).Should().Be(entry.Value<string>("text"),
                    $"{entry.Value<string>("key")} must hold the server translation; capture it with {CaptureVariable}=1");
            }
        }

        [Theory]
        [MemberData(nameof(Keys))]
        public async Task EachBehaviourRowGivesItsStatedResultAsync(string key)
        {
            var entry = Entry(key);
            var type = ParseType(entry.Value<string>("kind")!);

            foreach (var row in ((JArray)entry["behaviour"]!).Cast<JObject>())
            {
                var values = ((JObject)row["inputs"]!).Properties()
                    .ToDictionary(p => p.Name, p => p.Value.Value<string>()!);

                var run = await RuleLanguageRunner.RunAsync(entry.Value<string>("text")!, type, values,
                    environment: Environment());

                run.Error.Should().BeNull(key);

                var expected = row["result"]!;
                var because = key + " with " + row["inputs"]!.ToString(Formatting.None);

                // ReSharper disable once SwitchStatementMissingSomeEnumCasesNoDefault, SwitchStatementHandlesSomeKnownEnumValuesWithDefault, SwitchExpressionHandlesSomeKnownEnumValuesWithExceptionInDefault
                switch (expected.Type)
                {
                    case JTokenType.Boolean:
                        (run.Value is true).Should().Be(expected.Value<bool>(), because);
                        break;
                    case JTokenType.Integer:
                    case JTokenType.Float:
                        Convert.ToDouble(run.Value, CultureInfo.InvariantCulture).Should()
                            .BeApproximately(expected.Value<double>(), 1e-9, because);
                        break;
                    case JTokenType.String when expected.Value<string>() == "NaN":
                        double.IsNaN(Convert.ToDouble(run.Value, CultureInfo.InvariantCulture)).Should()
                            .BeTrue(because);
                        break;
                    default:
                        Convert.ToString(run.Value, CultureInfo.InvariantCulture).Should()
                            .Be(expected.Value<string>(), because);
                        break;
                }
            }
        }

        [Fact]
        public void NamesAndDescriptionsFollowTheConvention()
        {
            var entries = Entries().ToList();
            var names = entries.Select(e => e.Value<string>("name")!).ToList();

            names.Should().OnlyHaveUniqueItems(n => n.ToLowerInvariant());
            names.Should().AllSatisfy(n => n.Should().MatchRegex("^Example[A-Z][A-Za-z0-9]*$"));
            entries.Should().AllSatisfy(e => e.Value<string>("key").Should().Be(e.Value<string>("name")));

            foreach (var entry in entries)
            {
                var description = entry.Value<string>("description")!;

                description.Should().StartWith("Demonstrates ", entry.Value<string>("key"));
                description.Length.Should().BeLessThanOrEqualTo(500, entry.Value<string>("key"));
                taxonomy.Should().Contain(t => description.Contains("Taxonomy type: " + t + "."),
                    entry.Value<string>("key"));
            }

            taxonomy.Should().AllSatisfy(t =>
                entries.Should().Contain(e => e.Value<string>("description")!.Contains("Taxonomy type: " + t + ".")));
        }

        [Fact]
        public void EveryOperatorGroupAndConstructIsDemonstrated()
        {
            var operators = BuilderOperators.All.ToDictionary(o => o.Type, o => o.Group);
            var used = new HashSet<string>();

            foreach (var entry in Entries().Where(e => e.Value<string>("form") == "builder"))
            {
                foreach (var rule in entry["builderJson"]!.SelectTokens("$..operator"))
                {
                    used.Add(operators[rule.Value<string>()!]);
                }
            }

            BuilderOperators.GroupOrder.Should().AllSatisfy(g => used.Should().Contain(g));

            var tags = Entries().SelectMany(e => e["demonstrates"]!.Select(t => t.Value<string>()!)).ToHashSet();

            constructs.Should().AllSatisfy(c => tags.Should().Contain(c));
        }

        [Fact]
        public void EveryAbstractionEntryCarriesItsSearchMetadata()
        {
            foreach (var entry in Entries().Where(e => e.Value<string>("kind") == "abstraction"))
            {
                var abstraction = entry["abstraction"] as JObject;

                abstraction.Should().NotBeNull(entry.Value<string>("key"));
                abstraction!.Value<int>("order").Should().BeOneOf(1, 2);
                abstraction.Value<int>("searchValue").Should().BePositive();
                abstraction.Value<string>("searchInterval").Should().NotBeNullOrEmpty();
            }

            Entries().Where(e => e.Value<string>("kind") == "abstraction")
                .Select(e => e["abstraction"]!.Value<int>("function")).Should().Contain(46);
            Entries().Where(e => e.Value<string>("kind") == "abstraction")
                .Select(e => e["abstraction"]!.Value<int>("order")).Should().Contain(2);
        }

        [Fact]
        public void TheSeedUnitsHoldEveryEntryAndNothingElse()
        {
            var assembly = typeof(Jube.Migrations.Branches.VueVapor.SeedDemonstration).Assembly;
            var byKind = new Dictionary<string, string>
            {
                ["activation"] = seedUnits[0], ["gateway"] = seedUnits[1], ["abstraction"] = seedUnits[2],
                ["calculation"] = seedUnits[3], ["inline"] = seedUnits[4]
            };

            foreach (var (kind, unit) in byKind)
            {
                var resource = assembly.GetManifestResourceNames().Single(n => n.EndsWith("." + unit + ".sql"));

                using var reader = new StreamReader(assembly.GetManifestResourceStream(resource)!);
                var sql = reader.ReadToEnd();
                var entries = Entries().Where(e => e.Value<string>("kind") == kind && e.Value<bool>("seed")).ToList();

                Regex.Matches(sql, @"^\s*\(E?'Example", RegexOptions.Multiline).Count.Should()
                    .Be(entries.Count, unit);

                foreach (var entry in entries)
                {
                    sql.Should().Contain("'" + entry.Value<string>("name") + "'", unit);
                    sql.Should().Contain(Escape(entry.Value<string>("text")!), entry.Value<string>("key"));
                    sql.Should().Contain(Escape(entry.Value<string>("description")!), entry.Value<string>("key"));

                    if (entry.Value<string>("form") == "builder")
                    {
                        sql.Should().Contain(Escape(entry["builderJson"]!.ToString(Formatting.None)),
                            entry.Value<string>("key"));
                    }
                }
            }
        }

        [Theory]
        [InlineData(typeof(EntityAnalysisModelActivationRuleDto))]
        [InlineData(typeof(EntityAnalysisModelGatewayRuleDto))]
        [InlineData(typeof(EntityAnalysisModelAbstractionRuleDto))]
        public void TheRuleListFiltersFindTheExamplesByNameAndDescription(Type dto)
        {
            var fields = BuilderFilter.Fields(dto);

            fields.Should().Contain(f => f.Id == "Name" && f.Type == BuilderFieldType.String);
            fields.Should().Contain(f => f.Id == "Description" && f.Type == BuilderFieldType.String);

            var group = BuilderProfile.Parse(
                """{"condition":"AND","rules":[{"id":"Name","operator":"begins_with","value":"Example"},{"id":"Description","operator":"contains","value":"Structuring"}]}""",
                BuilderFilter.Catalogue(dto));

            group.Errors.Should().BeEmpty();
            group.Valid.Should().BeTrue();
        }

        [Fact]
        public void TheBrowserWordsSnapshotIsTheServedVocabulary()
        {
            var path = Path.Combine(BuilderOperatorCatalogueSnapshotTests.VueTestsDirectory(),
                "ruleWords.snapshot.json");
            var current = new JObject
            {
                ["general"] = Words(RuleVocabulary.Build([], RuleParse.ActivationRule)),
                ["abstraction"] = Words(RuleVocabulary.Build([], RuleParse.AbstractionRule))
            }.ToString(Formatting.Indented).Replace("\r\n", "\n") + "\n";

            if (System.Environment.GetEnvironmentVariable(CaptureVariable) == "1")
            {
                File.WriteAllText(path, current, new UTF8Encoding(false));
            }

            File.ReadAllText(path).Should().Be(current,
                $"{path} must equal the served rule words; capture it with {CaptureVariable}=1");
        }

        private static JArray Words(IEnumerable<RuleWord> words)
        {
            return new JArray(words.Select(word => new JObject
            {
                ["name"] = word.Name,
                ["kind"] = word.Kind.ToString(),
                ["overloads"] = new JArray(word.Overloads.Select(overload => new JObject
                {
                    ["receiverType"] = overload.ReceiverType,
                    ["returnType"] = overload.ReturnType,
                    ["parameters"] = new JArray(overload.Parameters.Select(parameter => new JObject
                    {
                        ["name"] = parameter.Name,
                        ["type"] = parameter.Type,
                        ["optional"] = parameter.Optional
                    }))
                }))
            }));
        }

        private static string Escape(string value)
        {
            return value.Replace("\\", "\\\\").Replace("'", "\\'").Replace("\n", "\\n");
        }
    }
}