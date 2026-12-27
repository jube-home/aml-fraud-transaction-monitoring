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

namespace Jube.Schema.Fold.Describers
{
    internal static class ObjectNaming
    {
        private const int MaximumLength = 63;

        public static string Make(string first, string? second, string? label)
        {
            var overhead = 0;

            if (second != null)
            {
                overhead++;
            }

            if (label != null)
            {
                overhead += label.Length + 1;
            }

            var available = MaximumLength - overhead;
            var firstLength = first.Length;
            var secondLength = second?.Length ?? 0;

            while (firstLength + secondLength > available)
            {
                if (firstLength > secondLength)
                {
                    firstLength--;
                }
                else
                {
                    secondLength--;
                }
            }

            var name = first[..firstLength];

            if (second != null)
            {
                name += "_" + second[..secondLength];
            }

            if (label != null)
            {
                name += "_" + label;
            }

            return name;
        }

        public static string Choose(string first, string? second, string label, Func<string, bool> exists)
        {
            var name = Make(first, second, label);

            for (var pass = 1; exists(name); pass++)
            {
                name = Make(first, second, label + pass);
            }

            return name;
        }

        public static string ColumnAddition(IEnumerable<string> columns)
        {
            var buffer = new System.Text.StringBuilder();

            foreach (var column in columns)
            {
                if (buffer.Length > 0)
                {
                    buffer.Append('_');
                }

                buffer.Append(column);

                if (buffer.Length >= MaximumLength)
                {
                    return buffer.ToString(0, MaximumLength);
                }
            }

            return buffer.ToString();
        }
    }
}