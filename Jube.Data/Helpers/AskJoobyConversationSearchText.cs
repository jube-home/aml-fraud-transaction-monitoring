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

using System.Collections.Generic;
using System.Text;

namespace Jube.Data.Helpers
{
    public static class AskJoobyConversationSearchText
    {
        public const int MaximumWords = 8;
        public const int MaximumWordCharacters = 40;

        public static string ToPrefixQuery(string text)
        {
            var words = new List<string>();
            var word = new StringBuilder();

            foreach (var character in text ?? string.Empty)
            {
                if (char.IsLetterOrDigit(character) && !char.IsSurrogate(character))
                {
                    if (word.Length < MaximumWordCharacters)
                    {
                        word.Append(char.ToLowerInvariant(character));
                    }

                    continue;
                }

                Close(words, word);
            }

            Close(words, word);

            return words.Count == 0 ? string.Empty : string.Join(" & ", words) + ":*";
        }

        private static void Close(List<string> words, StringBuilder word)
        {
            if (word.Length > 0 && words.Count < MaximumWords)
            {
                words.Add(word.ToString());
            }

            word.Clear();
        }
    }
}