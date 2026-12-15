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

using System.Globalization;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessTaskEmailHostileTextTests
    {
        private static ProcessTaskEmailer Emailer(string culture = "en") =>
            new(null!, 1, new ProcessTaskEmailOptions(true, "https://jube.example.invalid/", (_, _, _) => true),
                TestLog.NoOp, CultureInfo.GetCultureInfo(culture));

        [Theory]
        [InlineData("Review\r\nBcc: attacker@example.invalid")]
        [InlineData("Review\nSubject: forged")]
        [InlineData("Review\0\e[31m")]
        public void ATaskNameCannotBreakTheSubjectIntoAnotherHeader(string taskName)
        {
            var subject = Emailer().Subject(ProcessTaskEmailKind.Created, taskName);

            subject.Should().NotContainAny("\r", "\n", "\0", "\e");
        }

        [Theory]
        [InlineData("en")]
        [InlineData("pl")]
        [InlineData("ar")]
        [InlineData("ka")]
        [InlineData("id")]
        [InlineData("sv")]
        [InlineData("ur")]
        [InlineData("hi")]
        [InlineData("fr")]
        [InlineData("es")]
        public void TheSubjectAndBodyInEveryLanguageStayFlatAndEncoded(string culture)
        {
            var emailer = Emailer(culture);

            emailer.Subject(ProcessTaskEmailKind.Overdue, "Review\r\nBcc: attacker@example.invalid")
                .Should().NotContainAny("\r", "\n");

            var body = emailer.Body(ProcessTaskEmailKind.Overdue, "<script>alert(1)</script>", "<img src=x onerror=1>",
                "\"><svg onload=1>", 7, null);

            body.Should().NotContain("<script").And.NotContain("<img").And.NotContain("<svg");
            body.Should().Contain("&lt;script&gt;").And.Contain("&lt;img").And.Contain("&lt;svg");
        }

        [Fact]
        public void ALongTaskNameIsCutInTheSubject()
        {
            Emailer().Subject(ProcessTaskEmailKind.Overdue, new string('x', 5000)).Length.Should()
                .BeLessThan(200);
        }

        [Fact]
        public void EveryAuthorSuppliedTextInTheBodyIsHtmlEncoded()
        {
            var body = Emailer().Body(ProcessTaskEmailKind.Created, "<script>alert(1)</script>",
                "<img src=x onerror=1>",
                "\"><svg onload=1>", 7, null);

            body.Should().NotContain("<script").And.NotContain("<img").And.NotContain("<svg");
            body.Should().Contain("&lt;script&gt;").And.Contain("&lt;img").And.Contain("&lt;svg");
        }
    }
}