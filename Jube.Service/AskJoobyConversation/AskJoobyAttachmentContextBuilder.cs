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
using Jube.Data.Poco;
using Jube.Service.AskJoobyConversation.Models;
using Jube.Service.Repository.CaseFile;
using Microsoft.Extensions.AI;

namespace Jube.Service.AskJoobyConversation
{
    public sealed class AskJoobyAttachmentContextBuilder(
        Func<string, CancellationToken, Task<bool>> isWithheld,
        Func<string?, string, bool, CancellationToken, Task<string>> describeLarge,
        int maxCharacters,
        bool imagesAllowed)
    {
        public static ChatMessage ToUserMessage(string text, IReadOnlyList<AskJoobyAttachmentImage> images)
        {
            if (images.Count == 0)
            {
                return new ChatMessage(ChatRole.User, text);
            }

            var contents = new List<AIContent> { new TextContent(text) };

            foreach (var image in images)
            {
                contents.Add(new TextContent($"\n{image.Label}:"));
                contents.Add(new DataContent(image.Bytes, image.MediaType));
            }

            return new ChatMessage(ChatRole.User, contents);
        }

        public async Task<AskJoobyAttachmentContext> BuildAsync(IReadOnlyList<AskJoobyAttachmentSource> sources,
            CancellationToken token = default)
        {
            var text = new StringBuilder();
            var images = new List<AskJoobyAttachmentImage>();

            foreach (var (file, children) in sources)
            {
                if (file.Object is null)
                {
                    continue;
                }

                var extension = file.Extension?.ToLowerInvariant() ?? string.Empty;
                var uploaded = file.KindId != (short)AskJoobyFileKind.Export;

                if (AskJoobyFileService.TextExtensions.Contains(extension))
                {
                    await AppendTextAsync(text, file.Name, Encoding.UTF8.GetString(file.Object),
                        $"[Content of {file.Name}]", false, token).ConfigureAwait(false);
                }
                else
                {
                    switch (extension)
                    {
                        case ".pdf" when uploaded:
                            await AppendPdfAsync(text, images, file, children, token).ConfigureAwait(false);
                            break;
                        default:
                            if (uploaded && AskJoobyAttachmentTypePolicy.ForExtension(file.Name)?.Kind
                                == AskJoobyContentKind.Image)
                            {
                                AppendImage(text, images, $"Image {file.Name}", file.Object);
                            }

                            break;
                    }
                }
            }

            return new AskJoobyAttachmentContext(text.ToString(), images);
        }

        private async Task<bool> AppendTextAsync(StringBuilder text, string? name, string content, string heading,
            bool asLines, CancellationToken token)
        {
            if (await isWithheld(content, token).ConfigureAwait(false))
            {
                text.AppendLine($"[{name} withheld: it matched prompt-injection screening.]");
                text.AppendLine();

                return false;
            }

            if (content.Length <= maxCharacters || maxCharacters <= 0)
            {
                text.AppendLine(heading);
                text.AppendLine(content);
            }
            else
            {
                text.AppendLine(await describeLarge(name, content, asLines, token).ConfigureAwait(false));
            }

            text.AppendLine();

            return true;
        }

        private async Task AppendPdfAsync(StringBuilder text, List<AskJoobyAttachmentImage> images, AskJoobyFile file,
            IReadOnlyList<AskJoobyFile> children, CancellationToken token)
        {
            var markdown = children.FirstOrDefault(c => c.KindId == (short)AskJoobyFileKind.ExtractedText);

            if (markdown?.Object is null)
            {
                return;
            }

            var included = await AppendTextAsync(text, file.Name, Encoding.UTF8.GetString(markdown.Object),
                $"[Content of {file.Name}, extracted as markdown]", true, token).ConfigureAwait(false);

            if (!included)
            {
                return;
            }

            foreach (var child in children.Where(c => c.KindId == (short)AskJoobyFileKind.ExtractedImage))
            {
                if (child.Object is null)
                {
                    continue;
                }

                var label = Path.GetExtension(Path.GetFileNameWithoutExtension(child.Name ?? string.Empty))
                    .TrimStart('.');

                AppendImage(text, images, $"Image {label} of {file.Name}", child.Object);
            }
        }

        private void AppendImage(StringBuilder text, List<AskJoobyAttachmentImage> images, string label, byte[] bytes)
        {
            var mediaType = CaseFileContentSniffer.Sniff(bytes);

            if (!AskJoobyFileDisposition.IsInline(mediaType))
            {
                return;
            }

            if (!imagesAllowed)
            {
                text.AppendLine($"[{label} not sent: images are switched off]");
            }
            else if (images.Count >= AskJoobyAttachmentLimits.ImagesPerMessage)
            {
                text.AppendLine($"[{label} not sent: limit reached]");
            }
            else
            {
                images.Add(new AskJoobyAttachmentImage(label, mediaType, bytes));
            }
        }
    }
}