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

using System;
using System.IO;
using System.Text;

namespace Jube.Engine.EntityAnalysisModelInvoke.Extraction.Helpers
{
    public static class JsonNulCharacter
    {
        public static bool IsPresent(byte[] json)
        {
            return IsWideByByteOrderMark(json) ? IsPresentInText(Decode(json)) : IsPresentInUtf8(json);
        }

        private static bool IsWideByByteOrderMark(ReadOnlySpan<byte> json)
        {
            return json.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xFE])
                   || json.StartsWith((ReadOnlySpan<byte>)[0xFE, 0xFF])
                   || json.StartsWith((ReadOnlySpan<byte>)[0x00, 0x00, 0xFE, 0xFF]);
        }

        private static string Decode(byte[] json)
        {
            using var reader = new StreamReader(new MemoryStream(json), Encoding.UTF8, true);

            return reader.ReadToEnd();
        }

        private static bool IsPresentInUtf8(ReadOnlySpan<byte> json)
        {
            if (json.IndexOf((byte)0) >= 0)
            {
                return true;
            }

            if (json.IndexOf("u0000"u8) < 0)
            {
                return false;
            }

            var backslashes = 0;

            for (var i = 0; i < json.Length; i++)
            {
                switch (json[i])
                {
                    case (byte)'\\':
                        backslashes++;

                        continue;
                    case (byte)'u' when backslashes % 2 == 1 && json[(i + 1)..].StartsWith("0000"u8):
                        return true;
                }

                backslashes = 0;
            }

            return false;
        }

        private static bool IsPresentInText(ReadOnlySpan<char> json)
        {
            if (json.IndexOf('\0') >= 0)
            {
                return true;
            }

            if (json.IndexOf("u0000") < 0)
            {
                return false;
            }

            var backslashes = 0;

            for (var i = 0; i < json.Length; i++)
            {
                switch (json[i])
                {
                    case '\\':
                        backslashes++;

                        continue;
                    case 'u' when backslashes % 2 == 1 && json[(i + 1)..].StartsWith("0000"):
                        return true;
                }

                backslashes = 0;
            }

            return false;
        }
    }
}
