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

using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using Jube.Service.Charts.Datasource.Exceptions;
using Jube.Service.Charts.Datasource.Template.Models;

namespace Jube.Service.Charts.Datasource.Template
{
    public sealed class VersionOneTemplateReader
    {
        public const byte VersionOne = 1;

        private static readonly HashSet<string> droppedWithContent = new(StringComparer.Ordinal)
        {
            "script", "style", "button", "iframe", "object", "embed", "noscript", "svg", "canvas", "head", "title",
            "math", "frameset", "frame", "applet", "audio", "video"
        };

        private static readonly HashSet<string> droppedInputTypes = new(StringComparer.Ordinal)
        {
            "submit", "button", "reset", "image", "file", "hidden"
        };

        private static readonly HashSet<string> closedBySibling = new(StringComparer.Ordinal)
        {
            "option", "li", "tr", "td", "th", "dt", "dd", "p"
        };

        private static readonly Dictionary<string, string> roots =
            new(StringComparer.OrdinalIgnoreCase)
            {
                ["Payload"] = "Payload",
                ["Abstraction"] = "Abstraction",
                ["Dictionary"] = "Dictionary",
                ["TtlCounter"] = "TtlCounter",
                ["Sanction"] = "Sanction",
                ["HttpAdaptation"] = "HttpAdaptation",
                ["ExhaustiveAdaptation"] = "ExhaustiveAdaptation",
                ["AdvancedAnalyticsAdaptation"] = "AdvancedAnalyticsAdaptation",
                ["Activation"] = "Activation"
            };

        private static readonly Regex tokenPattern = new(@"\[@(.*?)@\]", RegexOptions.Singleline |
                                                                         RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        private static readonly Regex memberPattern = new(@"^\s*([A-Za-z]+)\.([A-Za-z_][A-Za-z0-9_]*)\s*$",
            RegexOptions.CultureInvariant, TimeSpan.FromSeconds(1));

        private static readonly Regex nameInvalid = new("[^A-Za-z0-9_]", RegexOptions.CultureInvariant,
            TimeSpan.FromSeconds(1));

        private readonly Dictionary<string, bool> fields = new(StringComparer.OrdinalIgnoreCase);
        private readonly Stack<string> open = new();
        private readonly StringBuilder output = new();
        private readonly string source;

        private int position;

        private VersionOneTemplateReader(string source)
        {
            this.source = source;
        }

        public static string? Effective(string? html, byte? templateDialectId)
        {
            if (templateDialectId != VersionOne || string.IsNullOrWhiteSpace(html))
            {
                return html;
            }

            try
            {
                DatasourceTemplate.CompileForm(html);

                return html;
            }
            catch (DatasourceChartException)
            {
                return Read(html);
            }
        }

        public static bool Unchanged(string? html, string? storedHtml)
        {
            return string.Equals(html?.ReplaceLineEndings("\n"), storedHtml?.ReplaceLineEndings("\n"),
                StringComparison.Ordinal);
        }

        public static string Read(string? html)
        {
            if (string.IsNullOrEmpty(html))
            {
                return string.Empty;
            }

            var reader = new VersionOneTemplateReader(html);

            reader.Run();

            return reader.output.ToString();
        }

        private void Run()
        {
            while (position < source.Length)
            {
                if (Match("<!--"))
                {
                    var end = source.IndexOf("-->", position + 4, StringComparison.Ordinal);

                    position = end < 0 ? source.Length : end + 3;
                }
                else if (Match("<!") || Match("<?"))
                {
                    SkipPast('>');
                }
                else if (Match("</") && position + 2 < source.Length && char.IsLetter(source[position + 2]))
                {
                    position += 2;
                    Close(ReadTagName());
                    SkipPast('>');
                }
                else if (source[position] == '<' && position + 1 < source.Length && char.IsLetter(source[position + 1]))
                {
                    OpenTag();
                }
                else
                {
                    Text();
                }
            }

            while (open.Count > 0)
            {
                output.Append("</").Append(open.Pop()).Append('>');
            }
        }

        private bool Match(string text)
        {
            return string.CompareOrdinal(source, position, text, 0, text.Length) == 0;
        }

        private void SkipPast(char character)
        {
            var end = source.IndexOf(character, position);

            position = end < 0 ? source.Length : end + 1;
        }

        private string ReadTagName()
        {
            var start = position;

            while (position < source.Length && (char.IsLetterOrDigit(source[position]) || source[position] == '-'))
            {
                position++;
            }

            return source[start..position].ToLowerInvariant();
        }

        private bool StartsMarkup(int at)
        {
            if (source[at] != '<' || at + 1 >= source.Length)
            {
                return false;
            }

            var next = source[at + 1];

            return char.IsLetter(next) || next is '!' or '?' ||
                   next == '/' && at + 2 < source.Length && char.IsLetter(source[at + 2]);
        }

        private void Text()
        {
            var start = position;

            position++;

            while (position < source.Length && !StartsMarkup(position))
            {
                position++;
            }

            var raw = source[start..position];
            var cursor = 0;

            foreach (Match token in tokenPattern.Matches(raw))
            {
                output.Append(Literal(raw[cursor..token.Index]));
                output.Append(Token(token));
                cursor = token.Index + token.Length;
            }

            output.Append(Literal(raw[cursor..]));
        }

        private static string Literal(string text)
        {
            return text.Replace("<", "&lt;", StringComparison.Ordinal)
                .Replace(">", "&gt;", StringComparison.Ordinal)
                .Replace("[@", "&#91;@", StringComparison.Ordinal);
        }

        private static string Token(Match token)
        {
            var member = memberPattern.Match(token.Groups[1].Value);

            if (member.Success && roots.TryGetValue(member.Groups[1].Value, out var root))
            {
                return $"[@{root}.{member.Groups[2].Value}@]";
            }

            return Literal(token.Value);
        }

        private List<(string Name, string? Value)> ReadAttributes(out bool selfClosing)
        {
            var attributes = new List<(string Name, string? Value)>();

            selfClosing = false;

            while (position < source.Length)
            {
                SkipWhitespace();

                if (position >= source.Length)
                {
                    break;
                }

                if (source[position] == '>')
                {
                    position++;

                    break;
                }

                if (Match("/>"))
                {
                    position += 2;
                    selfClosing = true;

                    break;
                }

                var start = position;

                SkipAttributeName();

                if (position == start)
                {
                    position++;

                    continue;
                }

                var name = source[start..position].ToLowerInvariant();
                var probe = position;

                while (probe < source.Length && char.IsWhiteSpace(source[probe]))
                {
                    probe++;
                }

                if (probe >= source.Length || source[probe] != '=')
                {
                    attributes.Add((name, null));

                    continue;
                }

                position = probe + 1;

                SkipWhitespace();

                attributes.Add((name, ReadValue()));
            }

            return attributes;
        }

        private void SkipWhitespace()
        {
            while (position < source.Length && char.IsWhiteSpace(source[position]))
            {
                position++;
            }
        }

        private void SkipAttributeName()
        {
            while (position < source.Length && !char.IsWhiteSpace(source[position]) &&
                   source[position] is not ('=' or '>' or '/'))
            {
                position++;
            }
        }

        private string ReadValue()
        {
            if (position < source.Length && source[position] is '"' or '\'')
            {
                var quote = source[position];
                var end = source.IndexOf(quote, position + 1);
                var value = end < 0 ? source[(position + 1)..] : source[(position + 1)..end];

                position = end < 0 ? source.Length : end + 1;

                return WebUtility.HtmlDecode(value);
            }

            var start = position;

            while (position < source.Length && !char.IsWhiteSpace(source[position]) && source[position] != '>')
            {
                position++;
            }

            return WebUtility.HtmlDecode(source[start..position]);
        }

        private void SkipContent(string tag)
        {
            var closing = "</" + tag;
            var end = source.IndexOf(closing, position, StringComparison.OrdinalIgnoreCase);

            if (end < 0)
            {
                position = source.Length;

                return;
            }

            position = end + closing.Length;
            SkipPast('>');
        }

        private void OpenTag()
        {
            position++;

            var tag = ReadTagName();
            var attributes = ReadAttributes(out var selfClosing);
            var isVoid = TemplateVocabulary.VoidTags.Contains(tag) || selfClosing;

            if (droppedWithContent.Contains(tag))
            {
                if (!isVoid)
                {
                    SkipContent(tag);
                }

                return;
            }

            if (!TemplateVocabulary.TagAllowed(TemplateDialect.Form, tag))
            {
                return;
            }

            if (closedBySibling.Contains(tag) && open.Count > 0 && open.Peek() == tag)
            {
                output.Append("</").Append(open.Pop()).Append('>');
            }

            var kept = new List<(string Name, string Value)>();

            switch (tag)
            {
                case "input" or "select" or "textarea":
                    if (!Field(tag, attributes, kept))
                    {
                        if (!isVoid)
                        {
                            SkipContent(tag);
                        }

                        return;
                    }

                    break;
                case "option" when attributes.All(a => a.Name != "value"):
                    kept.Add(("value", OptionText()));
                    break;
            }

            foreach (var (name, value) in attributes)
            {
                if (tag == "template" || name is "name" or "id" or "type" or "for" ||
                    name.StartsWith("v-", StringComparison.Ordinal) ||
                    !TemplateVocabulary.AttributeAllowed(TemplateDialect.Form, tag, name))
                {
                    continue;
                }

                kept.Add((name, value ?? string.Empty));
            }

            output.Append('<').Append(tag);

            foreach (var (name, value) in kept)
            {
                output.Append(' ').Append(name).Append("=\"").Append(AttributeValue(value)).Append('"');
            }

            if (isVoid)
            {
                output.Append("/>");

                return;
            }

            output.Append('>');
            open.Push(tag);
        }

        private bool Field(string tag, List<(string Name, string? Value)> attributes,
            List<(string Name, string Value)> kept)
        {
            var named = attributes.FirstOrDefault(a => a.Name == "name").Value;
            var identified = attributes.FirstOrDefault(a => a.Name == "id").Value;
            var raw = string.IsNullOrWhiteSpace(named) ? identified : named;

            if (string.IsNullOrWhiteSpace(raw))
            {
                return false;
            }

            var name = FieldName(raw);
            var radio = false;

            if (tag == "input")
            {
                var type = (attributes.FirstOrDefault(a => a.Name == "type").Value ?? "text").Trim()
                    .ToLowerInvariant();

                if (droppedInputTypes.Contains(type))
                {
                    return false;
                }

                if (!TemplateVocabulary.InputTypes.Contains(type))
                {
                    type = "text";
                }

                radio = type == "radio";

                if (radio && string.IsNullOrEmpty(attributes.FirstOrDefault(a => a.Name == "value").Value))
                {
                    return false;
                }

                kept.Add(("type", type));
            }

            if (fields.TryGetValue(name, out var existingRadio) && !(radio && existingRadio))
            {
                return false;
            }

            fields[name] = radio;
            kept.Insert(0, ("name", name));

            return true;
        }

        private static string FieldName(string raw)
        {
            var name = nameInvalid.Replace(raw.Trim(), "_");

            if (!char.IsAsciiLetter(name[0]))
            {
                name = "F" + name;
            }

            return name.Length > 64 ? name[..64] : name;
        }

        private string OptionText()
        {
            var end = source.IndexOf('<', position);
            var text = end < 0 ? source[position..] : source[position..end];

            return WebUtility.HtmlDecode(text).Trim();
        }

        private static string AttributeValue(string value)
        {
            return value.Replace("&", "&amp;", StringComparison.Ordinal)
                .Replace("\"", "&quot;", StringComparison.Ordinal)
                .Replace("<", "&lt;", StringComparison.Ordinal)
                .Replace("[@", "&#91;@", StringComparison.Ordinal);
        }

        private void Close(string tag)
        {
            if (!open.Contains(tag))
            {
                return;
            }

            while (open.Count > 0)
            {
                var top = open.Pop();

                output.Append("</").Append(top).Append('>');

                if (top == tag)
                {
                    return;
                }
            }
        }
    }
}