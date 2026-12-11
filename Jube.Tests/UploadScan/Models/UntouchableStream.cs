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

namespace Jube.Test.UploadScan.Models
{
    public sealed class UntouchableStream : Stream
    {
        public override bool CanRead => throw Touched();

        public override bool CanSeek => throw Touched();

        public override bool CanWrite => throw Touched();

        public override long Length => throw Touched();

        public override long Position
        {
            get => throw Touched();
            set => throw Touched();
        }

        public override void Flush()
        {
            throw Touched();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw Touched();
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw Touched();
        }

        public override void SetLength(long value)
        {
            throw Touched();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw Touched();
        }

        private static InvalidOperationException Touched()
        {
            return new InvalidOperationException("The stream was touched.");
        }
    }
}
