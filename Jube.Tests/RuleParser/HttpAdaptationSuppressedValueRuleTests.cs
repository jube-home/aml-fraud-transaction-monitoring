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
using System.Reflection;
using FluentAssertions;
using Jube.Dictionary;
using Jube.HttpAdaptationProtocol;
using Jube.Parser.Compiler;
using Jube.Parser.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    [Collection("EvalExpressionRegistry")]
    public sealed class HttpAdaptationSuppressedValueRuleTests
    {
        private static Compile Build(string ruleText)
        {
            var parser = new Parser.Parser(TestLog.NoOp, ["Matched", "OrNaN", "OrZero"])
            {
                EntityAnalysisModelsHttpAdaptations = ["Fraud"]
            };

            var rule = new ParsedRule
            {
                ErrorSpans = [],
                OriginalRuleText = ruleText,
                ParsedRuleText = ruleText
            };

            rule = parser.TranslateFromDotNotation(rule);
            rule.ErrorSpans.Should().BeEmpty();
            rule = parser.Parse(rule);
            rule.ErrorSpans.Should().BeEmpty();
            rule = parser.WrapActivationRule(rule, false);

            var references = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic && !string.IsNullOrEmpty(a.Location) &&
                            a.GetName().Name?.EndsWith(".resources", StringComparison.Ordinal) != true)
                .Select(a => a.Location)
                .ToArray();

            var compile = new Compile();
            compile.CompileCode(rule.ParsedRuleText, TestLog.NoOp, references, Compile.Language.Vb);

            return compile;
        }

        private static bool Run(string ruleText, double? value)
        {
            var compile = Build(ruleText);
            compile.Success.Should().BeTrue(compile.ErrorsSummary);

            var adaptations = new PooledDictionary<string, Adaptation> { ["Fraud"] = new() { Value = value } };
            var match = compile.CompiledAssembly.GetType("ActivationRule")!.GetMethod("Match")!;

            try
            {
                return (bool)match.Invoke(null,
                [
                    new DictionaryNoBoxing<string>(), null, null, adaptations, null, null, null, null, null, null,
                    new PooledDictionary<string, double>(), null, null, TestLog.NoOp
                ])!;
            }
            catch (TargetInvocationException exception)
            {
                throw exception.InnerException!;
            }
        }

        [Theory]
        [InlineData(0.9, true)]
        [InlineData(0.2, false)]
        [InlineData(null, false)]
        public void TheNameAloneReadAsANumberWithOrNaNComparesAndIsFalseWhenSuppressed(double? value, bool expected)
        {
            Run("Matched = HttpAdaptation.Fraud.OrNaN() > 0.5", value).Should().Be(expected);
        }

        [Theory]
        [InlineData(0.9, true)]
        [InlineData(null, false)]
        public void TheNameAloneReadAsANumberWithOrZeroComparesAndIsFalseWhenSuppressed(double? value, bool expected)
        {
            Run("Matched = HttpAdaptation.Fraud.OrZero() > 0.5", value).Should().Be(expected);
        }

        [Fact]
        public void TheFormWithValueBeforeOrNaNDoesNotCompileWhichIsWhyTheDocumentationNoLongerShowsIt()
        {
            var compile = Build("Matched = HttpAdaptation.Fraud.Value.OrNaN() > 0.5");

            compile.Success.Should().BeFalse();
            compile.ErrorsSummary.Should().Contain("OrNaN");
        }

        [Fact]
        public void TheValueTokenAloneStillCompilesAndThrowsForASuppressedAdaptation()
        {
            Run("Matched = HttpAdaptation.Fraud.Value > 0.5", 0.9).Should().BeTrue();

            Action act = () => Run("Matched = HttpAdaptation.Fraud.Value > 0.5", null);

            act.Should().Throw<InvalidOperationException>();
        }
    }
}
