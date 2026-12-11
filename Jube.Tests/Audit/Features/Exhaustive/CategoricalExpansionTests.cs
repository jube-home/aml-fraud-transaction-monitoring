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
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Analytics.Categorical;
using Jube.Data.Query.GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery;
using Jube.Engine.Exhaustive.Algorithms.Models;
using Jube.Engine.Exhaustive.Utilities;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Audit.Features.Exhaustive
{
    [Trait("Category", "Unit")]
    public sealed class CategoricalExpansionTests
    {
        private static GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto Field(string name,
            string path, byte processingTypeId = 1, int dataTypeId = 1)
        {
            return new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQueryDto
            {
                Name = name,
                ValueJsonPath = path,
                ProcessingTypeId = processingTypeId,
                DataTypeId = dataTypeId
            };
        }

        private static string Payload(string country)
        {
            return new JObject { ["Country"] = country }.ToString(Formatting.None);
        }

        [Theory]
        [InlineData(0, true)]
        [InlineData(1, true)]
        [InlineData(8, true)]
        [InlineData(2, false)]
        [InlineData(3, false)]
        [InlineData(4, false)]
        public void OnlyTheTextualDataTypesAreCandidatesUnlessIncluded(int dataTypeId, bool expected)
        {
            CategoricalExpansion.IsCandidateType(dataTypeId, new CategoricalOptions(), "Amount").Should()
                .Be(expected);
        }

        [Fact]
        public void ANumericFieldIsACandidateOnlyWhenIncludedByExactCase()
        {
            var options = new CategoricalOptions { Include = ["Amount"] };

            CategoricalExpansion.IsCandidateType(3, options, "Amount").Should().BeTrue();
            CategoricalExpansion.IsCandidateType(3, options, "amount").Should().BeFalse();
        }

        [Fact]
        public void ASelectedTokenIsReturnedAndAMalformedOrMissingPathYieldsNull()
        {
            var json = JObject.Parse("""{"a":{"b":"x"}}""");

            CategoricalExpansion.SelectToken(json, "$.a.b")!.Value<string>().Should().Be("x");
            CategoricalExpansion.SelectToken(json, "$.a[").Should().BeNull();
            CategoricalExpansion.SelectToken(json, "$.missing").Should().BeNull();
        }

        [Fact]
        public void ExpansionKeepsTheOriginalVariablesAndAppendsContiguousIndicatorVariables()
        {
            var variables = new Dictionary<int, Variable>
            {
                [0] = new() { Name = "Amount", ProcessingTypeId = 1, ValueJsonPath = "$.Amount" },
                [1] = new() { Name = "Known", ProcessingTypeId = 1, ValueJsonPath = "$.Known" }
            };

            var fields = new[]
            {
                Field("Country", "$.Country"),
                Field("Country", "$.Country"),
                Field("Known", "$.Known"),
                Field("Blank", " "),
                Field("Abstraction", "$.Abs", 5)
            };

            var options = new CategoricalOptions { MinLevelCount = 1 };

            var expanded = CategoricalExpansion.Expand(fields, variables,
                [.. new[] { "GB", "GB", "GB", "FR", "FR", "DE" }.Select(Payload)], null!, options, out var plan);

            expanded[0].Should().BeSameAs(variables[0]);
            expanded[1].Should().BeSameAs(variables[1]);
            plan.Encoders.Should().ContainSingle().Which.SourceName.Should().Be("Country");
            plan.IndicatorCount.Should().BeGreaterThan(0);
            expanded.Count.Should().Be(2 + plan.IndicatorCount);

            var appended = expanded.Where(w => w.Key >= 2).OrderBy(o => o.Key).ToList();
            appended.Select(s => s.Key).Should().Equal(Enumerable.Range(2, plan.IndicatorCount));
            appended.Should().OnlyContain(c => c.Value.ProcessingTypeId == 1 && c.Value.ValueJsonPath == "$.Country"
                                                                              && c.Value.CategoricalEncoder != null);
            appended.Select(s => s.Value.CategoricalIndicatorIndex).Should()
                .Equal(Enumerable.Range(0, plan.IndicatorCount));
        }

        [Fact]
        public void WithNoCandidateFieldTheSameDictionaryComesBackWithAnEmptyPlan()
        {
            var variables = new Dictionary<int, Variable>();

            var returned = CategoricalExpansion.Expand([Field("Amount", "$.Amount", 5)], variables,
                [Payload("GB")], null!, new CategoricalOptions(), out var plan);

            returned.Should().BeSameAs(variables);
            plan.Encoders.Should().BeEmpty();
        }

        [Fact]
        public void AnUnparseablePayloadRowFailsTheExpansionRatherThanBeingSkipped()
        {
            var act = () => CategoricalExpansion.Expand([Field("Country", "$.Country")],
                new Dictionary<int, Variable>(), ["{not json"], null!, new CategoricalOptions(), out _);

            act.Should().Throw<JsonReaderException>();
        }
    }
}
