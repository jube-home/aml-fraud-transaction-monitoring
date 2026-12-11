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
using Jube.Service.AskJoobyConversation;
using Jube.Service.AskJoobyConversation.Models;
using Xunit;
using static Jube.Test.AskJooby.Attachments.AskJoobyAttachmentFixtures;

namespace Jube.Test.AskJooby.Attachments
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyAttachmentTypePolicyTests
    {
        [Theory]
        [InlineData("a.txt")]
        [InlineData("a.md")]
        [InlineData("a.CSV")]
        [InlineData("a.json")]
        [InlineData("a.log")]
        public void TextExtensionsHoldingTextAreAccepted(string name)
        {
            AskJoobyAttachmentTypePolicy.Decide(name, Ascii("a,b\n1,2\n"))
                .Should().Be(new AskJoobyContentType(AskJoobyContentKind.Text, "text/plain"));
        }

        [Fact]
        public void APdfIsAccepted()
        {
            AskJoobyAttachmentTypePolicy.Decide("a.pdf", Ascii("%PDF-1.7\nbody"))!.MediaType
                .Should().Be("application/pdf");
        }

        [Fact]
        public void EachImageIsAcceptedAndTypedByItsContent()
        {
            AskJoobyAttachmentTypePolicy.Decide("a.png", Png(2, 2))!.MediaType.Should().Be("image/png");
            AskJoobyAttachmentTypePolicy.Decide("a.jpg", Jpeg(2, 2))!.MediaType.Should().Be("image/jpeg");
            AskJoobyAttachmentTypePolicy.Decide("a.JPEG", Jpeg(2, 2))!.MediaType.Should().Be("image/jpeg");
            AskJoobyAttachmentTypePolicy.Decide("a.gif", Gif(2, 2))!.MediaType.Should().Be("image/gif");
            AskJoobyAttachmentTypePolicy.Decide("a.webp", Webp(2, 2))!.MediaType.Should().Be("image/webp");
        }

        [Theory]
        [InlineData("a.png", "%PDF-1.7\nbody")]
        [InlineData("a.pdf", "<!doctype html><html><body>x</body></html>")]
        [InlineData("a.txt", "MZ\u0090\0\u0003")]
        [InlineData("a.jpg", "<svg xmlns=\"http://www.w3.org/2000/svg\"/>")]
        [InlineData("a.svg", "<svg xmlns=\"http://www.w3.org/2000/svg\"/>")]
        [InlineData("a.html", "<html></html>")]
        [InlineData("a", "plain")]
        [InlineData("a.pdf.exe", "%PDF-1.7\nbody")]
        [InlineData("a.pdf", "%PDF-1.7\n<html><script>alert(1)</script></html>")]
        [InlineData("a.txt", "<script>alert(1)</script>")]
        [InlineData("a.txt", "PK\u0003\u0004zip")]
        [InlineData("a.docx", "PK\u0003\u0004zip")]
        [InlineData("a.gif", "GIF89a<script>alert(1)</script>")]
        [InlineData("a.png", "")]
        public void AnyDisagreementOrOtherTypeIsRefused(string name, string content)
        {
            AskJoobyAttachmentTypePolicy.Decide(name, Ascii(content)).Should().BeNull();
        }

        [Fact]
        public void OnlyRasterImagesAreServedInline()
        {
            AskJoobyFileDisposition.IsInline("image/png").Should().BeTrue();
            AskJoobyFileDisposition.IsInline("image/jpeg").Should().BeTrue();
            AskJoobyFileDisposition.IsInline("image/gif").Should().BeTrue();
            AskJoobyFileDisposition.IsInline("image/webp").Should().BeTrue();
        }

        [Theory]
        [InlineData("application/pdf")]
        [InlineData("image/svg+xml")]
        [InlineData("text/html")]
        [InlineData("text/plain")]
        [InlineData("application/octet-stream")]
        [InlineData("image/bmp")]
        [InlineData(null)]
        public void EverythingElseIsADownload(string? mediaType)
        {
            AskJoobyFileDisposition.IsInline(mediaType).Should().BeFalse();
        }

        [Fact]
        public void AChildNameStaysWithinTheColumn()
        {
            var name = AskJoobyAttachmentNames.Child(new string('a', 255), ".p1-1", ".png");

            name.Should().HaveLength(255).And.EndWith(".p1-1.png");
        }
    }
}
