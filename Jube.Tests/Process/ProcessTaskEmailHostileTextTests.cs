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

using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Service.Process;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessTaskEmailHostileTextTests
    {
        private static ProcessTaskEmailer Emailer() =>
            new(null!, 1, new ProcessTaskEmailOptions(true, "https://jube.example.invalid/", (_, _, _) => true),
                TestLog.NoOp);

        [Theory]
        [InlineData("Review\r\nBcc: attacker@example.invalid")]
        [InlineData("Review\nSubject: forged")]
        [InlineData("Review\u0000\u001b[31m")]
        public void ATaskNameCannotBreakTheSubjectIntoAnotherHeader(string taskName)
        {
            var subject = ProcessTaskEmailer.Subject(ProcessTaskEmailKind.Created, taskName);

            subject.Should().NotContainAny("\r", "\n", "\u0000", "\u001b");
        }

        [Fact]
        public void ALongTaskNameIsCutInTheSubject()
        {
            ProcessTaskEmailer.Subject(ProcessTaskEmailKind.Overdue, new string('x', 5000)).Length.Should()
                .BeLessThan(200);
        }

        [Fact]
        public void EveryAuthorSuppliedTextInTheBodyIsHtmlEncoded()
        {
            var body = Emailer().Body(ProcessTaskEmailKind.Created, "<script>alert(1)</script>", "<img src=x onerror=1>",
                "\"><svg onload=1>", 7, null);

            body.Should().NotContain("<script").And.NotContain("<img").And.NotContain("<svg");
            body.Should().Contain("&lt;script&gt;").And.Contain("&lt;img").And.Contain("&lt;svg");
        }
    }
}
