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
using Jube.Data.Naming;
using Jube.Data.Poco;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Engine.EntityAnalysisModelInvoke.Simulation;
using Jube.Engine.GraphRecall;
using Jube.Engine.Svirfd;
using Xunit;

namespace Jube.Test.Naming
{
    [Trait("Category", "Unit")]
    public sealed class TokenNameReadTimeSitesTests
    {
        public static IEnumerable<object[]> AsciiNamesWithSpaces()
        {
            yield return ["Customer Ref"];
            yield return ["Two  Spaces"];
            yield return ["A B C D"];
            yield return ["Already_Done"];
            yield return ["Plain"];
            yield return ["Mixed Case_Name 2"];
        }

        public static IEnumerable<object[]> StoredTokens()
        {
            yield return ["Customer_Ref"];
            yield return ["_1st"];
            yield return ["date_début"];
            yield return ["तारीख"];
            yield return ["தேதி"];
            yield return ["วันที่"];
            yield return ["日付1"];
            yield return ["a__b"];
        }

        [Theory]
        [MemberData(nameof(AsciiNamesWithSpaces))]
        public void TheEscapeGivesWhatTheReplaceOfASpaceGaveForAnAsciiNameWithSpaces(string name)
        {
            TokenName.Escape(name).Should().Be(name.Replace(" ", "_"));
        }

        [Theory]
        [MemberData(nameof(StoredTokens))]
        public void ATokenIsReturnedAsTheSameInstanceAndAsWhatTheReplaceGave(string token)
        {
            var copy = new string(token.AsSpan());

            TokenName.Escape(copy).Should().BeSameAs(copy);
            TokenName.Escape(copy).Should().Be(copy.Replace(" ", "_"));
        }

        [Theory]
        [InlineData(" lead")]
        [InlineData("trail ")]
        [InlineData("a-b")]
        [InlineData("1st")]
        [InlineData("aा")]
        [InlineData("ाa")]
        [InlineData("a😀")]
        [InlineData("")]
        public void ANameThatIsNotAlreadyATokenStillTakesTheFullEscape(string name)
        {
            var escaped = TokenName.Escape(name);

            TokenName.Escape(escaped).Should().Be(escaped);

            if (name.Length > 0 && escaped != name)
            {
                escaped.Should().NotBeSameAs(name);
            }
        }

        [Fact]
        public void TheFastPathAgreesWithTheFullEscapeOverEveryShortStringOfAMixedAlphabet()
        {
            var alphabet = new[] { "a", "Z", "_", "5", " ", "-", "ा", "é", "😀", "‍" };
            var strings = new List<string> { string.Empty };
            var level = new List<string> { string.Empty };

            for (var length = 1; length <= 4; length++)
            {
                level = [.. level.SelectMany(prefix => alphabet.Select(letter => prefix + letter))];
                strings.AddRange(level);
            }

            foreach (var text in strings.Distinct())
            {
                var escaped = TokenName.Escape(text);

                TokenName.Escape(escaped).Should().Be(escaped, $"'{text}'");
                (string.IsNullOrEmpty(escaped) || System.Text.RegularExpressions.Regex.IsMatch(escaped,
                    "^" + TokenName.Grammar + "$")).Should().BeTrue($"'{text}' gave '{escaped}'");

                if (ReferenceEquals(escaped, text) && text.Length > 0)
                {
                    TokenName.IsToken(text).Should().BeTrue($"'{text}'");
                }
            }
        }

        [Theory]
        [MemberData(nameof(AsciiNamesWithSpaces))]
        [MemberData(nameof(StoredTokens))]
        public void TheGraphRecallPlanNamesTheRequestFieldAsItAlwaysDidForAsciiNamesAndStoredTokens(string field)
        {
            var plan = GraphRecallPlan.Build(
                [
                    new EntityAnalysisModelGraphRecall
                        { Id = 1, Name = "Account", RequestXPathName = field, Active = 1, Deleted = 0 }
                ],
                3);

            plan.Entities.Single().Field.Should().Be(field.Replace(" ", "_"));
        }

        [Theory]
        [MemberData(nameof(AsciiNamesWithSpaces))]
        [MemberData(nameof(StoredTokens))]
        public void TheSvirfdPlanNamesTheRequestFieldAsItAlwaysDidForAsciiNamesAndStoredTokens(string field)
        {
            var plan = SvirfdPlan.Build(
            [
                new EntityAnalysisModelSvirfd { Id = 1, Name = "IP", RequestXPathName = field, Active = 1, Deleted = 0 }
            ]);

            plan.Entities.Single().Field.Should().Be(field.Replace(" ", "_"));
        }

        [Theory]
        [MemberData(nameof(AsciiNamesWithSpaces))]
        [MemberData(nameof(StoredTokens))]
        public void TheSimulationNamesAnAbstractionAsItAlwaysDidForAsciiNamesAndStoredTokens(string name)
        {
            AbstractionSettings.FromRecord(1, name, "Key", null, 1, "d", 1, false, 0, 0).Name
                .Should().Be(name.Replace(" ", "_"));
            AbstractionSettings.FromRecord(1, null, "Key", null, 1, "d", 1, false, 0, 0).Name.Should().BeNull();
        }

        [Theory]
        [MemberData(nameof(StoredTokens))]
        [MemberData(nameof(AsciiNamesWithSpaces))]
        public void TheArchiveKeyOfAStoredTokenIsTheTokenItself(string name)
        {
            var token = TokenName.Escape(name);

            ArchiveKeyKindDescriptor.KeyOf(token).Should().Be(token);
            TokenName.Escape(token).Should().Be(ArchiveKeyKindDescriptor.KeyOf(token));
        }

        [Theory]
        [MemberData(nameof(AsciiNamesWithSpaces))]
        [MemberData(nameof(StoredTokens))]
        public void TheArchiveKeyIsTheEscapeAndWhatTheReplaceGaveForAnAsciiNameWithSpacesOrAStoredToken(string name)
        {
            ArchiveKeyKindDescriptor.KeyOf(name).Should().Be(TokenName.Escape(name));
            ArchiveKeyKindDescriptor.KeyOf(name).Should().Be(name.Replace(" ", "_"));
        }

        [Fact]
        public void
            TheArchiveKeyIsTheEscapeAndWhatTheReplaceGaveForEveryShortAsciiStringOfLettersDigitsUnderscoresAndSpaces()
        {
            var alphabet = new[] { "a", "Z", "_", "5", " " };
            var level = new List<string> { string.Empty };

            for (var length = 1; length <= 5; length++)
            {
                level = [.. level.SelectMany(prefix => alphabet.Select(letter => prefix + letter))];

                foreach (var text in level.Where(w => w.Trim() == w && !char.IsDigit(w[0])))
                {
                    ArchiveKeyKindDescriptor.KeyOf(text).Should().Be(text.Replace(" ", "_"), $"'{text}'");
                    ArchiveKeyKindDescriptor.KeyOf(text).Should().Be(TokenName.Escape(text), $"'{text}'");
                }
            }
        }

        [Fact]
        public void TheArchiveKeyOfAFixtureCaseIsTheEscapeOfIt()
        {
            var path = System.IO.Path.Combine(RuleParser.BuilderOperatorCatalogueSnapshotTests
                .VueTestsDirectory(), "..", "..", "naming", "__tests__", "tokenNameFixture.json");

            var inputs = ((Newtonsoft.Json.Linq.JArray)Newtonsoft.Json.Linq.JObject
                    .Parse(System.IO.File.ReadAllText(path))["cases"]!)
                .Select(c => c.Value<string>("input")!).Where(w => w.Length > 0 && !w.Contains('\0')).ToList();

            inputs.Should().NotBeEmpty();

            foreach (var input in inputs)
            {
                ArchiveKeyKindDescriptor.KeyOf(input).Should().Be(TokenName.Escape(input), $"'{input}'");
            }
        }

        [Theory]
        [MemberData(nameof(StoredTokens))]
        public void TheArchiveKeyOfAStoredTokenIsTheSameInstance(string token)
        {
            var copy = new string(token.AsSpan());

            ArchiveKeyKindDescriptor.KeyOf(copy).Should().BeSameAs(copy);
        }
    }
}