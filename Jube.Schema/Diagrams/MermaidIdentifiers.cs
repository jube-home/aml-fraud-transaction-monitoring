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

using System.Security.Cryptography;
using System.Text;

namespace Jube.Schema.Diagrams
{
    public static class MermaidIdentifiers
    {
        public const int MaximumLength = 60;

        private static readonly HashSet<string> reserved = new(StringComparer.OrdinalIgnoreCase)
        {
            "erDiagram", "PK", "FK", "UK", "to", "one", "only", "many", "zero", "or", "optionally", "is", "has",
            "contains", "style", "classDef", "class", "direction", "title", "accTitle", "accDescr", "TB", "BT", "LR",
            "RL", "default", "end", "subgraph", "graph", "flowchart", "click", "link", "callback"
        };

        public static bool IsReserved(string word)
        {
            return reserved.Contains(word);
        }

        public static string Entity(string name)
        {
            var builder = new StringBuilder(name.Length);

            foreach (var character in name)
            {
                builder.Append(character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_'
                    ? character
                    : '_');
            }

            var identifier = builder.ToString();

            if (identifier.Length == 0 || char.IsAsciiDigit(identifier[0]))
            {
                identifier = "T_" + identifier;
            }

            if (identifier.Length <= MaximumLength)
            {
                return IsReserved(identifier) ? identifier + "_t" : identifier;
            }

            var digest = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(name)))[..8].ToLowerInvariant();

            identifier = identifier[..(MaximumLength - 9)] + "_" + digest;

            return IsReserved(identifier) ? identifier + "_t" : identifier;
        }

        public static string Attribute(string name)
        {
            var builder = new StringBuilder(name.Length);

            foreach (var character in name)
            {
                builder.Append(character is >= 'a' and <= 'z' or >= 'A' and <= 'Z' or >= '0' and <= '9' or '_'
                    ? character
                    : '_');
            }

            var identifier = builder.ToString();

            if (identifier.Length == 0 || char.IsAsciiDigit(identifier[0]))
            {
                identifier = "c_" + identifier;
            }

            return identifier.Length > MaximumLength ? identifier[..MaximumLength] : identifier;
        }

        public static string Quoted(string text)
        {
            var builder = new StringBuilder(text.Length);

            foreach (var character in text)
            {
                builder.Append(character == '"' ? '\'' : char.IsControl(character) ? ' ' : character);
            }

            return builder.ToString();
        }
    }
}
