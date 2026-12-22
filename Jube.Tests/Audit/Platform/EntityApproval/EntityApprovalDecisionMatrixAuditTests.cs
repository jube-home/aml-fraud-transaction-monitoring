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
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Repository.Models;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Test.Audit.Platform.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Audit.Platform.EntityApproval
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityApprovalDecisionMatrixAuditTests(DatabaseFixture fixture)
    {
        private const EntityApprovalKind Kind = EntityApprovalKind.EntityAnalysisModelRequestXPath;

        private async Task<(int Id, int Tenant)> SeedAsync(string maker)
        {
            var tenant = await ApprovalSeed.TenantOfAsync(fixture, fixture.Seed.UserWithPermission);

            return (await ApprovalSeed.RequestXPathAsync(fixture, maker, tenant), tenant);
        }

        private async Task<string> RefusalAsync(Func<Jube.Service.EntityApproval.EntityApprovalService, Task> action,
            string user, int required = 1)
        {
            await using var db = fixture.GetDbContext();
            var service = await ApprovalSeed.ServiceAsync(db, user, required);

            var act = () => action(service);

            var thrown = await act.Should().ThrowAsync<ApprovalRefusedException>();

            return thrown.Which.Message + " | " + string.Join(" | ", thrown.Which.Reasons);
        }

        [Fact]
        public async Task TheMakerIsRecognisedWhateverTheCaseOfTheirNameAsync()
        {
            var (id, _) = await SeedAsync(fixture.Seed.UserWithPermission.ToUpperInvariant());

            var reasons = await RefusalAsync(s => s.ApproveAsync(Kind, id, 1), fixture.Seed.UserWithPermission);

            reasons.Should().Contain("cannot approve their own change");
            (await ApprovalSeed.LiveRowsAsync(fixture, id)).Should().Be(0);
        }

        [Fact]
        public async Task ASecondCheckerCannotApproveOrRejectAVersionAlreadyInEffectAsync()
        {
            var (id, _) = await SeedAsync("ZzTestMakerA");

            await using (var db = fixture.GetDbContext())
            {
                await (await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserWithPermission)).ApproveAsync(Kind, id, 1);
            }

            (await RefusalAsync(s => s.ApproveAsync(Kind, id, 1), fixture.Seed.UserBothTenants))
                .Should().Contain("This version is already in effect.");
            (await RefusalAsync(s => s.RejectAsync(Kind, id, 1), fixture.Seed.UserBothTenants))
                .Should().Contain("in effect");
            (await ApprovalSeed.LiveRowsAsync(fixture, id)).Should().Be(1);
        }

        [Fact]
        public async Task ARejectedVersionCannotBeRejectedAgainAndNoSecondRowIsWrittenAsync()
        {
            var (id, _) = await SeedAsync("ZzTestMakerB");

            await using (var db = fixture.GetDbContext())
            {
                await (await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserWithPermission)).RejectAsync(Kind, id, 1);
            }

            (await RefusalAsync(s => s.RejectAsync(Kind, id, 1), fixture.Seed.UserBothTenants))
                .Should().Contain("This version is already rejected.");
            (await ApprovalSeed.LiveRowsAsync(fixture, id)).Should().Be(1);
        }

        [Fact]
        public async Task ACheckerOfAnotherTenantFindsNothingAndWritesNothingAsync()
        {
            var (id, _) = await SeedAsync("ZzTestMakerC");
            await using var db = fixture.GetDbContext();
            var service = await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserTenantB);

            var approve = () => service.ApproveAsync(Kind, id, 1);

            await approve.Should().ThrowAsync<KeyNotFoundException>();
            (await ApprovalSeed.LiveRowsAsync(fixture, id)).Should().Be(0);
        }

        [Fact]
        public async Task AUserWithoutThePermissionWritesNothingAsync()
        {
            var (id, _) = await SeedAsync("ZzTestMakerD");
            await using var db = fixture.GetDbContext();
            var service = await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserWithoutPermission);

            var approve = () => service.ApproveAsync(Kind, id, 1);

            await approve.Should().ThrowAsync<EntityApprovalForbiddenException>();
            (await ApprovalSeed.LiveRowsAsync(fixture, id)).Should().Be(0);
        }

        [Fact]
        public async Task WithTwoApprovalsRequiredOneApprovalLeavesItPendingAndTheSameCheckerIsRefusedASecondAsync()
        {
            var (id, _) = await SeedAsync("ZzTestMakerE");

            await using (var db = fixture.GetDbContext())
            {
                await (await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserWithPermission, 2)).ApproveAsync(Kind, id,
                    1);
            }

            (await RefusalAsync(s => s.ApproveAsync(Kind, id, 1), fixture.Seed.UserWithPermission, 2))
                .Should().Contain("You have already approved this version.");

            (await ApprovalSeed.LiveRowsAsync(fixture, id)).Should().Be(1);

            await using (var db = fixture.GetDbContext())
            {
                await (await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserBothTenants, 2)).RejectAsync(Kind, id, 1);
            }

            (await RefusalAsync(s => s.ApproveAsync(Kind, id, 1), fixture.Seed.UserBothTenants, 2))
                .Should().Contain("rejected");
        }

        [Fact]
        public async Task ANoteOfExactlyTheLimitIsStoredInFullAsync()
        {
            var (id, _) = await SeedAsync("ZzTestMakerF");
            var note = new string('n', 1000);

            await using var db = fixture.GetDbContext();
            var rejection = await (await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserWithPermission))
                .RejectAsync(Kind, id, 1, note);

            rejection.Note.Should().HaveLength(1000);
        }
    }
}