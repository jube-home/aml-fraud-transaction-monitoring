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
using System.Text.RegularExpressions;
using System.Xml;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class PresentationCheck
    {
        private static readonly Regex svgFence = new(@"```svg[^\S\n]*\n([\s\S]*?)```", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex openSvgFence = new(@"```svg[^\S\n]*(?:\n|$)", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex markdownFence = new(@"^(`{3,})(?:markdown|md)[^\S\n]*\n([\s\S]*?)\n?\1[^\S\n]*$",
            RegexOptions.IgnoreCase | RegexOptions.Multiline | RegexOptions.Compiled);

        private static readonly Regex anyFence = new(@"```[\s\S]*?```", RegexOptions.Compiled);

        private static readonly Regex htmlTag = new(@"</?[a-zA-Z][a-zA-Z0-9]*(\s[^>]*)?/?>", RegexOptions.Compiled);

        private static readonly Regex image = new(@"!\[[^\]]*\]\(\s*([a-zA-Z][a-zA-Z0-9+.\-]*:|//)[^)]*\)", RegexOptions.Compiled);

        private static readonly Regex thinkTag = new(@"</?think>", RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static readonly Regex separatorRow = new(@"^\s*\|?\s*:?-{1,}:?\s*(\|\s*:?-{1,}:?\s*)*\|?\s*$", RegexOptions.Compiled);

        public static PresentationResult Check(string text)
        {
            if (thinkTag.IsMatch(text))
            {
                return Fail(PresentationFinding.ThinkTag);
            }

            var wrapped = markdownFence.IsMatch(text);
            var unwrapped = markdownFence.Replace(text, m => m.Groups[2].Value);
            var svgBodies = svgFence.Matches(unwrapped).Select(m => m.Groups[1].Value.Trim()).ToList();
            var withoutSvg = openSvgFence.Replace(svgFence.Replace(unwrapped, string.Empty), string.Empty);
            var prose = anyFence.Replace(withoutSvg, string.Empty);

            if (image.IsMatch(prose))
            {
                return Fail(PresentationFinding.RemoteImage);
            }

            if (htmlTag.IsMatch(prose))
            {
                return Fail(PresentationFinding.RawHtml);
            }

            if (!TableWellFormed(prose))
            {
                return Fail(PresentationFinding.TableMalformed);
            }

            if (svgBodies.Count > 0 && !svgBodies.All(SvgParses))
            {
                return Fail(PresentationFinding.SvgUnparsable);
            }

            if (wrapped)
            {
                return new PresentationResult(AskJoobyProbeOutcome.Warning, PresentationFinding.WrappedInMarkdownFence);
            }

            return svgBodies.Count == 1
                ? new PresentationResult(AskJoobyProbeOutcome.Passed, PresentationFinding.None)
                : new PresentationResult(AskJoobyProbeOutcome.Warning, PresentationFinding.SvgFenceMissing);
        }

        private static PresentationResult Fail(PresentationFinding finding)
        {
            return new PresentationResult(AskJoobyProbeOutcome.Failed, finding);
        }

        private static bool SvgParses(string body)
        {
            try
            {
                var settings = new XmlReaderSettings { DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null };
                using var reader = XmlReader.Create(new System.IO.StringReader(body), settings);
                var document = new XmlDocument { XmlResolver = null };
                document.Load(reader);

                return document.DocumentElement is { LocalName: "svg" };
            }
            catch (XmlException)
            {
                return false;
            }
        }

        private static bool TableWellFormed(string prose)
        {
            var lines = prose.Split('\n');
            var found = false;

            for (var i = 1; i < lines.Length; i++)
            {
                if (!lines[i].Contains('-') || !lines[i].Contains('|') || !separatorRow.IsMatch(lines[i]))
                {
                    continue;
                }

                found = true;
                var columns = Cells(lines[i]);
                var header = Cells(lines[i - 1]);

                if (!lines[i - 1].Contains('|') || header != columns)
                {
                    return false;
                }

                for (var j = i + 1; j < lines.Length && lines[j].Contains('|'); j++)
                {
                    if (Cells(lines[j]) != columns)
                    {
                        return false;
                    }
                }
            }

            return found;
        }

        private static int Cells(string line)
        {
            var trimmed = line.Trim();

            if (trimmed.StartsWith('|'))
            {
                trimmed = trimmed[1..];
            }

            if (trimmed.EndsWith('|'))
            {
                trimmed = trimmed[..^1];
            }

            return trimmed.Split('|').Length;
        }
    }
}
