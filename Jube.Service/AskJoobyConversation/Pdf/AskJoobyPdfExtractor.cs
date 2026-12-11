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
using System.Text;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.AskJoobyConversation.Pdf.Exceptions;
using Jube.Service.AskJoobyConversation.Pdf.Interfaces;
using Jube.Service.AskJoobyConversation.Pdf.Models;
using log4net;
using UglyToad.PdfPig;
using UglyToad.PdfPig.Content;
using UglyToad.PdfPig.DocumentLayoutAnalysis.PageSegmenter;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;
using UglyToad.PdfPig.Exceptions;
using UglyToad.PdfPig.Tokens;

namespace Jube.Service.AskJoobyConversation.Pdf
{
    public sealed class AskJoobyPdfExtractor(ILog? log = null) : IAskJoobyPdfExtractor
    {
        public const string CutMarker = "[Text cut here: the document is longer than the limit]";

        private const int MaxStackDepth = 256;

        private const int MaxLayoutWords = 5000;

        private const int MaxHeadingCharacters = 120;

        private const double HeadingScale = 1.25;

        private readonly ILog log = log ?? LogManager.GetLogger(typeof(AskJoobyPdfExtractor));

        public Task<AskJoobyPdfExtraction> ExtractAsync(byte[] content, bool includeImages, CancellationToken token)
        {
            return Task.FromResult(Extract(content, includeImages, token));
        }

        private AskJoobyPdfExtraction Extract(byte[] content, bool includeImages, CancellationToken token)
        {
            var budget = new AskJoobyPdfDecodeBudget(AskJoobyPdfDecodeBudget.DefaultPerStreamBytes,
                AskJoobyPdfDecodeBudget.DefaultPerImageBytes, AskJoobyPdfDecodeBudget.DefaultTotalBytes);

            try
            {
                return Read(content, includeImages, budget, token);
            }
            catch (AskJoobyPdfRefusedException)
            {
                throw;
            }
            catch (OperationCanceledException)
            {
                throw;
            }
            catch (PdfDocumentEncryptedException ex)
            {
                throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.Encrypted, ex);
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyPdfExtractor: could not read a PDF: {ex.GetType().Name}: {ex.Message}");

                throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.Unreadable, ex);
            }
        }

        private AskJoobyPdfExtraction Read(byte[] content, bool includeImages, AskJoobyPdfDecodeBudget budget,
            CancellationToken token)
        {
            using var document = PdfDocument.Open(content, new ParsingOptions
            {
                UseLenientParsing = true,
                SkipMissingFonts = true,
                MaxStackDepth = MaxStackDepth,
                FilterProvider = new AskJoobyPdfBoundedFilterProvider(budget)
            });

            if (document.IsEncrypted)
            {
                throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.Encrypted);
            }

            var pages = document.NumberOfPages;

            switch (pages)
            {
                case > AskJoobyAttachmentLimits.PdfPages:
                    throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.TooManyPages);
                case <= 0:
                    throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.Empty);
            }

            var markdown = new StringBuilder();
            var images = new List<AskJoobyPdfImage>();
            var truncated = false;
            var hasText = false;

            for (var number = 1; number <= pages && !truncated; number++)
            {
                token.ThrowIfCancellationRequested();

                truncated = !Append(markdown, $"## Page {number.ToString(CultureInfo.InvariantCulture)}");

                try
                {
                    var page = document.GetPage(number);

                    foreach (var (text, isText) in PageLines(page, number, includeImages, images, token))
                    {
                        if (truncated)
                        {
                            break;
                        }

                        hasText |= isText;
                        truncated = !Append(markdown, text);
                    }
                }
                catch (Exception ex) when (ex is not (OutOfMemoryException or OperationCanceledException))
                {
                    log.Warn($"AskJoobyPdfExtractor: page {number} could not be read: {ex.GetType().Name}: " +
                             ex.Message);

                    truncated = !Append(markdown,
                        $"[Page {number.ToString(CultureInfo.InvariantCulture)} could not be read]");
                }
            }

            if (truncated)
            {
                markdown.AppendLine(CutMarker);
            }

            if (budget.Exceeded)
            {
                throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.Unreadable);
            }

            if (!hasText && images.Count == 0)
            {
                throw new AskJoobyPdfRefusedException(AskJoobyPdfRefusal.Empty);
            }

            return new AskJoobyPdfExtraction(markdown.ToString().TrimEnd() + "\n", images, pages, truncated);
        }

        private static bool Append(StringBuilder markdown, string block)
        {
            var room = AskJoobyAttachmentLimits.PdfCharacters - markdown.Length;

            if (block.Length + 2 <= room)
            {
                markdown.Append(block).Append("\n\n");

                return true;
            }

            if (room > 2)
            {
                markdown.Append(block, 0, Math.Min(block.Length, room - 2)).Append("\n\n");
            }

            return false;
        }

        private IEnumerable<(string Text, bool IsText)> PageLines(Page page, int number, bool includeImages,
            List<AskJoobyPdfImage> images, CancellationToken token)
        {
            var placed = includeImages
                ? LiftImages(page, number, images, token)
                : [];

            var blocks = TextBlocks(page, number);

            return
            [
                .. blocks.Select(block => (block.Top, block.Left, block.Text, block.IsText))
                    .Concat(placed.Select(image => (image.Top, image.Left, Text: $"[Image {image.Label}]",
                        IsText: false)))
                    .OrderByDescending(entry => entry.Top)
                    .ThenBy(entry => entry.Left)
                    .Select(entry => (entry.Text, entry.IsText))
            ];
        }

        private IReadOnlyList<(double Top, double Left, string Text, bool IsText)> TextBlocks(Page page, int number)
        {
            try
            {
                var letters = page.Letters;

                if (letters.Count == 0)
                {
                    return [];
                }

                var words = page.GetWords().Where(w => !string.IsNullOrWhiteSpace(w.Text)).ToList();

                if (words.Count > MaxLayoutWords)
                {
                    return PlainText(page);
                }

                var median = Median(letters.Select(l => l.PointSize));

                var segmenter = new DocstrumBoundingBoxes(new DocstrumBoundingBoxes.DocstrumBoundingBoxesOptions
                {
                    MaxDegreeOfParallelism = 1
                });

                return
                [
                    .. segmenter.GetBlocks(words)
                        .Select(block =>
                        {
                            var text = string.Join(" ",
                                block.TextLines.Select(line => line.Text.Trim())).Trim();

                            var size = Median(block.TextLines.SelectMany(line => line.Words)
                                .SelectMany(word => word.Letters).Select(l => l.PointSize));

                            if (median > 0 && size >= median * HeadingScale && text.Length <= MaxHeadingCharacters)
                            {
                                text = "### " + text;
                            }

                            return (block.BoundingBox.Top, block.BoundingBox.Left, Text: text, IsText: true);
                        })
                        .Where(block => block.Text.Length > 0)
                ];
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyPdfExtractor: layout of page {number} failed: {ex.GetType().Name}: {ex.Message}");

                return PlainText(page);
            }
        }

        private static IReadOnlyList<(double Top, double Left, string Text, bool IsText)> PlainText(Page page)
        {
            var text = ContentOrderTextExtractor.GetText(page).Trim();

            return text.Length == 0 ? [] : [(double.MaxValue, 0d, text, true)];
        }

        private static double Median(IEnumerable<double> values)
        {
            var sorted = values.OrderBy(v => v).ToList();

            return sorted.Count == 0 ? 0 : sorted[sorted.Count / 2];
        }

        private List<(double Top, double Left, string Label)> LiftImages(Page page, int number,
            List<AskJoobyPdfImage> images, CancellationToken token)
        {
            var placed = new List<(double Top, double Left, string Label)>();

            if (images.Count >= AskJoobyAttachmentLimits.PdfImages)
            {
                return placed;
            }

            try
            {
                foreach (var image in page.GetImages())
                {
                    token.ThrowIfCancellationRequested();

                    if (images.Count >= AskJoobyAttachmentLimits.PdfImages)
                    {
                        break;
                    }

                    if (!TryLift(image, out var bytes, out var mediaType))
                    {
                        continue;
                    }

                    var label = string.Create(CultureInfo.InvariantCulture, $"p{number}-{placed.Count + 1}");

                    images.Add(new AskJoobyPdfImage(label, number, mediaType, bytes));
                    placed.Add((image.BoundingBox.Top, image.BoundingBox.Left, label));
                }
            }
            catch (Exception ex) when (ex is not (OutOfMemoryException or OperationCanceledException))
            {
                log.Warn($"AskJoobyPdfExtractor: images of page {number} failed: {ex.GetType().Name}: {ex.Message}");
            }

            return placed;
        }

        private bool TryLift(IPdfImage image, out byte[] bytes, out string mediaType)
        {
            bytes = [];
            mediaType = string.Empty;

            if (image.WidthInSamples <= 0 || image.HeightInSamples <= 0
                                          || (long)image.WidthInSamples * image.HeightInSamples
                                          > AskJoobyAttachmentLimits.PdfImagePixels)
            {
                return false;
            }

            try
            {
                if (IsJpeg(image))
                {
                    if (image.RawBytes.Length > AskJoobyAttachmentLimits.PdfImageBytes)
                    {
                        return false;
                    }

                    bytes = [.. image.RawBytes];
                    mediaType = "image/jpeg";
                }
                else
                {
                    if (!image.TryGetPng(out var png))
                    {
                        return false;
                    }

                    bytes = png;
                    mediaType = "image/png";
                }
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                log.Warn($"AskJoobyPdfExtractor: an image was skipped: {ex.GetType().Name}: {ex.Message}");

                return false;
            }

            return bytes.Length <= AskJoobyAttachmentLimits.PdfImageBytes
                   && AskJoobyImageHeader.TryRead(bytes, out var width, out var height)
                   && (long)width * height <= AskJoobyAttachmentLimits.PdfImagePixels;
        }

        private static bool IsJpeg(IPdfImage image)
        {
            if (!image.ImageDictionary.Data.TryGetValue("Filter", out var filter))
            {
                return false;
            }

            if (filter is not ArrayToken array)
            {
                return filter is NameToken { Data: "DCTDecode" };
            }

            if (array.Data.Count != 1)
            {
                return false;
            }

            filter = array.Data[0];

            return filter is NameToken { Data: "DCTDecode" };
        }
    }
}
