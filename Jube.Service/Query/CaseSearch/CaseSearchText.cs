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

using System.Collections.Generic;
using System.Linq;
using Jube.Service.Query.CaseSearch.Models;
using Newtonsoft.Json;

namespace Jube.Service.Query.CaseSearch
{
    internal static class CaseSearchText
    {
        internal const int MaxTerms = 6;
        internal const int MaxFieldLength = 100;
        internal const int MaxValueLength = 200;

        internal static CaseSearchTextQuery Parse(string text)
        {
            var free = new List<string>();
            var terms = new List<CaseSearchTerm>();

            foreach (var word in Split(text))
            {
                var term = terms.Count < MaxTerms ? AsTerm(word) : null;

                if (term == null)
                {
                    free.Add(word.Replace("\"", string.Empty));
                }
                else
                {
                    terms.Add(term with { Word = word.Replace("\"", string.Empty) });
                }
            }

            return new CaseSearchTextQuery(string.Join(' ', free), terms);
        }

        internal static string Contains(string value) =>
            "%" + value.Replace("\\", "\\\\").Replace("%", "\\%").Replace("_", "\\_") + "%";

        internal static CaseSearchTerm Named(CaseSearchTerm term, IReadOnlyCollection<string> known)
        {
            var canonical = known.FirstOrDefault(name => string.Equals(name, term.Field,
                System.StringComparison.OrdinalIgnoreCase));

            return canonical == null ? term : term with { Field = canonical };
        }

        internal static bool IsKnown(CaseSearchTerm term, IReadOnlyCollection<string> known) =>
            known.Any(name => string.Equals(name, term.Field, System.StringComparison.OrdinalIgnoreCase));

        internal static string Condition(CaseSearchTerm term, List<object> tokens, bool alsoLiteral)
        {
            var field = Condition(term, tokens);

            if (!alsoLiteral || string.IsNullOrEmpty(term.Word))
            {
                return field;
            }

            tokens.Add(Contains(term.Word));

            return "(" + field + " or \"Case\".\"CaseKeyValue\" ilike @" + tokens.Count + " escape '\\')";
        }

        internal static string Condition(CaseSearchTerm term, List<object> tokens)
        {
            tokens.Add(term.Field);
            var field = "@" + tokens.Count;

            if (!term.Exact)
            {
                tokens.Add(Contains(term.Value));
                var like = "@" + tokens.Count;

                return "((\"Case\".\"CaseKey\" = " + field + "::text and \"Case\".\"CaseKeyValue\" ilike " + like +
                       " escape '\\') or (\"Case\".\"Json\"->'payload'->>(" + field + ")::text) ilike " + like +
                       " escape '\\')";
            }

            tokens.Add(term.Value);
            var value = "@" + tokens.Count;
            var contained = new List<string>();

            foreach (var json in ContainedJson(term))
            {
                tokens.Add(json);
                contained.Add("\"Case\".\"Json\" @> (@" + tokens.Count + ")::jsonb");
            }

            return "((\"Case\".\"CaseKey\" = " + field + "::text and \"Case\".\"CaseKeyValue\" = " + value +
                   "::text) or " + string.Join(" or ", contained) + ")";
        }

        private static IEnumerable<string> ContainedJson(CaseSearchTerm term)
        {
            yield return Wrap(term.Field, JsonConvert.ToString(term.Value));

            if (decimal.TryParse(term.Value, System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var number))
            {
                yield return Wrap(term.Field, number.ToString(System.Globalization.CultureInfo.InvariantCulture));
            }
            else if (bool.TryParse(term.Value, out var flag))
            {
                yield return Wrap(term.Field, flag ? "true" : "false");
            }
        }

        private static string Wrap(string field, string literal) =>
            "{\"payload\":{" + JsonConvert.ToString(field) + ":" + literal + "}}";

        private static CaseSearchTerm? AsTerm(string word)
        {
            var at = word.IndexOfAny([':', '=']);

            if (at < 1 || at == word.Length - 1)
            {
                return null;
            }

            var field = word[..at];
            var value = word[(at + 1)..].Trim('"');

            if (field.Contains('"') || field.Length > MaxFieldLength || value.Length == 0)
            {
                return null;
            }

            return new CaseSearchTerm(field, word[at] == '=',
                value.Length > MaxValueLength ? value[..MaxValueLength] : value);
        }

        private static IEnumerable<string> Split(string text)
        {
            var current = new System.Text.StringBuilder();
            var quoted = false;

            foreach (var character in text)
            {
                if (character == '"')
                {
                    quoted = !quoted;
                    current.Append(character);
                }
                else if (char.IsWhiteSpace(character) && !quoted)
                {
                    if (current.Length > 0)
                    {
                        yield return current.ToString();
                        current.Clear();
                    }
                }
                else
                {
                    current.Append(character);
                }
            }

            if (current.Length > 0)
            {
                yield return current.ToString();
            }
        }
    }
}
