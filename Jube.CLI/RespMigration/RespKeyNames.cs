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

namespace Jube.CLI.RespMigration
{
    using System.Text;
    using StackExchange.Redis;

    public static class RespKeyNames
    {
        private static readonly UTF8Encoding strictUtf8 = new(false, true);

        public static byte[] Bytes(RedisKey key)
        {
            return (byte[]?)key ?? [];
        }

        public static string Render(RedisKey key)
        {
            var bytes = Bytes(key);

            string text;

            try
            {
                text = strictUtf8.GetString(bytes);
            }
            catch (ArgumentException)
            {
                var builder = new StringBuilder(bytes.Length);

                foreach (var b in bytes)
                {
                    if (b is >= 0x20 and < 0x7F and not (byte)'\\')
                    {
                        builder.Append((char)b);
                    }
                    else
                    {
                        builder.Append("\\x").Append(b.ToString("x2"));
                    }
                }

                return builder.ToString();
            }

            var escaped = new StringBuilder(text.Length);

            foreach (var c in text)
            {
                if (c == '\\')
                {
                    escaped.Append("\\\\");
                }
                else if (char.IsControl(c))
                {
                    escaped.Append("\\x").Append(((int)c).ToString("x2"));
                }
                else
                {
                    escaped.Append(c);
                }
            }

            return escaped.ToString();
        }
    }
}
