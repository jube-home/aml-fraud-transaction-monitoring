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
using System.Linq;
using FluentAssertions;
using Jube.Schema.Diagrams;
using Xunit;

namespace Jube.Test.Schema.Diagrams
{
    [Trait("Category", "Unit")]
    public sealed class MermaidIdentifierTests
    {
        private static readonly string[] hostile =
        [
            "Case", "case", "CASE", "My Table", "my_table", "select", "PK", "erDiagram", "class", "Graph", "a\"b",
            "a'b",
            "1stTable", "", "élève", "table-with-dash", "a b", "a_b", "HAProxy", "HaProxy", "haproxy",
            "Foo_2", "Foo", "foo", new('x', 200), new string('x', 200) + "y", new('x', 63)
        ];

        [Fact]
        public void EveryEntityNameIsAPlainIdentifierWhateverTheTableIsCalled()
        {
            var names = ErdNames.For(hostile);

            foreach (var table in hostile)
            {
                names.Id(table).Should().MatchRegex("^[A-Za-z_][A-Za-z0-9_]*$", $"the table [{table}]");
                names.Id(table).Length.Should().BeLessThanOrEqualTo(MermaidIdentifiers.MaximumLength);
            }
        }

        [Fact]
        public void NoTwoTablesShareAnEntityNameEvenWhenTheyDifferOnlyByCaseOrSanitiseToTheSameText()
        {
            var names = ErdNames.For(hostile);
            var ids = hostile.Distinct().Select(names.Id).ToList();

            ids.Select(i => i.ToLowerInvariant()).Distinct().Should().HaveCount(ids.Count);
        }

        [Fact]
        public void TheMappingDoesNotDependOnTheOrderTheTablesAreGivenIn()
        {
            var forward = ErdNames.For(hostile);
            var backward = ErdNames.For(hostile.Reverse());

            foreach (var table in hostile)
            {
                backward.Id(table).Should().Be(forward.Id(table));
            }
        }

        [Fact]
        public void AValidNameIsKeptAsItIsAndTheFirstOfTwoNamesThatDifferOnlyByCaseKeepsItsName()
        {
            var names = ErdNames.For(["HAProxy", "HaProxy", "Plain"]);

            names.Id("Plain").Should().Be("Plain");
            names.Id("HAProxy").Should().Be("HAProxy");
            names.Id("HaProxy").Should().Be("HaProxy_2");
            names.IsSameAsTable("HaProxy").Should().BeFalse();
        }

        [Theory]
        [InlineData("PK")]
        [InlineData("erDiagram")]
        [InlineData("class")]
        [InlineData("to")]
        [InlineData("style")]
        public void AReservedWordIsNeverUsedAsAnEntityName(string word)
        {
            ErdNames.For([word]).Id(word).Should().Be(word + "_t");
        }

        [Fact]
        public void ANameStartingWithADigitOrHoldingSpacesAndQuotesIsMadeSafe()
        {
            MermaidIdentifiers.Entity("1st table").Should().Be("T_1st_table");
            MermaidIdentifiers.Entity("a\"b").Should().Be("a_b");
            MermaidIdentifiers.Entity(string.Empty).Should().Be("T_");
        }

        [Fact]
        public void ATooLongNameIsShortenedWithADigestSoTwoLongNamesWithTheSameStartStayDistinct()
        {
            var one = MermaidIdentifiers.Entity(new string('x', 200));
            var two = MermaidIdentifiers.Entity(new string('x', 200) + "y");

            one.Length.Should().Be(MermaidIdentifiers.MaximumLength);
            two.Length.Should().Be(MermaidIdentifiers.MaximumLength);
            one.Should().NotBe(two);
        }

        [Fact]
        public void AnAttributeNameWithOddCharactersIsMadeSafeAndALabelCannotCloseItsOwnQuotes()
        {
            MermaidIdentifiers.Attribute("a b-c").Should().Be("a_b_c");
            MermaidIdentifiers.Attribute("9lives").Should().Be("c_9lives");
            MermaidIdentifiers.Quoted("say \"hi\"\nnow").Should().Be("say 'hi' now");
        }

        [Fact]
        public void TheSameNamesGiveTheSameMappingEveryTime()
        {
            var one = hostile.Select(h => ErdNames.For(hostile).Id(h));
            var two = hostile.Select(h => ErdNames.For(hostile).Id(h));

            one.Should().Equal(two);
        }

        [Fact]
        public void AnEmptyTableListGivesAnEmptyMappingThatThrowsForAnUnknownTable()
        {
            var names = ErdNames.For([]);

            names.Contains("Nothing").Should().BeFalse();
            ((Action)(() => names.Id("Nothing"))).Should().Throw<System.Collections.Generic.KeyNotFoundException>();
        }
    }
}