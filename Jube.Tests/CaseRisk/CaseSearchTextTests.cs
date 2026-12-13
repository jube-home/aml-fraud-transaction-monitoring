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
using Jube.Service.Query.CaseSearch;
using Jube.Service.Query.CaseSearch.Models;
using Xunit;

namespace Jube.Test.CaseRisk
{
    [Trait("Category", "Unit")]
    public sealed class CaseSearchTextTests
    {
        [Fact]
        public void PlainTextStaysAFreeTextSearchOfTheCaseKeyValue()
        {
            var query = CaseSearchText.Parse("john smith");

            query.FreeText.Should().Be("john smith");
            query.Terms.Should().BeEmpty();
        }

        [Fact]
        public void AColonMakesAContainsTermAndAnEqualsSignMakesAnExactOne()
        {
            var query = CaseSearchText.Parse("AccountId:ACC-1 BillingCountry=GB");

            query.FreeText.Should().BeEmpty();
            query.Terms.Should().Equal(new CaseSearchTerm("AccountId", false, "ACC-1"),
                new CaseSearchTerm("BillingCountry", true, "GB"));
        }

        [Fact]
        public void ATermAndFreeTextCanBeMixedInAnyOrder()
        {
            var query = CaseSearchText.Parse("ACC Channel:web 1");

            query.FreeText.Should().Be("ACC 1");
            query.Terms.Should().Equal(new CaseSearchTerm("Channel", false, "web"));
        }

        [Fact]
        public void AQuotedValueKeepsItsSpacesAndTheQuotesAreDropped()
        {
            CaseSearchText.Parse("Name:\"john smith\"").Terms.Should()
                .Equal(new CaseSearchTerm("Name", false, "john smith"));
        }

        [Theory]
        [InlineData(":value")]
        [InlineData("field:")]
        [InlineData("field=")]
        public void ATermWithoutAFieldOrAValueIsOnlyText(string text)
        {
            var query = CaseSearchText.Parse(text);

            query.Terms.Should().BeEmpty();
            query.FreeText.Should().Be(text);
        }

        [Fact]
        public void OnlyTheFirstTermsCountAndTheRestFallBackToText()
        {
            var text = string.Join(' ', Enumerable.Range(1, CaseSearchText.MaxTerms + 2).Select(i => "f" + i + ":v"));
            var query = CaseSearchText.Parse(text);

            query.Terms.Should().HaveCount(CaseSearchText.MaxTerms);
            query.FreeText.Should().Be("f7:v f8:v");
        }

        [Fact]
        public void WildcardsInAValueAreEscapedAndAValueIsCappedInLength()
        {
            CaseSearchText.Contains("100%_a\\b").Should().Be("%100\\%\\_a\\\\b%");
            CaseSearchText.Parse("f:" + new string('x', 500)).Terms[0].Value.Should()
                .HaveLength(CaseSearchText.MaxValueLength);
        }

        [Fact]
        public void TheConditionNeverCarriesTheFieldOrTheValueAsSqlText()
        {
            foreach (var exact in new[] { false, true })
            {
                var tokens = new List<object> { "scope" };
                var sql = CaseSearchText.Condition(new CaseSearchTerm("x'; drop table \"Case\"", exact, "v'; --"),
                    tokens);

                sql.Should().Contain("@2").And.Contain("@3").And.NotContain("drop").And.NotContain("x'")
                    .And.NotContain("v'");
                tokens.Should().Contain("x'; drop table \"Case\"");
            }
        }

        [Fact]
        public void AnExactTermOnANumberOrABooleanAlsoMatchesTheNumberOrBooleanStoredInThePayload()
        {
            var number = new List<object>();
            CaseSearchText.Condition(new CaseSearchTerm("AmountEUR", true, "5873.05"), number);

            number.Should().Contain("{\"payload\":{\"AmountEUR\":\"5873.05\"}}")
                .And.Contain("{\"payload\":{\"AmountEUR\":5873.05}}");

            var flag = new List<object>();
            CaseSearchText.Condition(new CaseSearchTerm("Flagged", true, "true"), flag);

            flag.Should().Contain("{\"payload\":{\"Flagged\":true}}");

            var text = new List<object>();
            CaseSearchText.Condition(new CaseSearchTerm("Name", true, "ann"), text);

            text.Should().HaveCount(3).And.NotContain(t => t.ToString()!.Contains("\"Name\":ann"));
        }

        [Theory]
        [InlineData("2001:db8::1")]
        [InlineData("00:1A:2B:3C:4D:5E")]
        [InlineData("ID:123")]
        public void AWordOfAnUnknownFieldIsAlsoMatchedWholeAgainstTheCaseKeyValue(string word)
        {
            var term = CaseSearchText.Parse(word).Terms.Should().ContainSingle().Which;
            var known = new[] { "BillingCountry", "AccountId" };

            CaseSearchText.IsKnown(term, known).Should().BeFalse();

            var tokens = new List<object>();
            var sql = CaseSearchText.Condition(term, tokens, true);

            sql.Should().Contain("\"CaseKeyValue\" ilike");
            tokens.Should().Contain(CaseSearchText.Contains(word));
        }

        [Fact]
        public void AKnownFieldTermIsNotAlsoMatchedAsLiteralText()
        {
            var term = CaseSearchText.Parse("AccountId:ACC-1").Terms.Single();
            var tokens = new List<object>();

            CaseSearchText.IsKnown(term, ["accountid"]).Should().BeTrue();
            CaseSearchText.Condition(term, tokens, false).Should().Be(CaseSearchText.Condition(term, []));
            tokens.Should().NotContain(CaseSearchText.Contains("AccountId:ACC-1"));
        }

        [Fact]
        public void AFieldNameTakesTheCapitalsOfTheWorkflowFieldAndAnUnknownOneIsLeftAsTyped()
        {
            var known = new[] { "BillingCountry", "AccountId" };

            CaseSearchText.Named(new CaseSearchTerm("billingcountry", false, "x"), known).Field.Should()
                .Be("BillingCountry");
            CaseSearchText.Named(new CaseSearchTerm("Other", false, "x"), known).Field.Should().Be("Other");
        }
    }
}