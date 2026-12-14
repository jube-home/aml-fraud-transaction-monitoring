/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Process;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.Transient;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class ProcessChangeAnnouncerTests
    {
        [Fact]
        public void WithNoWindowEveryAnnouncementIsPublishedAtOnceAndScopedToItsTenant()
        {
            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.Zero);

            announcer.AnnounceProcess(1, 10);
            announcer.AnnounceProcess(2, 20);

            bus.Events.Should().HaveCount(6);
            bus.Events.Where(e => e.TenantRegistryId == 1).Should().OnlyContain(e => e.EntityId == 10);
            bus.Events.Where(e => e.TenantRegistryId == 2).Should().OnlyContain(e => e.EntityId == 20);
            bus.Events.Select(e => e.Area).Distinct().Should().BeEquivalentTo("ProcessTask", "ProcessInstance",
                "ProcessSearch");
            bus.Events.Should().OnlyContain(e => e.Actor == ProcessChangeAnnouncer.Actor);
        }

        [Fact]
        public async Task ABurstInsideTheWindowIsPublishedOnceAtOnceAndOnceMoreWhenTheWindowClosesAsync()
        {
            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.FromMilliseconds(300));

            for (var i = 0; i < 25; i++)
            {
                announcer.AnnounceDecision(1, 10 + i);
            }

            bus.Of("CaseDecisionRequest").Should().ContainSingle("the first change goes out immediately");

            await Task.Delay(700);
            await TransientStep.HoldsAsync(() => bus.Of("CaseDecisionRequest").Count >= 2, TimeSpan.FromSeconds(30));

            var all = bus.Of("CaseDecisionRequest");

            all.Should().HaveCount(2, "the other 24 collapse into one trailing announcement");
            all[1].EntityId.Should().BeNull("the trailing one covers several cases, so it names none");
        }

        [Fact]
        public async Task TenantsAndAreasAreCoalescedIndependentlyOfEachOtherAsync()
        {
            var bus = new RecordingServiceChangeBus();
            var announcer = new ProcessChangeAnnouncer(bus, TimeSpan.FromMilliseconds(300));

            announcer.AnnounceDecision(1, 5);
            announcer.AnnounceDecision(2, 5);
            announcer.AnnounceProcess(1, 5);
            announcer.AnnounceDecision(1, 5);

            await Task.Delay(700);
            await TransientStep.HoldsAsync(
                () => bus.Of("CaseDecisionRequest").Count(e => e.TenantRegistryId == 1) >= 2,
                TimeSpan.FromSeconds(30));

            bus.Of("CaseDecisionRequest").Count(e => e.TenantRegistryId == 1).Should().Be(2);
            bus.Of("CaseDecisionRequest").Count(e => e.TenantRegistryId == 2).Should().Be(1);
            bus.Of("CaseDecisionRequest").Last(e => e.TenantRegistryId == 1).EntityId.Should().Be(5,
                "a trailing announcement for one case still names it");
            bus.Of("ProcessTask").Should().ContainSingle();
        }

        private static readonly TimeSpan settle = TimeSpan.FromMilliseconds(200);

        private static ProcessChangeAnnouncer Settling(RecordingServiceChangeBus bus)
        {
            return new ProcessChangeAnnouncer(bus, TimeSpan.Zero, settle: settle);
        }

        [Fact]
        public async Task AProcessAnnouncementIsFollowedByExactlyOneMoreSetAfterItHasSettledAsync()
        {
            var bus = new RecordingServiceChangeBus();

            Settling(bus).AnnounceProcess(1, 10);

            bus.Events.Should().HaveCount(3);

            await Task.Delay(900);
            await TransientStep.HoldsAsync(() => bus.Events.Count >= 6, TimeSpan.FromSeconds(30));

            bus.Events.Should().HaveCount(6, "the trailing set does not schedule another");
            bus.Events.Skip(3).Select(e => e.Area).Should().BeEquivalentTo("ProcessTask", "ProcessInstance",
                "ProcessSearch");
            bus.Events.Should().OnlyContain(e => e.TenantRegistryId == 1 && e.EntityId == 10);
        }

        [Fact]
        public async Task ABurstOfProcessAnnouncementsHasOneSettledSetAsync()
        {
            var bus = new RecordingServiceChangeBus();
            var announcer = Settling(bus);

            for (var i = 0; i < 5; i++)
            {
                announcer.AnnounceProcess(1, 10);
            }

            await Task.Delay(900);
            await TransientStep.HoldsAsync(() => bus.Of("ProcessTask").Count >= 6, TimeSpan.FromSeconds(30));

            bus.Of("ProcessTask").Should().HaveCount(6);
        }

        [Fact]
        public async Task AZeroSettleTimeSendsNothingLaterAsync()
        {
            var bus = new RecordingServiceChangeBus();

            new ProcessChangeAnnouncer(bus, TimeSpan.Zero, settle: TimeSpan.Zero).AnnounceProcess(1, 10);

            await Task.Delay(500);

            bus.Events.Should().HaveCount(3);
        }

        [Fact]
        public async Task ADecisionAnnouncementHasNoSettledSetAsync()
        {
            var bus = new RecordingServiceChangeBus();

            Settling(bus).AnnounceDecision(1, 10);

            await Task.Delay(900);

            bus.Events.Should().ContainSingle();
        }

        [Fact]
        public async Task EachTenantSettlesOnItsOwnAndNamesTheCaseOnlyWhenEveryCallAgreedAsync()
        {
            var bus = new RecordingServiceChangeBus();
            var announcer = Settling(bus);

            announcer.AnnounceProcess(1, 10);
            announcer.AnnounceProcess(1, 10);
            announcer.AnnounceProcess(2, 20);
            announcer.AnnounceProcess(2, 21);

            await Task.Delay(900);
            await TransientStep.HoldsAsync(() => bus.Of("ProcessTask").Count >= 6, TimeSpan.FromSeconds(30));

            var tasks = bus.Of("ProcessTask");

            tasks.Where(e => e.TenantRegistryId == 1).Should().HaveCount(3);
            tasks.Last(e => e.TenantRegistryId == 1).EntityId.Should().Be(10);
            tasks.Where(e => e.TenantRegistryId == 2).Should().HaveCount(3);
            tasks.Last(e => e.TenantRegistryId == 2).EntityId.Should().BeNull();
        }

        [Fact]
        public void TheDefaultSettleTimeIsThreeSeconds()
        {
            ProcessChangeAnnouncer.DefaultSettle.Should().Be(TimeSpan.FromSeconds(3));
        }

        [Theory]
        [InlineData("4812", 4812)]
        [InlineData("approval:3:7", null)]
        [InlineData(null, null)]
        [InlineData("", null)]
        public void OnlyANumericBusinessKeyNamesACase(string? businessKey, int? expected)
        {
            ProcessChangeAnnouncer.CaseOf(businessKey).Should().Be(expected);
        }
    }
}
