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

namespace Svirfd.Feed
{
    /// <summary>
    /// A read-only view of a network stream that fails a read with an <see cref="IOException"/> when no byte arrives for
    /// <c>stall</c>, as a dropped connection would. The limit is per read, not for the whole download: a slow but moving transfer is never cut.
    /// HttpClient's timeout ends with the response headers when the body is streamed, so it does not cover this.
    /// </summary>
    public sealed class StallGuardStream(Stream inner, TimeSpan stall, long maxBytes = long.MaxValue) : Stream
    {
        private long total;

        public override bool CanRead => true;

        public override bool CanSeek => false;

        public override bool CanWrite => false;

        public override long Length => throw new NotSupportedException();

        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
        {
            // The read is cancelled and has ended before this throws, so nothing writes into the caller's buffer afterwards.
            using var own = CancellationTokenSource.CreateLinkedTokenSource(ct);
            own.CancelAfter(stall);
            try
            {
                var read = await inner.ReadAsync(buffer, own.Token);
                total += read;

                return total > maxBytes
                    ? throw new InvalidDataException($"The feed sent more than {maxBytes} bytes.")
                    : read;
            }
            catch (Exception ex) when (own.IsCancellationRequested && !ct.IsCancellationRequested &&
                                       ex is OperationCanceledException or IOException or ObjectDisposedException)
            {
                throw new IOException($"No data from the feed for {stall.TotalSeconds:0.#} seconds.", ex);
            }
        }

        public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken ct)
        {
            return ReadAsync(buffer.AsMemory(offset, count), ct).AsTask();
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
#pragma warning disable VSTHRD002
            return ReadAsync(buffer.AsMemory(offset, count)).AsTask().GetAwaiter().GetResult();
#pragma warning restore VSTHRD002
        }

        public override int Read(Span<byte> buffer)
        {
            var rented = System.Buffers.ArrayPool<byte>.Shared.Rent(buffer.Length);
            try
            {
                var n = Read(rented, 0, buffer.Length);
                rented.AsSpan(0, n).CopyTo(buffer);
                return n;
            }
            finally
            {
                System.Buffers.ArrayPool<byte>.Shared.Return(rented);
            }
        }

        public override void Flush()
        {
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw new NotSupportedException();
        }

        public override void SetLength(long value)
        {
            throw new NotSupportedException();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            throw new NotSupportedException();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                inner.Dispose();
            }

            base.Dispose(disposing);
        }
    }
}