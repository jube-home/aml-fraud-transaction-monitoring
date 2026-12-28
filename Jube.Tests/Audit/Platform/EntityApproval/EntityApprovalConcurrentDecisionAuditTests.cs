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

using System.Linq;
using System.Threading;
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
    public sealed class EntityApprovalConcurrentDecisionAuditTests(DatabaseFixture fixture)
    {
        [Fact]
        public async Task TwoApprovalsOfTheSameVersionByTheSameCheckerLeaveExactlyOneRowAndTheLoserIsRefusedAsync()
        {
            var tenant = await ApprovalSeed.TenantOfAsync(fixture, fixture.Seed.UserWithPermission);
            var ids = new int[8];

            for (var i = 0; i < ids.Length; i++)
            {
                ids[i] = await ApprovalSeed.RequestXPathAsync(fixture, "ZzTestConcurrentMaker", tenant);
            }

            var outcomes = new System.Collections.Concurrent.ConcurrentBag<string>();

            var tasks = ids.SelectMany(id =>
            {
                // codeql[cs/local-not-disposed]
                var barrier = new Barrier(2);

                return new[] { Task.Run(() => ApproveAsync(id, barrier)), Task.Run(() => ApproveAsync(id, barrier)) };
            });

            await Task.WhenAll(tasks);

            foreach (var id in ids)
            {
                (await ApprovalSeed.LiveRowsAsync(fixture, id)).Should().Be(1);
            }

            outcomes.Count(c => c == "approved").Should().Be(ids.Length);

            return;

            async Task ApproveAsync(int id, Barrier barrier)
            {
                await using var db = fixture.GetDbContext();
                var service = await ApprovalSeed.ServiceAsync(db, fixture.Seed.UserWithPermission, 2);
                barrier.SignalAndWait();

                try
                {
                    await service.ApproveAsync(EntityApprovalKind.EntityAnalysisModelRequestXPath, id, 1);
                    outcomes.Add("approved");
                }
                catch (ApprovalRefusedException)
                {
                    outcomes.Add("refused");
                }
            }
        }
    }
}