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

using System.Collections.Concurrent;
using System.Text;
using System.Text.Json;
using Jube.Schema.DoBlocks.Exceptions;

namespace Jube.Schema.DoBlocks.Functions
{
    public static class PostgresQuoting
    {
        private static readonly ConcurrentDictionary<string, bool> keywordCache = new(StringComparer.Ordinal);

        public static string QuoteIdentifier(string identifier)
        {
            if (!NeedsQuotes(identifier))
            {
                return identifier;
            }

            return "\"" + identifier.Replace("\"", "\"\"", StringComparison.Ordinal) + "\"";
        }

        public static string QuoteLiteral(string value)
        {
            var builder = new StringBuilder();

            var escaped = value.Contains('\\', StringComparison.Ordinal);

            if (escaped)
            {
                builder.Append('E');
            }

            builder.Append('\'');

            foreach (var character in value)
            {
                if (character is '\'' or '\\')
                {
                    builder.Append(character);
                }

                builder.Append(character);
            }

            builder.Append('\'');

            return builder.ToString();
        }

        private static bool NeedsQuotes(string identifier)
        {
            if (identifier.Length == 0)
            {
                return true;
            }

            var first = identifier[0];

            if (first is not (>= 'a' and <= 'z' or '_'))
            {
                return true;
            }

            if (identifier.Any(character => character is not (>= 'a' and <= 'z' or >= '0' and <= '9' or '_')))
            {
                return true;
            }

            return keywordCache.GetOrAdd(identifier, IsReservedLikeKeyword);
        }

        private static bool IsReservedLikeKeyword(string identifier)
        {
            var scanned = PgSqlParser.Parser.Scan(identifier);

            if (scanned.Error != null || scanned.Value == null)
            {
                throw new NotEvaluableException("The keyword table of the parser could not be read for " + identifier);
            }

            using var document = JsonDocument.Parse(scanned.Value.ToString());

            if (!document.RootElement.TryGetProperty("tokens", out var tokens) || tokens.GetArrayLength() != 1)
            {
                return false;
            }

            var kind = tokens[0].TryGetProperty("keywordKind", out var value) ? value.GetString() : null;

            return kind != null && kind != "UNRESERVED_KEYWORD" && kind != "NO_KEYWORD";
        }
    }
}
