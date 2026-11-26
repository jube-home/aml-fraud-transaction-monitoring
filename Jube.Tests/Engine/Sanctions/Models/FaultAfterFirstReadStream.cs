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
using Microsoft.VisualBasic.FileIO;

namespace Jube.Test.Engine.Sanctions.Models
{
    internal sealed class FaultAfterFirstReadStream(byte[] content) : MemoryStream(content)
    {
        private bool served;

        public override int Read(byte[] buffer, int offset, int count)
        {
            ThrowWhenAlreadyServed();

            return base.Read(buffer, offset, count);
        }

        public override int Read(Span<byte> buffer)
        {
            ThrowWhenAlreadyServed();

            return base.Read(buffer);
        }

        private void ThrowWhenAlreadyServed()
        {
            if (served)
            {
                throw new IOException("The connection was closed before the end of the list.");
            }

            served = true;
        }
    }
}
