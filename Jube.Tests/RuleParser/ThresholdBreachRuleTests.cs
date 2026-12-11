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

using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using Jube.Dictionary;
using Jube.Parser.Compiler;
using Jube.Parser.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    [Collection("EvalExpressionRegistry")]
    public sealed class ThresholdBreachRuleTests
    {
        private static ParsedRule Translate(string ruleText)
        {
            var parser = NewParser();

            return parser.Parse(parser.TranslateFromDotNotation(new ParsedRule
            {
                ErrorSpans = [], OriginalRuleText = ruleText, ParsedRuleText = ruleText
            }));
        }

        private static Parser.Parser NewParser() =>
            new(TestLog.NoOp, ["Matched"]) { EntityAnalysisModelsThresholdBreaches = ["FraudScore"] };

        private static bool Run(string ruleText, params string[] breached)
        {
            var rule = NewParser().WrapActivationRule(Translate(ruleText), false);
            var references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location) &&
                            a.GetName().Name?.EndsWith(".resources", StringComparison.Ordinal) != true)
                .Select(a => a.Location)
                .ToArray();
            var compile = new Compile();

            compile.CompileCode(rule.ParsedRuleText, TestLog.NoOp, references, Compile.Language.Vb);
            compile.Success.Should().BeTrue(compile.ErrorsSummary);

            return (bool)compile.CompiledAssembly.GetType("ActivationRule")!.GetMethod("Match")!.Invoke(null,
            [
                new DictionaryNoBoxing<string>(), null, null, null, null, null, null, null, null, null,
                new PooledDictionary<string, double>(), null, breached, null, TestLog.NoOp
            ])!;
        }

        [Fact]
        public void AScoreThatBreachedItsThresholdReadsTrueInARule()
        {
            Run("Matched = ThresholdBreach.FraudScore", "FraudScore").Should().BeTrue();
        }

        [Fact]
        public void AScoreThatDidNotBreachItsThresholdReadsFalseInARule()
        {
            Run("Matched = ThresholdBreach.FraudScore").Should().BeFalse();
            Run("Matched = Not ThresholdBreach.FraudScore").Should().BeTrue();
        }

        [Fact]
        public void AScoreTheModelDoesNotHaveIsAnErrorAtItsName()
        {
            var rule = Translate("Matched = ThresholdBreach.Missing");

            rule.ErrorSpans.Should().ContainSingle().Which.Message.Should().Contain("Score");
        }
    }
}
