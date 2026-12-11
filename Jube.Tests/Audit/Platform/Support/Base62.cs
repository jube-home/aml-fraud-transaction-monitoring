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

using System.Numerics;
using System.Text;

namespace Jube.Test.Audit.Platform.Support
{
    public static class Base62
    {
        private const string Characters = "0123456789ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz";

        public static string Encode(byte[] bytes)
        {
            var leadingZeros = 0;

            while (leadingZeros < bytes.Length && bytes[leadingZeros] == 0)
            {
                leadingZeros++;
            }

            var result = new StringBuilder();
            var value = new BigInteger(bytes, true, true);
            var base62 = new BigInteger(62);

            while (value > 0)
            {
                value = BigInteger.DivRem(value, base62, out var remainder);
                result.Insert(0, Characters[(int)remainder]);
            }

            return new string(Characters[0], leadingZeros) + result;
        }
    }
}
