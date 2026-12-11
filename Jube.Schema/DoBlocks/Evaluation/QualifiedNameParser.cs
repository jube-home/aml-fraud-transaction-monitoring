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
using Jube.Schema.DoBlocks.Exceptions;

namespace Jube.Schema.DoBlocks.Evaluation
{
    internal static class QualifiedNameParser
    {
        public static (string? Schema, string Name) Parse(string text)
        {
            var parts = new List<string>();
            var current = new StringBuilder();
            var position = 0;
            var trimmed = text.Trim();

            while (position <= trimmed.Length)
            {
                if (position == trimmed.Length)
                {
                    parts.Add(current.ToString());

                    break;
                }

                var character = trimmed[position];

                switch (character)
                {
                    case '"':
                    {
                        position++;

                        while (true)
                        {
                            if (position >= trimmed.Length)
                            {
                                throw new NotEvaluableException("Unterminated quoted identifier in " + text);
                            }

                            if (trimmed[position] == '"')
                            {
                                if (position + 1 < trimmed.Length && trimmed[position + 1] == '"')
                                {
                                    current.Append('"');
                                    position += 2;

                                    continue;
                                }

                                position++;

                                break;
                            }

                            current.Append(trimmed[position]);
                            position++;
                        }

                        break;
                    }
                    case '.':
                        parts.Add(current.ToString());
                        current.Clear();
                        position++;
                        break;
                    default:
                        current.Append(char.ToLowerInvariant(character));
                        position++;
                        break;
                }
            }

            return parts.Count switch
            {
                1 => (null, parts[0]),
                2 => (parts[0], parts[1]),
                _ => throw new NotEvaluableException("The name " + text + " is not a relation name")
            };
        }
    }
}
