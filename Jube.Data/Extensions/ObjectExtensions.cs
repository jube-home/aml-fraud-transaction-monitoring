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

namespace Jube.Data.Extensions
{
    using System;
    using System.Globalization;

    public static class ObjectExtensions
    {
        extension(object obj)
        {
            public string AsString()
            {
                return (string)obj;
            }

            public double AsDouble()
            {
                return (double)obj;
            }

            public int AsInt()
            {
                return (int)obj;
            }

            public long AsLong()
            {
                return (long)obj;
            }

            public short AsShort()
            {
                return (short)obj;
            }

            public byte AsByte()
            {
                return (byte)obj;
            }

            public Guid AsGuid()
            {
                return Guid.Parse(obj.ToString() ?? string.Empty);
            }

            public DateTime AsDateTime()
            {
                return DateTime.SpecifyKind(Convert.ToDateTime(obj, CultureInfo.CurrentCulture), DateTimeKind.Utc);
            }
        }
    }
}