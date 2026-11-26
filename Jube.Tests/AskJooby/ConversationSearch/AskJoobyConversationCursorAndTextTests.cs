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
using FluentAssertions;
using Jube.Data.Query.ListAskJoobyConversationsQuery;
using Jube.Service.AskJoobyConversation;
using Xunit;
using Jube.Data.Helpers;

namespace Jube.Test.AskJooby.ConversationSearch
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyConversationCursorAndTextTests
    {
        [Fact]
        public void ACursorReadsBackTheDateToTheTickAndTheId()
        {
            var date = new DateTime(2026, 11, 23, 9, 30, 15, DateTimeKind.Unspecified).AddTicks(1234560);

            var cursor = AskJoobyConversationCursor.Format(date, 4321);

            AskJoobyConversationCursor.TryParse(cursor, out var readDate, out var readId).Should().BeTrue();
            readDate.Should().Be(date);
            readId.Should().Be(4321);
            cursor.Should().MatchRegex("^[A-Za-z0-9_-]+$");
        }

        [Theory]
        [InlineData("")]
        [InlineData("not a cursor")]
        [InlineData("AAAA")]
        [InlineData("MTIzNDU")]
        [InlineData("MTIzOjA")]
        [InlineData("LTU6NQ")]
        [InlineData("MTIzOjQ1OjY")]
        [InlineData("'; DROP TABLE \"AskJoobyConversation\"; --")]
        public void AnythingTheListDidNotGiveOutIsRefused(string cursor)
        {
            AskJoobyConversationCursor.TryParse(cursor, out _, out _).Should().BeFalse();
        }

        [Fact]
        public void ACursorLongerThanTheLimitIsRefused()
        {
            AskJoobyConversationCursor.TryParse(new string('A', AskJoobyConversationCursor.MaximumCharacters + 1), out _,
                out _).Should().BeFalse();
        }

        [Theory]
        [InlineData("fraud", "fraud:*")]
        [InlineData("  Fraud   RING ", "fraud & ring:*")]
        [InlineData("a'b | c & !d:*", "a & b & c & d:*")]
        [InlineData("card-not-present", "card & not & present:*")]
        [InlineData("żubr", "żubr:*")]
        [InlineData("", "")]
        [InlineData("?!'\\ --", "")]
        public void SearchTextBecomesWordsJoinedWithAPrefixOnTheLast(string text, string expected)
        {
            AskJoobyConversationSearchText.ToPrefixQuery(text).Should().Be(expected);
        }

        [Fact]
        public void WordsAndCharactersBeyondTheLimitsAreDropped()
        {
            var query = AskJoobyConversationSearchText.ToPrefixQuery(
                "one two three four five six seven eight nine ten " + new string('x', 100));

            query.Should().Be("one & two & three & four & five & six & seven & eight:*");

            AskJoobyConversationSearchText.ToPrefixQuery(new string('x', 100)).Should()
                .Be(new string('x', AskJoobyConversationSearchText.MaximumWordCharacters) + ":*");
        }
    }
}
