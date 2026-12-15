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
using Jube.Parser;
using Xunit;

namespace Jube.Test.RuleParser
{
    [Trait("Category", "Unit")]
    public sealed class RuleLanguageRejectionTests
    {
        private const int Activation = RuleParse.ActivationRule;

        public static IEnumerable<object[]> RefusedWords()
        {
            return new (string Id, string Text, string Word)[]
            {
                ("A-079", "Return Payload.Flag AndAlso True", "AndAlso"),
                ("A-080", "Return Payload.Flag OrElse True", "OrElse"),
                ("A-081", "Return Payload.Flag Xor True", "Xor"),
                ("A-082", "Return Payload.Count Mod 2 = 0", "Mod"),
                ("A-083", "Return Payload.Country Is Nothing", "Is"),
                ("A-084", "Return Payload.Country IsNot Nothing", "IsNot"),
                ("A-085", "Return Payload.Country Like \"G*\"", "Like"),
                ("A-086", "Return Payload.Amount ^ 2 > 4", "^"),
                ("A-087", "Return Payload.Count \\ 2 = 1", "\\"),
                ("A-088", "Return True : Return False", ":"),
                ("A-089", "Dim x As Integer = 1\nReturn x > 0", "Dim"),
                ("A-090", "Return New String(\"a\", 3) = \"aaa\"", "New"),
                ("A-091", "' comment\nReturn True", "'"),
                ("A-092", "Return True ' note", "'"),
                ("A-093", "REM note\nReturn True", "REM"),
                ("A-094", "Return Payload.TxnDate > #1/1/2026#", "#1"),
                ("A-099", "Return Payload.Amount > 15E+3", "15E"),
                ("A-100", "Return Payload.Amount > 1e-7", "1e"),
                ("A-101", "Return Payload.Amount > 100D", "100D"),
                ("A-102", "Return Payload.Count = &H1F", "H1F")
            }.Select(c => new object[] { c.Id, c.Text, c.Word });
        }

        public static IEnumerable<object[]> OddWhitespace()
        {
            return new (string Id, string Text)[]
            {
                ("A-095", "If Payload.Amount > 1 Then\n\tReturn True\nEnd If"),
                ("A-096", "Return Payload.Amount > 1"),
                ("A-097", "Return Payload.Amount​ > 1"),
                ("A-098", "﻿Return Payload.Amount > 1")
            }.Select(c => new object[] { c.Id, c.Text });
        }

        public static IEnumerable<object[]> OptionStrict()
        {
            return new (string Id, int Type, string Text)[]
            {
                ("A-103", Activation, "Return Payload.Flag = \"true\""),
                ("A-104", Activation, "Return Payload.Country = 1"),
                ("A-105", Activation, "Return Payload.TxnDate > \"2026-01-01\""),
                ("A-106", Activation, "Return 1 < Payload.Amount < 10"),
                ("A-107", Activation, "Matched = Payload.Country"),
                ("A-108", Activation, "Return 1"),
                ("A-109", RuleParse.AbstractionCalculation, "Matched = \"x\"")
            }.Select(c => new object[] { c.Id, c.Type, c.Text });
        }

        public static IEnumerable<object[]> UnknownNames()
        {
            return new (string Id, string Text, string Reference, string Noun)[]
            {
                ("A-111", "Return Payload.Amont > 1", "Payload.Amont", "Request XPath does not exist for Amont"),
                ("A-112", "Return Payload.amount > 1", "Payload.amount", "Request XPath does not exist for amount"),
                ("A-113", "Return List.Nope.Contains(Payload.Country)", "List.Nope", "List does not exist for Nope"),
                ("A-114", "Return Abstraction.Nope > 1", "Abstraction.Nope", "Abstraction does not exist for Nope"),
                ("A-115", "Return TTLCounter.Nope > 1", "TTLCounter.Nope", "TTL Counter does not exist for Nope"),
                ("A-116", "Return Sanction.Nope > 1", "Sanction.Nope", "Sanction does not exist for Nope"),
                ("A-116b", "Return AbstractionCalculation.Nope > 1", "AbstractionCalculation.Nope",
                    "Abstraction calculation does not exist for Nope"),
                ("A-116c", "Return HttpAdaptation.Nope > 1", "HttpAdaptation.Nope",
                    "HTTP adaptation does not exist for Nope"),
                ("A-116d", "Return ExhaustiveAdaptation.Nope > 1", "ExhaustiveAdaptation.Nope",
                    "Exhaustive adaptation does not exist for Nope"),
                ("A-116e", "Return AdvancedAnalyticsAdaptation.Nope > 1", "AdvancedAnalyticsAdaptation.Nope",
                    "Advanced analytics adaptation does not exist for Nope"),
                ("A-116f", "Return ThresholdBreach.Nope", "ThresholdBreach.Nope",
                    "Score does not exist for Nope"),
                ("A-116g", "Return Dictionary.Nope > 1", "Dictionary.Nope", "Dictionary does not exist for Nope")
            }.Select(c => new object[] { c.Id, c.Text, c.Reference, c.Noun });
        }

        public static IEnumerable<object[]> Structures()
        {
            return new (string Id, string Text)[]
            {
                ("A-117", "If Payload.Amount > 1 Then\n  Return True"),
                ("A-118", "If Payload.Amount > 1 Then\n  Return True\nEnd If\nEnd If"),
                ("A-119", "Else\n  Return True"),
                ("A-120", "Case 1\n  Return True"),
                ("A-120b", "Return Payload.Country = \"abc"),
                ("A-120c", "Return Payload.Amount > 1 AND _")
            }.Select(c => new object[] { c.Id, c.Text });
        }

        public static IEnumerable<object[]> DanglingReferences()
        {
            return new (string Id, string Text)[]
            {
                ("A-121", "Return Payload."),
                ("A-122", "Return Payload"),
                ("A-123", "Return Payload..Amount > 1")
            }.Select(c => new object[] { c.Id, c.Text });
        }

        [Theory]
        [MemberData(nameof(RefusedWords))]
        public void AVisualBasicWordOutsideTheRuleLanguageIsRefusedWhereItIsWritten(string id, string text,
            string word)
        {
            var result = RuleLanguageRunner.Parse(text, Activation);

            result.Compiled.Should().BeFalse(id);

            var refused = result.ErrorSpans.Where(e => e.Code == Jube.Parser.Parser.RestrictedTokenCode).ToList();
            refused.Should().NotBeEmpty(id);
            refused.Should().Contain(e => e.Message.Contains("'" + word), id);

            var span = refused.First(e => e.Message.Contains("'" + word));
            var line = text.Split('\n')[span.Line];

            span.Column.Should().NotBeNull(id);
            line[span.Column!.Value..span.EndColumn!.Value].Should().StartWith(word, id);
        }

        [Theory]
        [MemberData(nameof(OddWhitespace))]
        public void TabsAndInvisibleSpacesAreRefusedByTheServer(string id, string text)
        {
            var result = RuleLanguageRunner.Parse(text, Activation);

            result.Compiled.Should().BeFalse(id);
            result.ErrorSpans.Should().NotBeEmpty(id);
        }

        [Theory]
        [MemberData(nameof(OptionStrict))]
        public void AnImplicitConversionIsRefusedByOptionStrict(string id, int type, string text)
        {
            var result = RuleLanguageRunner.Parse(text, type);

            result.Compiled.Should().BeFalse(id);
            result.Message.Should().Contain("Option Strict On", id);
            result.ErrorSpans.Should().OnlyContain(e => e.Line >= 0 && e.Line < text.Split('\n').Length, id);
        }

        [Fact]
        public void AnIntegerFieldComparedWithADecimalWidensAndCompiles()
        {
            RuleLanguageRunner.Parse("Return Payload.Count = 1.5", Activation).Compiled.Should().BeTrue("A-110");
        }

        [Theory]
        [MemberData(nameof(UnknownNames))]
        public void AnUnknownNameIsOneProblemNamedForItsRoot(string id, string text, string reference,
            string message)
        {
            var result = RuleLanguageRunner.Parse(text, Activation);

            result.Compiled.Should().BeFalse(id);
            result.ErrorSpans.Should().ContainSingle(id).Which.Message.Should().Be("Line 1: " + message + ".", id);

            var span = result.ErrorSpans[0];
            text[span.Column!.Value..span.EndColumn!.Value].Should().Be(reference, id);
        }

        [Theory]
        [MemberData(nameof(Structures))]
        public void AStructuralMistakeIsReportedOnALineTheWriterWrote(string id, string text)
        {
            var result = RuleLanguageRunner.Parse(text, Activation);
            var lines = text.Split('\n').Length;

            result.Compiled.Should().BeFalse(id);
            result.ErrorSpans.Should().NotBeEmpty(id);
            result.ErrorSpans.Should().OnlyContain(e => e.Line >= 0 && e.Line < lines, id);
            result.ErrorSpans.Should()
                .NotContain(e => e.Message.StartsWith("Line -") || e.Message.StartsWith("Line 0:"), id);
        }

        [Theory]
        [MemberData(nameof(DanglingReferences))]
        public void ADanglingReferenceIsRefused(string id, string text)
        {
            var result = RuleLanguageRunner.Parse(text, Activation);

            result.Compiled.Should().BeFalse(id);
            result.ErrorSpans.Should().NotBeEmpty(id);
            result.ErrorSpans.Should().OnlyContain(e => e.Line == 0, id);
        }

        [Theory]
        [InlineData("A-124", "", "NeverAnswers")]
        [InlineData("A-125", "   \n  \n", "NeverAnswers")]
        [InlineData("A-126", "Payload.Amount > 100", "ResultDiscarded")]
        public void ARuleThatGivesNoAnswerIsRefusedWithItsContractCode(string id, string text, string code)
        {
            var result = RuleLanguageRunner.Parse(text, Activation);

            result.Compiled.Should().BeFalse(id);
            result.ErrorSpans.Should().Contain(e => e.Code == code, id);
        }
    }
}