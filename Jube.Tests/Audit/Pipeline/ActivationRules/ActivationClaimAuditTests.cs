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
using FluentAssertions.Execution;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions;
using Jube.Test.Audit.Pipeline.Support;
using Jube.Test.Infrastructure;
using Xunit;
using Context = Jube.Engine.EntityAnalysisModelInvoke.Context.Context;

namespace Jube.Test.Audit.Pipeline.ActivationRules
{
    [Trait("Category", "Unit")]
    public sealed class ActivationClaimAuditTests
    {
        private static Context ContextFor(int tenant, Guid model, Guid entry)
        {
            var context = AuditContextBuilder.Create();
            context.EntityAnalysisModel.Instance.TenantRegistryId = tenant;
            context.EntityAnalysisModel.Instance.Guid = model;
            context.EntityAnalysisModelInstanceEntryPayload.EntityAnalysisModelInstanceEntryGuid = entry;

            return context;
        }

        [Fact]
        public async Task AClaimIsGrantedOncePerTenantModelRuleAndEntryAndRefusedOnTheRepeatAsync()
        {
            var cache = TestCacheService.Create(out var resp);
            var repository = cache.CacheActivationCaseIdempotencyRepository;
            var model = Guid.NewGuid();
            var entry = Guid.NewGuid();
            var rule = Guid.NewGuid();
            var first = ContextFor(1, model, entry);

            var granted = new[]
            {
                await first.ClaimActivationAsync(repository, rule),
                await ContextFor(1, model, Guid.NewGuid()).ClaimActivationAsync(repository, rule),
                await ContextFor(2, model, entry).ClaimActivationAsync(repository, rule),
                await first.ClaimActivationAsync(repository, Guid.NewGuid()),
                await first.ClaimActivationAsync(repository, rule)
            };

            using var scope = new AssertionScope();
            granted.Should().Equal(true, true, true, true, false);
            first.ActivationClaims.Should().HaveCount(2);
            (await resp.SetMembersAsync($"ActivationCaseIdempotency:1:{model:N}:{rule:N}")).Should()
                .Contain(m => m == entry.ToString("N"));
        }

        [Fact]
        public async Task ReleasingTheClaimsLetsTheSameEntryClaimAgainAsync()
        {
            var cache = TestCacheService.Create(out _);
            var repository = cache.CacheActivationCaseIdempotencyRepository;
            var context = ContextFor(1, Guid.NewGuid(), Guid.NewGuid());
            var rule = Guid.NewGuid();
            context.EntityAnalysisModel.Services.CacheService = cache;

            (await context.ClaimActivationAsync(repository, rule)).Should().BeTrue();
            await context.ReleaseActivationClaimsAsync();

            using var scope = new AssertionScope();
            context.ActivationClaims.Should().BeEmpty();
            (await context.ClaimActivationAsync(repository, rule)).Should().BeTrue();
        }
    }
}
