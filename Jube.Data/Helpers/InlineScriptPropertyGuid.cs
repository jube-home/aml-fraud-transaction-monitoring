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

namespace Jube.Data.Helpers
{
    using System;
    using System.Security.Cryptography;
    using System.Text;

    public static class InlineScriptPropertyGuid
    {
        public static Guid Of(Guid registrationGuid, string propertyName)
        {
            var name = Encoding.UTF8.GetBytes(propertyName ?? string.Empty);
            var input = new byte[16 + name.Length];

            registrationGuid.TryWriteBytes(input);
            name.CopyTo(input, 16);

            return new Guid(SHA256.HashData(input).AsSpan(0, 16));
        }
    }
}
