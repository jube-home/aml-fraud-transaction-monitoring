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

using System.Globalization;
using System.Text;

namespace Jube.Data.Naming
{
    public static class TokenName
    {
        public const string Grammar =
            @"[\p{L}_](?:[\p{L}\p{Nd}_]|(?<=[\p{L}\p{Mn}\p{Mc}])[\p{Mn}\p{Mc}])*";

        private const char Escaped = '_';

        public static string Escape(string text)
        {
            if (string.IsNullOrEmpty(text))
            {
                return string.Empty;
            }

            if (IsAlreadyToken(text))
            {
                return text;
            }

            var trimmed = text.Trim();
            var builder = new StringBuilder(trimmed.Length + 1);

            var afterLetter = false;

            foreach (var rune in trimmed.EnumerateRunes())
            {
                if (IsTokenCharacter(rune, afterLetter))
                {
                    builder.Append((char)rune.Value);
                    afterLetter = IsLetterOrMark(rune);
                }
                else
                {
                    builder.Append(Escaped);
                    afterLetter = false;
                }
            }

            if (builder.Length > 0 && char.IsDigit(builder[0]))
            {
                builder.Insert(0, Escaped);
            }

            return builder.ToString();
        }

        public static bool IsToken(string text)
        {
            return !string.IsNullOrEmpty(text) && Escape(text) == text;
        }

        private static bool IsAlreadyToken(string text)
        {
            var afterLetter = false;

            for (var i = 0; i < text.Length; i++)
            {
                var character = text[i];

                if (character == Escaped)
                {
                    afterLetter = false;
                    continue;
                }

                var category = char.GetUnicodeCategory(character);

                if (char.IsLetter(character))
                {
                    afterLetter = true;
                }
                else if (category == UnicodeCategory.DecimalDigitNumber)
                {
                    if (i == 0)
                    {
                        return false;
                    }

                    afterLetter = false;
                }
                else if (afterLetter && IsMark(category))
                {
                    afterLetter = true;
                }
                else
                {
                    return false;
                }
            }

            return true;
        }

        private static bool IsTokenCharacter(Rune rune, bool afterLetter)
        {
            if (!rune.IsBmp)
            {
                return false;
            }

            var category = Rune.GetUnicodeCategory(rune);

            return rune.Value == Escaped || Rune.IsLetter(rune) || category == UnicodeCategory.DecimalDigitNumber ||
                   (afterLetter && IsMark(category));
        }

        private static bool IsLetterOrMark(Rune rune)
        {
            return Rune.IsLetter(rune) || IsMark(Rune.GetUnicodeCategory(rune));
        }

        private static bool IsMark(UnicodeCategory category)
        {
            return category is UnicodeCategory.NonSpacingMark or UnicodeCategory.SpacingCombiningMark;
        }
    }
}
