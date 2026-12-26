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
using FluentAssertions;
using MessagePack;
using Svirfd.Feed;
using Xunit;

namespace Jube.Test.Svirfd.Library
{
    [Trait("Category", "Unit")]
    [Collection("WallClock")]
    public sealed class SnapshotReaderLimitsTests
    {
        private sealed class StallsAfter(byte[] head, TimeSpan? trickle = null) : Stream
        {
            private readonly ManualResetEventSlim released = new();
            private int at;

            public override bool CanRead => true;
            public override bool CanSeek => false;
            public override bool CanWrite => false;
            public override long Length => throw new NotSupportedException();

            public override long Position
            {
                get => throw new NotSupportedException();
                set => throw new NotSupportedException();
            }

            public override int Read(byte[] buffer, int offset, int count)
            {
                if (at < head.Length)
                {
                    if (trickle is { } pause)
                    {
                        Thread.Sleep(pause);
                    }

                    var n = Math.Min(count, trickle is null ? head.Length - at : 1);
                    Array.Copy(head, at, buffer, offset, n);
                    at += n;
                    return n;
                }

                released.Wait();
                throw new ObjectDisposedException(nameof(StallsAfter));
            }

            public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken ct = default)
            {
                if (trickle is { } pause)
                {
                    if (at >= head.Length)
                    {
                        return 0;
                    }

                    await Task.Delay(pause, ct);
                    buffer.Span[0] = head[at++];
                    return 1;
                }

                if (at < head.Length)
                {
                    var n = Math.Min(buffer.Length, head.Length - at);
                    head.AsMemory(at, n).CopyTo(buffer);
                    at += n;
                    return n;
                }

                await Task.Delay(Timeout.Infinite, ct);
                return 0;
            }

            public override void Flush()
            {
            }

            public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

            public override void SetLength(long value) => throw new NotSupportedException();

            public override void Write(byte[] buffer, int offset, int count) => throw new NotSupportedException();

            protected override void Dispose(bool disposing)
            {
                released.Set();
                base.Dispose(disposing);
            }
        }

        private static readonly byte[] unknownKey = [0x81, 0xa1, (byte)'x'];

        [Fact]
        public async Task ACancelledReadOnAStalledStreamEndsPromptlyAsCancelledAsync()
        {
            using var cts = new CancellationTokenSource();
            var read = SnapshotReader.ReadAsync(new StallsAfter(unknownKey), cts.Token);
            await Task.Delay(100, CancellationToken.None);
            read.IsCompleted.Should().BeFalse();
            cts.CancelAfter(50);
            var done = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(5), CancellationToken.None));
            done.Should().BeSameAs(read, "cancelling must not wait for a connection that never answers");
#pragma warning disable VSTHRD003
            await read.Awaiting(r => r).Should().ThrowAsync<OperationCanceledException>();
#pragma warning restore VSTHRD003
        }

        [Fact]
        public async Task AStalledStreamFailsAfterTheStallTimeoutAsADroppedConnectionAsync()
        {
            await using var guarded = new StallGuardStream(new StallsAfter(unknownKey), TimeSpan.FromMilliseconds(300));
            var read = SnapshotReader.ReadAsync(guarded);
            var done = await Task.WhenAny(read, Task.Delay(TimeSpan.FromSeconds(10), CancellationToken.None));
            done.Should().BeSameAs(read);
#pragma warning disable VSTHRD003
            await read.Awaiting(r => r).Should().ThrowAsync<IOException>();
#pragma warning restore VSTHRD003
        }

        [Fact]
        public async Task ASlowButMovingStreamIsNeverCutAsync()
        {
            var bytes = new byte[] { 0x81, 0xa1, (byte)'x', 0xc0 };
            await using var guarded = new StallGuardStream(new StallsAfter(bytes, TimeSpan.FromMilliseconds(150)),
                TimeSpan.FromMilliseconds(400));
            var dto = await SnapshotReader.ReadAsync(guarded);
            dto.Should().NotBeNull();
        }

        [Fact]
        public void NestingOneHundredThousandDeepInAnUnknownValueFailsCleanlyNotWithAStackOverflow()
        {
            var bytes = new byte[unknownKey.Length + 100_000 + 1];
            unknownKey.CopyTo(bytes, 0);
            Array.Fill(bytes, (byte)0x91, unknownKey.Length, 100_000);
            bytes[^1] = 0xc0;
            using var stream = new MemoryStream(bytes);
            var act = () => SnapshotReader.Read(stream);
            act.Should().Throw<MessagePackSerializationException>().WithMessage("*deeper*");
        }

        private static readonly byte[] hostile =
        [
            0x81, 0xa4, (byte)'P', (byte)'t', (byte)'r', (byte)'4', 0x81, 0xa4, (byte)'N', (byte)'e', (byte)'t',
            (byte)'s', 0xdd, 0x7f, 0xff, 0xff, 0xff
        ];

        private static byte[] AsBlockFile(byte[] payload)
        {
            payload.Length.Should().BeInRange(15, 127);
            byte[] block = [0xf0, (byte)(payload.Length - 15), .. payload];
            return [0x92, 0xc7, 0x01, 98, (byte)payload.Length, 0xc4, (byte)block.Length, .. block];
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public void ADeclaredCountOfIntMaxWithNoDataFailsCleanlyWithoutALargeAllocation(bool compressed)
        {
            var bytes = compressed ? AsBlockFile(hostile) : hostile;
            var before = GC.GetAllocatedBytesForCurrentThread();
            using var stream = new MemoryStream(bytes);
            var act = () => SnapshotReader.Read(stream);
            act.Should().Throw<Exception>();
            (GC.GetAllocatedBytesForCurrentThread() - before).Should()
                .BeLessThan(16 * 1024 * 1024, "the count is not trusted");
        }
    }
}