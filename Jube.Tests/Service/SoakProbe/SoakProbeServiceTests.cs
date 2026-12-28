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
using System.Runtime.CompilerServices;
using System.Threading;
using FluentAssertions;
using Jube.Service.Exceptions.SoakProbe;
using Jube.Service.SoakProbe;
using Xunit;

namespace Jube.Test.Service.SoakProbe;

[Collection("WallClock")]
[Trait("Category", "Unit")]
public sealed class SoakProbeServiceTests
{
    private const int Megabyte = 1048576;

    private static byte[]? garbage;

    private static SoakProbeService NewService(long maximumTotalBytes = SoakProbeRetention.MaximumTotalBytes)
    {
        return new SoakProbeService(new SoakProbeRetention(maximumTotalBytes));
    }

    [MethodImpl(MethodImplOptions.NoInlining)]
    private static void Hold(int bytes)
    {
        garbage = new byte[bytes];
        garbage[0] = 1;
    }

    [Fact]
    public void CollectPopulatesEveryReading()
    {
        var before = DateTime.UtcNow;

        var reading = NewService().Collect(CancellationToken.None);

        reading.Utc.Should().BeOnOrAfter(before).And.BeOnOrBefore(DateTime.UtcNow);
        reading.Machine.Should().Be(Environment.MachineName);
        reading.Pid.Should().Be(Environment.ProcessId);
        reading.ProcessStartedUtc.Should().BeBefore(reading.Utc);
        reading.LiveBytes.Should().BePositive();
        reading.Gen2Bytes.Should().BeGreaterThanOrEqualTo(0);
        reading.LohBytes.Should().BeGreaterThanOrEqualTo(0);
        reading.PohBytes.Should().BeGreaterThanOrEqualTo(0);
        reading.FragmentedBytes.Should().BeGreaterThanOrEqualTo(0);
        reading.CommittedBytes.Should().BePositive();
        reading.WorkingSetBytes.Should().BePositive();
        reading.PrivateBytes.Should().BePositive();
        reading.ThreadCount.Should().BePositive();
        reading.TimerCount.Should().BeGreaterThanOrEqualTo(0);
        reading.OpenHandles.Should().BeGreaterThanOrEqualTo(-1);
        reading.FinalizationPending.Should().BeGreaterThanOrEqualTo(0);
        reading.PinnedObjects.Should().BeGreaterThanOrEqualTo(0);
        reading.Gen2Collections.Should().BePositive("the probe forces generation 2 collections");
        reading.RetainedBytes.Should().Be(0);
    }

    [Fact]
    public void CollectForcesGenerationTwoCollections()
    {
        var service = NewService();
        var first = service.Collect(CancellationToken.None);

        var second = service.Collect(CancellationToken.None);

        second.Gen2Collections.Should().BeGreaterThanOrEqualTo(first.Gen2Collections + 2);
    }

    [Fact]
    public void LiveBytesFallWhenTheGarbageIsDropped()
    {
        var service = NewService();

        Hold(128 * Megabyte);
        var held = service.Collect(CancellationToken.None);

        // codeql[cs/static-field-written-by-instance]
        garbage = null;
        var dropped = service.Collect(CancellationToken.None);

        (held.LiveBytes - dropped.LiveBytes).Should().BeGreaterThan(64L * Megabyte);
    }

    [Fact]
    public void RetainRaisesLiveBytesByAboutTheBytesGivenAndReportsTheTotal()
    {
        var service = NewService();

        var retained = service.Retain(64 * Megabyte);
        var after = service.Collect(CancellationToken.None);

        retained.Retained.Should().Be(64 * Megabyte);
        retained.RetainedBytes.Should().Be(64 * Megabyte);
        after.RetainedBytes.Should().Be(64 * Megabyte);
        after.LiveBytes.Should().BeGreaterThan(48L * Megabyte);
    }

    [Fact]
    public void RetainAccumulatesTheTotalAcrossCalls()
    {
        var service = NewService();

        service.Retain(1000);
        var second = service.Retain(2000);

        second.Retained.Should().Be(2000);
        second.RetainedBytes.Should().Be(3000);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(long.MinValue)]
    [InlineData(SoakProbeRetention.MaximumBytesPerCall + 1)]
    [InlineData(long.MaxValue)]
    public void RetainRefusesBytesOutsideTheRangeAndRetainsNothing(long bytes)
    {
        var retention = new SoakProbeRetention();
        var service = new SoakProbeService(retention);

        var act = () => service.Retain(bytes);

        act.Should().Throw<RetainBytesOutOfRangeException>().Which.Code.Should().Be("RetainBytesOutOfRange");
        retention.Total.Should().Be(0);
    }

    [Fact]
    public void RetainAcceptsTheLowerAndUpperBoundOfOneCall()
    {
        var retention = new SoakProbeRetention();

        retention.Retain(SoakProbeRetention.MinimumBytesPerCall).Should().Be(1);
        retention.Retain(SoakProbeRetention.MaximumBytesPerCall).Should()
            .Be(1 + SoakProbeRetention.MaximumBytesPerCall);
    }

    [Fact]
    public void RetainRefusesACallThatWouldPassTheTotalCapAndKeepsTheTotal()
    {
        var retention = new SoakProbeRetention(1000);
        var service = new SoakProbeService(retention);

        service.Retain(600);

        var act = () => service.Retain(401);

        act.Should().Throw<RetainTotalExceededException>().Which.Code.Should().Be("RetainTotalExceeded");
        retention.Total.Should().Be(600);
        service.Retain(400).RetainedBytes.Should().Be(1000);
    }

    [Fact]
    public void TheTotalCapIsOneGigabyteAndOneCallIsSixtyFourMegabytes()
    {
        SoakProbeRetention.MaximumTotalBytes.Should().Be(1024L * Megabyte);
        SoakProbeRetention.MaximumBytesPerCall.Should().Be(64L * Megabyte);
    }

    [Fact]
    public void ACancelledRequestIsNotMeasured()
    {
        using var source = new CancellationTokenSource();
        source.Cancel();

        var token = source.Token;
        var act = () => NewService().Collect(token);

        act.Should().Throw<OperationCanceledException>();
    }
}