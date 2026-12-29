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
using System.Text.RegularExpressions;
using System.Xml;
using Jube.Service.Query.EntityAnalysisModelInvokeExample.Models;

namespace Jube.Service.Query.EntityAnalysisModelInvokeExample
{
    public static class InvokeExamplePath
    {
        public const int MaximumArrayIndex = 50;
        private const int MaximumSteps = 32;

        private static readonly Regex jsonSegment = new(
            """\G(?:\.?(?<name>[^.\[\]*?()'"@$]+)|\[\s*'(?<quoted>[^']+)'\s*\]|\[\s*"(?<quoted>[^"]+)"\s*\]|\[\s*(?<index>\d{1,4})\s*\])""",
            RegexOptions.Compiled, TimeSpan.FromMilliseconds(250));

        private static readonly Regex xmlSegment = new(@"^(?<name>[^\[\]]+)(?:\[(?<index>\d{1,4})\])?\z",
            RegexOptions.Compiled, TimeSpan.FromMilliseconds(250));

        public static List<InvokeExampleStep>? ParseJson(string? path)
        {
            var text = path?.Trim() ?? string.Empty;

            if (text.StartsWith('$'))
            {
                text = text[1..];
            }

            var steps = new List<InvokeExampleStep>();
            var position = 0;

            while (position < text.Length)
            {
                var match = jsonSegment.Match(text, position);

                if (!match.Success || steps.Count >= MaximumSteps)
                {
                    return null;
                }

                if (match.Groups["index"].Success)
                {
                    var index = int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture);

                    if (index > MaximumArrayIndex)
                    {
                        return null;
                    }

                    steps.Add(new InvokeExampleStep(string.Empty, index, false));
                }
                else
                {
                    var name = match.Groups["quoted"].Success
                        ? match.Groups["quoted"].Value
                        : match.Groups["name"].Value;

                    steps.Add(new InvokeExampleStep(name, null, false));
                }

                position += match.Length;
            }

            return steps.Count > 0 && steps[0].Index == null ? steps : null;
        }

        public static List<InvokeExampleStep>? ParseXml(string? path)
        {
            var text = path?.Trim() ?? string.Empty;

            if (text.StartsWith('/'))
            {
                text = text[1..];
            }

            if (text.Length == 0)
            {
                return null;
            }

            var parts = text.Split('/');

            if (parts.Length > MaximumSteps)
            {
                return null;
            }

            var steps = new List<InvokeExampleStep>();

            for (var i = 0; i < parts.Length; i++)
            {
                var attribute = parts[i].StartsWith('@');

                if (attribute && (i == 0 || i != parts.Length - 1))
                {
                    return null;
                }

                var match = xmlSegment.Match(attribute ? parts[i][1..] : parts[i]);

                if (!match.Success || !IsName(match.Groups["name"].Value)
                                   || (attribute && match.Groups["name"].Value == "xmlns"))
                {
                    return null;
                }

                int? index = null;

                if (match.Groups["index"].Success)
                {
                    index = int.Parse(match.Groups["index"].Value, CultureInfo.InvariantCulture);

                    if (index is < 1 or > MaximumArrayIndex || attribute || (i == 0 && index != 1))
                    {
                        return null;
                    }
                }

                steps.Add(new InvokeExampleStep(match.Groups["name"].Value, index, attribute));
            }

            return steps;
        }

        private static bool IsName(string name)
        {
            try
            {
                XmlConvert.VerifyNCName(name);

                return true;
            }
            catch (XmlException)
            {
                return false;
            }
        }
    }
}