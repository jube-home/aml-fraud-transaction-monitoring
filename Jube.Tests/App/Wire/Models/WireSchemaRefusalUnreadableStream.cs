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
using System.Threading;
using System.Threading.Tasks;

namespace Jube.Test.App.Wire.Models
{
    public sealed class WireSchemaRefusalUnreadableStream : MemoryStream
    {
        public override int Read(byte[] buffer, int offset, int count)
        {
            throw new InvalidOperationException("The body was read.");
        }

        public override int Read(Span<byte> buffer)
        {
            throw new InvalidOperationException("The body was read.");
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("The body was read.");
        }

        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
        {
            throw new InvalidOperationException("The body was read.");
        }

        public override int ReadByte()
        {
            throw new InvalidOperationException("The body was read.");
        }

        public override Task CopyToAsync(Stream destination, int bufferSize, CancellationToken cancellationToken)
        {
            throw new InvalidOperationException("The body was read.");
        }
    }
}
