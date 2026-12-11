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

using System.Text;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Repository.CaseFile;

namespace Jube.Service.AskJoobyConversation
{
    public static class AskJoobyAttachmentTypePolicy
    {
        private const int MarkupWindow = 2048;

        private static readonly Dictionary<string, AskJoobyContentType> byExtension =
            new(StringComparer.Ordinal)
            {
                [".txt"] = new AskJoobyContentType(AskJoobyContentKind.Text, CaseFileContentSniffer.Text),
                [".md"] = new AskJoobyContentType(AskJoobyContentKind.Text, CaseFileContentSniffer.Text),
                [".csv"] = new AskJoobyContentType(AskJoobyContentKind.Text, CaseFileContentSniffer.Text),
                [".json"] = new AskJoobyContentType(AskJoobyContentKind.Text, CaseFileContentSniffer.Text),
                [".log"] = new AskJoobyContentType(AskJoobyContentKind.Text, CaseFileContentSniffer.Text),
                [".pdf"] = new AskJoobyContentType(AskJoobyContentKind.Pdf, "application/pdf"),
                [".png"] = new AskJoobyContentType(AskJoobyContentKind.Image, "image/png"),
                [".jpg"] = new AskJoobyContentType(AskJoobyContentKind.Image, "image/jpeg"),
                [".jpeg"] = new AskJoobyContentType(AskJoobyContentKind.Image, "image/jpeg"),
                [".gif"] = new AskJoobyContentType(AskJoobyContentKind.Image, "image/gif"),
                [".webp"] = new AskJoobyContentType(AskJoobyContentKind.Image, "image/webp")
            };

        private static readonly string[] markupMarkers = ["<!doctype html", "<html", "<script", "<iframe", "<svg"];

        public static AskJoobyContentType? ForExtension(string? fileName)
        {
            return byExtension.GetValueOrDefault(Path.GetExtension(fileName ?? string.Empty).ToLowerInvariant());
        }

        public static AskJoobyContentType? Decide(string? fileName, byte[] content)
        {
            var claimed = ForExtension(fileName);

            if (claimed is null || CaseFileContentSniffer.Sniff(content) != claimed.MediaType)
            {
                return null;
            }

            return claimed.Kind != AskJoobyContentKind.Text && CarriesMarkup(content) ? null : claimed;
        }

        private static bool CarriesMarkup(byte[] content)
        {
            var head = Encoding.Latin1.GetString(content, 0, Math.Min(content.Length, MarkupWindow))
                .ToLowerInvariant();

            return markupMarkers.Any(marker => head.Contains(marker, StringComparison.Ordinal));
        }
    }
}
