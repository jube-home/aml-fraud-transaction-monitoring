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

using System.Linq;
using FluentAssertions;
using Jube.Parser.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Parser
{
    [Trait("Category", "Unit")]
    public sealed class TokenAllowListAuditTests
    {
        private static ParsedRule Parse(string rule)
        {
            var parser = new Jube.Parser.Parser(TestLog.NoOp, []);

            return parser.Parse(new ParsedRule { ErrorSpans = [], OriginalRuleText = rule, ParsedRuleText = rule });
        }

        [Theory]
        [InlineData("Return Payload.Amount.GetType().Assembly Is Nothing", "Amount")]
        [InlineData("Return Payload_Amount", "Amount")]
        [InlineData("Return Matched.MemberwiseClone", "MemberwiseClone")]
        [InlineData("Return (((((Payload))))).GetHashCode() = 0", "GetHashCode")]
        public void ASeparatorBuiltConstructIsRefusedAtTheFirstWordOutsideTheAllowList(string rule, string firstRefused)
        {
            var errors = Parse(rule).ErrorSpans;

            errors.Should().NotBeEmpty();
            errors[0].Code.Should().Be("RestrictedToken");
            errors[0].Message.Should().Be(
                $"Line 1: Security restricted token '{firstRefused}'  has been discovered in user code.");
        }

        [Theory]
        [InlineData("Return")]
        [InlineData("Matched")]
        [InlineData("False")]
        [InlineData("true")]
        [InlineData("Payload")]
        [InlineData("Abstraction")]
        [InlineData("Activation")]
        [InlineData("ExhaustiveAdaptation")]
        [InlineData("ThresholdBreach")]
        [InlineData("HttpAdaptation")]
        [InlineData("AdvancedAnalyticsAdaptation")]
        [InlineData("Graph")]
        [InlineData("Svirfd")]
        [InlineData("Sanctions")]
        [InlineData("KVP")]
        [InlineData("List")]
        [InlineData("TTLCounter")]
        [InlineData("Contains")]
        [InlineData("StartsWith")]
        [InlineData("EndsWith")]
        [InlineData("AsString")]
        [InlineData("AsInt")]
        [InlineData("AsDouble")]
        [InlineData("AsDateTime")]
        [InlineData("AsBool")]
        [InlineData("Data")]
        [InlineData("Calculation")]
        [InlineData("Not")]
        [InlineData("AND")]
        [InlineData("OR")]
        [InlineData("GetValueOrThrow")]
        [InlineData("Value")]
        public void EveryWordOfTheConstructorsAllowListParsesWithNoInstallationTokens(string word)
        {
            Parse($"Return {word}").ErrorSpans.Should().BeEmpty();
        }

        [Fact]
        public void EveryStaticMethodNameOfTheDictionaryExtensionsIsAllowedByTheConstructorExceptEval()
        {
            var names = typeof(Jube.Dictionary.Extensions.Extensions)
                .GetMethods(System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic |
                            System.Reflection.BindingFlags.Static)
                .Select(m => m.Name).Where(n => n != "Eval").Distinct().ToArray();

            names.Should().NotBeEmpty();

            foreach (var name in names.Where(n => !n.Contains('<') && !n.Contains('.')))
            {
                Parse($"Return {name}").ErrorSpans.Should().BeEmpty($"{name} is registered by the constructor");
            }
        }

        [Fact]
        public void AWordJustOutsideTheAllowListIsRefusedWhereItsNeighbourIsAccepted()
        {
            Parse("Return Payload").ErrorSpans.Should().BeEmpty();
            Parse("Return Payloads").ErrorSpans.Select(e => e.Code).Should().Contain("RestrictedToken");
        }
    }
}
