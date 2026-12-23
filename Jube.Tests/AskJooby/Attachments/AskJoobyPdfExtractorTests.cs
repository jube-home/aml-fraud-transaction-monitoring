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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.AskJoobyConversation.Pdf;
using Jube.Service.AskJoobyConversation.Pdf.Exceptions;
using Jube.Service.AskJoobyConversation.Pdf.Models;
using Jube.Test.Infrastructure;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;
using UglyToad.PdfPig.Writer;
using Xunit;
using static Jube.Test.AskJooby.Attachments.AskJoobyAttachmentFixtures;

namespace Jube.Test.AskJooby.Attachments
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyPdfExtractorTests
    {
        private static readonly TimeSpan bound = TimeSpan.FromSeconds(60);

        private static Task<AskJoobyPdfExtraction> ExtractAsync(byte[] content, bool images = true)
        {
            var extractor = new AskJoobyPdfExtractor(TestLog.NoOp);

            return Task.Run(() => extractor.ExtractAsync(content, images, CancellationToken.None)).WaitAsync(bound);
        }

        private static async Task<AskJoobyPdfRefusal?> RefusalAsync(byte[] content)
        {
            try
            {
                await ExtractAsync(content);

                return null;
            }
            catch (AskJoobyPdfRefusedException ex)
            {
                return ex.Reason;
            }
        }

        private static byte[] Document(Action<PdfDocumentBuilder, PdfDocumentBuilder.AddedFont> build)
        {
            using var builder = new PdfDocumentBuilder();
            var font = builder.AddStandard14Font(Standard14Font.Helvetica);
            build(builder, font);

            return builder.Build();
        }

        private static void Paragraph(PdfPageBuilder page, PdfDocumentBuilder.AddedFont font, double top, string text)
        {
            for (var line = 0; line < 3; line++)
            {
                page.AddText($"{text} line {line}", 10, new PdfPoint(50, top - (double)line * 12), font);
            }
        }

        [Fact]
        public async Task LargeTextBecomesAHeadingAboveItsParagraphUnderThePageAsync()
        {
            var content = Document((builder, font) =>
            {
                var page = builder.AddPage(PageSize.A4);
                page.AddText("Quarterly summary", 24, new PdfPoint(50, 760), font);
                Paragraph(page, font, 640, "The body of the report continues here");
            });

            var markdown = (await ExtractAsync(content)).Markdown;

            markdown.Should().StartWith("## Page 1");
            markdown.Should().Contain("### Quarterly summary");
            markdown.IndexOf("### Quarterly", StringComparison.Ordinal).Should()
                .BeLessThan(markdown.IndexOf("The body", StringComparison.Ordinal));
        }

        [Fact]
        public async Task PagesAreHeadedInOrderAsync()
        {
            var content = Document((builder, font) =>
            {
                Paragraph(builder.AddPage(PageSize.A4), font, 700, "first");
                Paragraph(builder.AddPage(PageSize.A4), font, 700, "second");
            });

            var result = await ExtractAsync(content);

            result.Pages.Should().Be(2);
            result.Markdown.IndexOf("## Page 1", StringComparison.Ordinal).Should()
                .BeLessThan(result.Markdown.IndexOf("## Page 2", StringComparison.Ordinal));
        }

        [Fact]
        public async Task AnImageIsPlacedBetweenTheBlocksAroundItAndReturnedWithItsLabelAsync()
        {
            var content = Document((builder, font) =>
            {
                var page = builder.AddPage(PageSize.A4);
                Paragraph(page, font, 780, "above");
                page.AddPng(Png(8, 8), new PdfRectangle(50, 450, 150, 550));
                Paragraph(page, font, 300, "below");
            });

            var result = await ExtractAsync(content);

            result.Images.Should().ContainSingle().Which.Label.Should().Be("p1-1");
            result.Images[0].MediaType.Should().Be("image/png");

            var image = result.Markdown.IndexOf("[Image p1-1]", StringComparison.Ordinal);
            image.Should().BeGreaterThan(result.Markdown.IndexOf("above", StringComparison.Ordinal));
            image.Should().BeLessThan(result.Markdown.IndexOf("below", StringComparison.Ordinal));
        }

        [Fact]
        public async Task WithoutImagesNoneAreReturnedOrNamedAsync()
        {
            var content = Document((builder, font) =>
            {
                var page = builder.AddPage(PageSize.A4);
                Paragraph(page, font, 780, "above");
                page.AddPng(Png(8, 8), new PdfRectangle(50, 450, 150, 550));
            });

            var result = await ExtractAsync(content, false);

            result.Images.Should().BeEmpty();
            result.Markdown.Should().NotContain("[Image");
        }

        [Fact]
        public async Task FiftyOnePagesAreRefusedAsync()
        {
            var content = Document((builder, font) =>
            {
                for (var i = 0; i < 51; i++)
                {
                    builder.AddPage(PageSize.A4).AddText("x", 10, new PdfPoint(50, 700), font);
                }
            });

            (await RefusalAsync(content)).Should().Be(AskJoobyPdfRefusal.TooManyPages);
        }

        [Fact]
        public async Task TextBeyondTheCapIsCutAndMarkedAsync()
        {
            var line = string.Concat(Enumerable.Repeat("abcdefghi ", 1000));
            var text = string.Concat(Enumerable.Range(0, 45).Select(i => $"1 0 0 1 10 {780 - i * 17} Tm ({line}) Tj "));

            var result = await ExtractAsync(OnePagePdf(Stream(Ascii($"BT /F1 10 Tf {text}ET"))));

            result.Truncated.Should().BeTrue();
            result.Markdown.Should().Contain(AskJoobyPdfExtractor.CutMarker);
            result.Markdown.Length.Should().BeLessThanOrEqualTo(400_000 + AskJoobyPdfExtractor.CutMarker.Length + 4);
        }

        [Fact]
        public async Task AnEncryptedDocumentIsRefusedAsEncryptedAsync()
        {
            var key = new string('A', 64);
            var content = Pdf(
                [
                    Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
                    Ascii("<< /Type /Pages /Kids [] /Count 0 >>"),
                    Ascii($"<< /Filter /Standard /V 1 /R 2 /O <{key}> /U <{key}> /P -4 >>")
                ],
                "/Encrypt 3 0 R /ID [<0123456789ABCDEF> <0123456789ABCDEF>] ");

            (await RefusalAsync(content)).Should().Be(AskJoobyPdfRefusal.Encrypted);
        }

        [Fact]
        public async Task ADocumentWithNoPagesIsRefusedAsync()
        {
            var content = Pdf(
            [
                Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
                Ascii("<< /Type /Pages /Kids [] /Count 0 >>")
            ]);

            (await RefusalAsync(content)).Should().BeOneOf(AskJoobyPdfRefusal.Empty, AskJoobyPdfRefusal.Unreadable);
        }

        [Fact]
        public async Task RandomBytesAfterTheHeaderAreRefusedAsync()
        {
            var noise = new byte[4096];
            new Random(7).NextBytes(noise);

            (await RefusalAsync([.. Ascii("%PDF-1.7\n"), .. noise])).Should().Be(AskJoobyPdfRefusal.Unreadable);
        }

        [Fact]
        public async Task ATruncatedFileEndsInARefusalOrAMarkedPageAsync()
        {
            var whole = Document((builder, font) => Paragraph(builder.AddPage(PageSize.A4), font, 700, "whole"));

            foreach (var length in new[] { 12, whole.Length / 4, whole.Length / 2, whole.Length - 20 })
            {
                var act = () => RefusalAsync(whole[..length]);

                await act.Should().NotThrowAsync();
            }
        }

        [Fact]
        public Task ACrossReferenceTableThatPointsAtItselfTerminatesAsync()
        {
            var plain = OnePagePdf(Stream(Ascii("BT /F1 10 Tf 10 700 Td (loop) Tj ET")));
            var text = System.Text.Encoding.Latin1.GetString(plain);
            var offset = text.IndexOf("\nxref\n", StringComparison.Ordinal) + 1;
            var looped = text.Replace("/Root 1 0 R ", $"/Root 1 0 R /Prev {offset} ", StringComparison.Ordinal);

            var act = () => RefusalAsync(Ascii(looped));

            return act.Should().NotThrowAsync();
        }

        [Fact]
        public async Task APageTreeWithACycleTerminatesAsync()
        {
            var content = Pdf(
            [
                Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
                Ascii("<< /Type /Pages /Kids [2 0 R] /Count 1 >>")
            ]);

            (await RefusalAsync(content)).Should().NotBeNull();
        }

        [Fact]
        public Task AStreamClaimingAHugeLengthTerminatesAsync()
        {
            var content = OnePagePdf(Stream(Ascii("BT /F1 10 Tf 10 700 Td (short) Tj ET"), "", "2147483000"));

            var act = () => RefusalAsync(content);

            return act.Should().NotThrowAsync();
        }

        [Fact]
        public async Task AFlateBombIsRefusedAsync()
        {
            var bomb = Deflate(new byte[64 * 1024 * 1024]);

            var content = OnePagePdf(Stream(bomb, "/Filter /FlateDecode "));

            content.Length.Should().BeLessThan(1024 * 1024);
            (await RefusalAsync(content)).Should().Be(AskJoobyPdfRefusal.Unreadable);
        }

        [Fact]
        public Task AFormThatDrawsItselfTerminatesAsync()
        {
            var form = Stream(Ascii("/Fm Do"),
                "/Type /XObject /Subtype /Form /BBox [0 0 10 10] /Resources << /XObject << /Fm 6 0 R >> >> ");

            var content = OnePagePdf(Stream(Ascii("/Fm Do")), "/XObject << /Fm 6 0 R >> ", form);

            var act = () => RefusalAsync(content);

            return act.Should().NotThrowAsync();
        }

        [Fact]
        public async Task DeeplyNestedArraysTerminateAsync()
        {
            var nest = new string('[', 100_000) + new string(']', 100_000);

            var content = Pdf(
            [
                Ascii("<< /Type /Catalog /Pages 2 0 R >>"),
                Ascii($"<< /Type /Pages /Kids [] /Count 0 /Deep {nest} >>")
            ]);

            (await RefusalAsync(content)).Should().NotBeNull();
        }

        [Fact]
        public Task ACancelledReadStopsAsync()
        {
            var content = Document((builder, font) => Paragraph(builder.AddPage(PageSize.A4), font, 700, "x"));
            var cancelled = new CancellationToken(true);

            var act = () => new AskJoobyPdfExtractor(TestLog.NoOp).ExtractAsync(content, true, cancelled);

            return act.Should().ThrowAsync<OperationCanceledException>();
        }
    }
}