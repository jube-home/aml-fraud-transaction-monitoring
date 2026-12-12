/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Naming;
using Jube.Data.Query.Models;
using Jube.Data.Reporting;
using Jube.Parser;
using Jube.Test.RuleParser;
using Xunit;

namespace Jube.Test.Naming
{
    [Trait("Category", "Unit")]
    public sealed class TokenNameRuleCompilerTests
    {
        public static IEnumerable<object[]> UnicodeTokens()
        {
            return new[]
                {
                    "date_début", "تاريخ_البدء", "თარიღი", "日付", "数量1", "_private", "Größe", "तारीख", "क्षेत्र", "தேதி",
                    "วันที่", "จำนวนเงิน"
                }
                .Select(name => new object[] { name });
        }

        [Theory]
        [MemberData(nameof(UnicodeTokens))]
        public void EveryTokenOfTheFixtureIsAFixedPointOfTheEscape(string name)
        {
            TokenName.IsToken(name).Should().BeTrue();
        }

        [Theory]
        [MemberData(nameof(UnicodeTokens))]
        public void TheRuleCompilerAcceptsAUnicodeTokenUnderEveryNamedRoot(string name)
        {
            var environment = RuleLanguageEnvironment.Create();

            environment.RequestXPaths[name] = new RuleParseEnvironmentRequestXPathDto { DataTypeId = 3, Cache = true };
            environment.AbstractionRules.Add(name);
            environment.TtlCounters.Add(name);
            environment.AbstractionCalculations.Add(name);
            environment.Sanctions.Add(name);
            environment.Dictionaries.Add(name);
            environment.Lists.Add(name);
            environment.ActivationRules.Add(name);
            environment.Graph.Add(name);
            environment.Svirfd.Add(name);

            var texts = new[]
            {
                $"Return Payload.{name} > 1",
                $"Return Abstraction.{name} > 1",
                $"Return TTLCounter.{name} > 1",
                $"Return AbstractionCalculation.{name} > 1",
                $"Return Sanction.{name} > 1",
                $"Return Dictionary.{name} > 1",
                $"Return List.{name}.Contains(Payload.Country)",
                $"Return Activation.{name}",
                $"If Graph.{name}.DistanceToConfirmed <= 2 Then\n  Return True\nEnd If",
                $"Return Svirfd.{name}.Asn.Name = \"x\""
            };

            foreach (var text in texts)
            {
                var parsed = RuleLanguageRunner.ParseForEngine(text, RuleParse.ActivationRule, environment);

                parsed.Compiled.Should().BeTrue(text + " " + parsed.Message + " " +
                                                string.Join(" | ", parsed.ErrorSpans.Select(s => s.Message)));
            }
        }

        [Theory]
        [MemberData(nameof(UnicodeTokens))]
        public async Task ARuleOnAUnicodePayloadFieldRunsAgainstThatFieldAsync(string name)
        {
            var environment = RuleLanguageEnvironment.Create();

            environment.RequestXPaths[name] = new RuleParseEnvironmentRequestXPathDto { DataTypeId = 3, Cache = true };

            var matched = await RuleLanguageRunner.RunAsync($"Return Payload.{name} > 1", RuleParse.ActivationRule,
                new Dictionary<string, string> { ["Payload." + name] = "5" }, environment: environment);

            var missed = await RuleLanguageRunner.RunAsync($"Return Payload.{name} > 1", RuleParse.ActivationRule,
                new Dictionary<string, string> { ["Payload." + name] = "0" }, environment: environment);

            matched.Error.Should().BeNull();
            matched.Value.Should().Be(true);
            missed.Value.Should().Be(false);
        }

        [Theory]
        [MemberData(nameof(UnicodeTokens))]
        public void ThePostgresParserTakesAUnicodeTokenAsOneParameterReference(string name)
        {
            ParameterTokenRewriter.References($"SELECT @{name} AS v WHERE 1 = @{name}")
                .Should().Equal(name, name);
        }
    }
}