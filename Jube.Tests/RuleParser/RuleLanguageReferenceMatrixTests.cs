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
using System.Text.RegularExpressions;
using FluentAssertions;
using Jube.Parser;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLanguageReferenceMatrixTests
    {
        private static readonly (string Root, string Parameter, string Text)[] roots =
        [
            ("Payload", "Data", "Return Payload.Amount > 1"),
            ("TTLCounter", "TTLCounter", "Return TTLCounter.CountAll > 1"),
            ("Abstraction", "Abstraction", "Return Abstraction.CountTransactions1Day > 1"),
            ("AbstractionCalculation", "Calculation", "Return AbstractionCalculation.AverageTicket > 1"),
            ("Dictionary", "KVP", "Return Dictionary.Limits > 1"),
            ("Sanction", "Sanctions", "Return Sanction.FuzzyName > 1"),
            ("List", "List", "Return List.HighRisk.Contains(Payload.Country)"),
            ("Activation", "Activation", "Return Activation.OtherRule"),
            ("ThresholdBreach", "ThresholdBreach", "Return ThresholdBreach.Breach"),
            ("HttpAdaptation", "HttpAdaptation", "Return HttpAdaptation.Neural.Value > 0.5"),
            ("ExhaustiveAdaptation", "ExhaustiveAdaptation", "Return ExhaustiveAdaptation.Exhaustive > 1"),
            ("AdvancedAnalyticsAdaptation", "AdvancedAnalyticsAdaptation",
                "Return AdvancedAnalyticsAdaptation.Advanced > 1"),
            ("Graph", "Graph", "If Graph.Account.DistanceToConfirmed <= 2 Then\n  Return True\nEnd If"),
            ("Svirfd", "Svirfd", "Return Svirfd.Ip.Asn.Name = \"x\"")
        ];

        private static readonly int[] types =
            [RuleParse.GatewayRule, RuleParse.AbstractionRule, RuleParse.ActivationRule];

        public static IEnumerable<object[]> Matrix()
        {
            return types.SelectMany(type => roots.Select(root => new object[] { root.Root, type }));
        }

        private static HashSet<string> Parameters(int type)
        {
            var wrapped = type switch
            {
                RuleParse.GatewayRule => EngineRuleWrapper.GatewayRule("Return True", false).Text,
                RuleParse.AbstractionRule => EngineRuleWrapper.AbstractionRule("Return True", false).Text,
                _ => EngineRuleWrapper.ActivationRule("Return True", false).Text
            };

            var signature = Regex.Match(wrapped, @"Function Match\((.*?)\) As ").Groups[1].Value;

            return Regex.Matches(signature, @"(?:^|,)\s*(\w+)\s+As\s", RegexOptions.IgnoreCase)
                .Select(m => m.Groups[1].Value).ToHashSet(System.StringComparer.OrdinalIgnoreCase);
        }

        [Fact]
        public void EveryRootAndTypeIsCovered()
        {
            Matrix().Should().HaveCount(42);
            Parameters(RuleParse.ActivationRule).Should().Contain("Data").And.Contain("Graph");
        }

        [Theory]
        [MemberData(nameof(Matrix))]
        public void AReferenceCompilesExactlyWhereItsRootIsInScope(string root, int type)
        {
            var entry = roots.Single(r => r.Root == root);
            var inScope = Parameters(type).Contains(entry.Parameter);
            var result = RuleLanguageRunner.ParseForEngine(entry.Text, type);

            result.Compiled.Should().Be(inScope, $"{root} in type {type}: {result.Message}");

            if (inScope)
            {
                return;
            }

            result.ErrorSpans.Should().NotBeEmpty();
            result.ErrorSpans.Should().Contain(e => e.Line == 0 && e.Column != null, result.Message);
        }
    }
}