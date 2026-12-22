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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure.ModelScaffolding;
using Xunit;

namespace Jube.Test.Audit.Pipeline.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelIsolationAuditTests(ModelScaffoldFixture fixture) : IClassFixture<ModelScaffoldFixture>
    {
        [Fact]
        public async Task PayloadHistoryOfOneModelIsNotVisibleToAnotherModelForTheSameAccountAsync()
        {
            await using var one = await fixture.CreateIsolatedAsync(null, PrepareAsync);
            await using var two = await fixture.CreateIsolatedAsync(null, PrepareAsync);
            var account = AuditSyncRows.Unique();

            for (var i = 0; i < 3; i++)
            {
                await fixture.Api.InvokeAsync(one, AuditSyncRows.Payload(account));
            }

            var other = await fixture.Api.InvokeAsync(two, AuditSyncRows.Payload(account));

            other.NumberOf("Abstraction", "ZzTest_Count").Should().Be(1);

            return;

            Task RowsAsync(ModelScaffold s)
            {
                return AuditSyncRows.InsertAbstractionAsync(s.ModelId, "ZzTest Count", "Return True", 1, null);
            }

            async Task PrepareAsync(ModelScaffold s)
            {
                await AuditSyncRows.SoftDeleteAllAsync(s.ModelId, "EntityAnalysisModelAbstractionRule");
                await RowsAsync(s);
                await AuditSyncRows.ApproveAsync(s.ModelId);
            }
        }
    }
}