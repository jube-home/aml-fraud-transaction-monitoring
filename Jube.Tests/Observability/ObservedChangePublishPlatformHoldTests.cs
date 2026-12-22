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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.BackgroundJobs;
using Jube.BackgroundJobs.PlatformHold;
using Jube.Service.Observability;
using Jube.Service.Process;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure;
using log4net;
using Xunit;

namespace Jube.Test.Observability
{
    [Trait("Category", "Unit")]
    [Collection("PlatformHoldGate")]
    public sealed class ObservedChangePublishPlatformHoldTests : IDisposable
    {
        private static readonly ILog log = LogManager.GetLogger(typeof(ObservedChangePublishPlatformHoldTests));

        public ObservedChangePublishPlatformHoldTests()
        {
            PlatformHoldGate.Reset();
        }

        public void Dispose()
        {
            PlatformHoldGate.Reset();
        }

        private static ServiceChangeEvent Change()
        {
            return new ServiceChangeEvent("Area", 1, ServiceChangeKind.Updated, 1, null, "actor",
                DateTimeOffset.UtcNow, "-");
        }

        [Fact]
        public void AChangePublishWhileHeldIsSkippedAndNeverReachesTheBus()
        {
            var bus = new RecordingServiceChangeBus();
            var job = new BackgroundJobRegistry().Register("ZzHeldPublish" + Guid.NewGuid().ToString("N"),
                oneShot: true);

            PlatformHoldGate.Set(true);

            ObservedChangePublish.FireAndForget(job, bus, Change(), log, "test");
            ObservedChangePublish.FireAndForget(bus, Change(), log, "test");

            bus.Events.Should().BeEmpty();
            job.Sample().Runs.Should().Be(0);
        }

        [Fact]
        public void AChangePublishAfterTheReleaseGoesOutAgain()
        {
            var bus = new RecordingServiceChangeBus();

            PlatformHoldGate.Set(true);
            ObservedChangePublish.FireAndForget(bus, Change(), log, "test");
            PlatformHoldGate.Set(false);
            ObservedChangePublish.FireAndForget(bus, Change(), log, "test");

            bus.Events.Should().ContainSingle();
        }

        [Fact]
        public void AnOperationScopeThatEndsWhileHeldPublishesNothing()
        {
            var bus = new RecordingServiceChangeBus();

            PlatformHoldGate.Set(true);

            using (var scope = OperationScope.Start("PlatformHold", "Set", "landlord", null, log, log, bus))
            {
                scope.Entity(7);
                scope.Updated();
            }

            bus.Events.Should().BeEmpty();

            PlatformHoldGate.Set(false);

            using (var scope = OperationScope.Start("PlatformHold", "Set", "landlord", null, log, log, bus))
            {
                scope.Entity(7);
                scope.Updated();
            }

            bus.Events.Should().ContainSingle();
        }

        [Fact]
        public void AnAnnouncementWhileHeldIsSkippedNotQueued()
        {
            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.Zero);

            PlatformHoldGate.Set(true);
            announcer.AnnounceProcess(1, 10);

            bus.Events.Should().BeEmpty();

            PlatformHoldGate.Set(false);
            announcer.AnnounceProcess(1, 10);

            bus.Events.Should().HaveCount(3);
        }

        [Fact]
        public async Task ATrailingAnnouncementThatFallsDueWhileHeldIsDroppedAndTheSlotIsFreedAsync()
        {
            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.FromMilliseconds(300));

            announcer.AnnounceDecision(1, 10);
            announcer.AnnounceDecision(1, 11);

            bus.Of("CaseDecisionRequest").Should().ContainSingle();

            PlatformHoldGate.Set(true);

            await Task.Delay(800);

            bus.Of("CaseDecisionRequest").Should().ContainSingle("the trailing announcement was dropped while held");

            PlatformHoldGate.Set(false);
            announcer.AnnounceDecision(1, 12);

            bus.Of("CaseDecisionRequest").Should().HaveCount(2, "the slot was freed and the next change goes out");
        }
    }
}