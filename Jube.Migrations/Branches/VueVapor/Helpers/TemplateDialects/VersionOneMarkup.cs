/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;

namespace Jube.Migrations.Branches.VueVapor.Helpers.TemplateDialects
{
    public static class VersionOneMarkup
    {
        private static readonly TimeSpan timeout = TimeSpan.FromSeconds(1);

        private static readonly HashSet<string> tags = new(StringComparer.Ordinal)
        {
            "div", "span", "p", "h1", "h2", "h3", "h4", "h5", "h6", "ul", "ol", "li", "strong", "em", "b", "i",
            "small", "br", "hr", "table", "thead", "tbody", "tfoot", "tr", "th", "td", "caption", "section",
            "article", "header", "footer", "dl", "dt", "dd", "time", "code", "pre", "abbr", "mark", "sub", "sup",
            "form", "fieldset", "legend", "label", "input", "select", "option", "textarea"
        };

        private static readonly HashSet<string> voidTags = new(StringComparer.Ordinal) { "br", "hr", "input" };

        private static readonly HashSet<string> fieldTags = new(StringComparer.Ordinal)
            { "input", "select", "textarea" };

        private static readonly HashSet<string> attributes = new(StringComparer.Ordinal)
        {
            "class", "title", "role", "scope", "colspan", "rowspan", "datetime", "lang", "dir", "name", "type",
            "placeholder", "value", "rows"
        };

        private static readonly HashSet<string> inputTypes = new(StringComparer.Ordinal)
        {
            "text", "number", "date", "datetime-local", "email", "tel", "checkbox", "radio"
        };

        private static readonly HashSet<string> roots = new(StringComparer.OrdinalIgnoreCase)
        {
            "Payload", "Abstraction", "Dictionary", "TtlCounter", "Sanction", "HttpAdaptation",
            "ExhaustiveAdaptation", "AdvancedAnalyticsAdaptation", "Activation", "Case", "Graph", "Form"
        };

        private static readonly Regex comment = new("<!--.*?(-->|$)", RegexOptions.Singleline, timeout);

        private static readonly Regex markup = new(
            """<(?<close>/)?(?<tag>[A-Za-z][A-Za-z0-9-]*)(?<rest>(?:[^>"']|"[^"]*"|'[^']*')*)>|<[!?/]""",
            RegexOptions.Singleline, timeout);

        private static readonly Regex attributeList = new(
            """^(?:\s+(?<name>[^\s=/>"']+)(?:=(?:"(?<value>[^"]*)"|'(?<value>[^']*)'|(?<value>[^\s>"']+)))?)*\s*(?<self>/)?\s*$""",
            RegexOptions.Singleline, timeout);

        private static readonly Regex token = new(@"\[@(?<body>.*?)(?<close>@\]|$)", RegexOptions.Singleline, timeout);

        private static readonly Regex member = new(@"^\s*(?<root>[A-Za-z]+)\.[A-Za-z_][A-Za-z0-9_]*\s*$",
            RegexOptions.Singleline, timeout);

        private static readonly Regex fieldName = new("^[A-Za-z][A-Za-z0-9_]{0,63}$", RegexOptions.None, timeout);

        public static bool IsVersionOne(string html)
        {
            if (string.IsNullOrWhiteSpace(html))
            {
                return false;
            }

            var text = comment.Replace(html, string.Empty);

            return text.Contains('<') && !TagsAreCurrent(text) || !TokensAreCurrent(text);
        }

        private static bool TagsAreCurrent(string text)
        {
            var open = new Stack<string>();
            var names = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            foreach (Match found in markup.Matches(text))
            {
                if (!found.Groups["tag"].Success)
                {
                    return false;
                }

                var tag = found.Groups["tag"].Value.ToLowerInvariant();

                if (!tags.Contains(tag))
                {
                    return false;
                }

                if (found.Groups["close"].Success)
                {
                    if (open.Count == 0 || open.Pop() != tag || found.Groups["rest"].Value.Trim().Length > 0)
                    {
                        return false;
                    }

                    continue;
                }

                var list = attributeList.Match(found.Groups["rest"].Value);

                if (!list.Success || !AttributesAreCurrent(tag, list, names))
                {
                    return false;
                }

                if (!voidTags.Contains(tag) && !list.Groups["self"].Success)
                {
                    open.Push(tag);
                }
            }

            return open.Count == 0;
        }

        private static bool AttributesAreCurrent(string tag, Match list, HashSet<string> names)
        {
            var pairs = list.Groups["name"].Captures
                .Select(c => (Name: c.Value, Value: ValueAt(list, c.Index + c.Length)))
                .ToList();

            if (pairs.Any(p => !attributes.Contains(p.Name) && !p.Name.StartsWith("aria-", StringComparison.Ordinal) &&
                               !p.Name.StartsWith("data-", StringComparison.Ordinal)))
            {
                return false;
            }

            if (pairs.Any(p => p.Value != null && p.Value.Contains("[@", StringComparison.Ordinal)))
            {
                return false;
            }

            if (!fieldTags.Contains(tag))
            {
                return true;
            }

            var name = pairs.FirstOrDefault(p => p.Name == "name").Value;

            if (name == null || !fieldName.IsMatch(name))
            {
                return false;
            }

            var type = pairs.FirstOrDefault(p => p.Name == "type").Value ?? "text";

            if (tag == "input" && !inputTypes.Contains(type))
            {
                return false;
            }

            return type == "radio" || names.Add(name);
        }

        private static string ValueAt(Match list, int nameEnd)
        {
            return list.Groups["value"].Captures
                .Where(v => v.Index > nameEnd && v.Index <= nameEnd + 2)
                .Select(v => v.Value)
                .FirstOrDefault();
        }

        private static bool TokensAreCurrent(string text)
        {
            foreach (Match found in token.Matches(text))
            {
                if (found.Groups["close"].Value != "@]")
                {
                    return false;
                }

                var reference = member.Match(found.Groups["body"].Value);

                if (!reference.Success || !roots.Contains(reference.Groups["root"].Value))
                {
                    return false;
                }
            }

            return true;
        }
    }
}