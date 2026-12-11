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
using System.Text;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Cache.Resp;
using Jube.Cache.Resp.Models;
using Jube.ResilientRespConnection.Interfaces;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Cache.Resp
{
    [Trait("Category", "Unit")]
    [Collection("JubeCache")]
    public sealed class CacheInvokeIdempotencyRepositoryTests
    {
        private const int Tenant = 7;
        private const string Hash = "9F86D081884C7D659A2FEAA0C55AD015A3BF4F1B2B0B822CD15D6C15B0F00A08";
        private const string OtherHash = "60303AE22B998861BCE3B28F33EEC1BE758A213C86C93C076DBE9F558C11C752";
        private const string Key = "2C26B46B68FFC68FF99B453C1D30413413422D706483BFA0F98A5E886266E7AE";
        private static readonly TimeSpan lease = TimeSpan.FromSeconds(60);
        private static readonly DateTime now = new(2026, 11, 26, 12, 0, 0, DateTimeKind.Utc);
        private static readonly DateTime referenceDate = new(2026, 11, 26, 11, 0, 0, DateTimeKind.Utc);
        private readonly FakeHybridResilientRespDatabase fake = new();
        private readonly Guid model = Guid.NewGuid();

        private CacheInvokeIdempotencyRepository Repository()
        {
            return new CacheInvokeIdempotencyRepository(fake, TestLog.NoOp);
        }

        private Task<InvokeIdempotencyClaim> ClaimAsync(Guid entryGuid, DateTime? at = null, int tenant = Tenant,
            Guid? modelGuid = null, string hash = Hash, DateTime? reference = null, string? key = null)
        {
            return Repository().TryClaimAsync(tenant, modelGuid ?? model, hash, entryGuid,
                reference ?? referenceDate, lease, at ?? now, key);
        }

        [Fact]
        public async Task AKeyBoundToOneBodyRefusesAnotherBodyAndLeavesNoClaimForItAsync()
        {
            var first = Guid.NewGuid();

            var won = await ClaimAsync(first, key: Key);
            var mismatch = await ClaimAsync(Guid.NewGuid(), hash: OtherHash, key: Key);
            var withoutKey = await ClaimAsync(Guid.NewGuid(), hash: OtherHash);

            won.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Claimed, first, Key));
            mismatch.Outcome.Should().Be(InvokeIdempotencyOutcome.KeyMismatch);
            withoutKey.Outcome.Should().Be(InvokeIdempotencyOutcome.Claimed);
        }

        [Fact]
        public async Task TheSameKeyWithTheSameBodyIsAnOrdinaryDuplicateAsync()
        {
            var first = Guid.NewGuid();

            await ClaimAsync(first, key: Key);

            (await ClaimAsync(Guid.NewGuid(), key: Key)).Should()
                .Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.InFlight, first));
        }

        [Fact]
        public async Task ReleasingAClaimFreesItsKeyForAnotherBodyAsync()
        {
            await ClaimAsync(Guid.NewGuid(), key: Key);
            await Repository().ReleaseAsync(Tenant, model, Hash, Key);

            (await ClaimAsync(Guid.NewGuid(), hash: OtherHash, key: Key)).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.Claimed);
        }

        [Fact]
        public async Task TheKeyStaysBoundThroughCompletionFailureAndTakeoverAsync()
        {
            var first = Guid.NewGuid();

            await ClaimAsync(first, key: Key);
            await Repository().FailAsync(Tenant, model, Hash, first, now, Key);

            var takeover = await ClaimAsync(Guid.NewGuid(), now.AddSeconds(1));

            await Repository().CompleteAsync(Tenant, model, Hash, first, [1], "application/json", TimeSpan.Zero,
                now.AddSeconds(2), takeover.IdempotencyKeyHash);

            takeover.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.TakenOver, first, Key));

            (await ClaimAsync(Guid.NewGuid(), now.AddSeconds(3), hash: OtherHash, key: Key)).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.KeyMismatch);
        }

        [Fact]
        public async Task PurgeFreesTheKeyOfARecordItRemovesAsync()
        {
            await ClaimAsync(Guid.NewGuid(), reference: referenceDate.AddDays(-10), at: now.AddDays(-10), key: Key);

            await Repository().DeleteByReferenceDateAsync(Tenant, model, referenceDate.AddDays(-1), 100,
                TimeSpan.FromHours(1), now);

            (await ClaimAsync(Guid.NewGuid(), hash: OtherHash, key: Key)).Outcome.Should()
                .Be(InvokeIdempotencyOutcome.Claimed);
        }

        [Fact]
        public async Task TheFirstClaimWinsAndTheSecondIsToldTheOriginalIsInFlightAsync()
        {
            var first = Guid.NewGuid();

            var won = await ClaimAsync(first);
            var lost = await ClaimAsync(Guid.NewGuid());

            won.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Claimed, first));
            lost.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.InFlight, first));
        }

        [Fact]
        public async Task ACompletedRequestIsReportedWithItsGuidAndItsResponseCanBeReplayedAsync()
        {
            var first = Guid.NewGuid();
            var body = "{\"responseElevation\":1}"u8.ToArray();

            await ClaimAsync(first);

            await Repository().CompleteAsync(Tenant, model, Hash, first, body, "application/json",
                TimeSpan.FromSeconds(300), now);

            var duplicate = await ClaimAsync(Guid.NewGuid(), now.AddHours(5));
            var response = await Repository().GetResponseAsync(Tenant, model, first);

            duplicate.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Completed, first));
            response.Should().NotBeNull();
            response.Body.Should().Equal(body);
            response.ContentType.Should().Be("application/json");
        }

        [Fact]
        public async Task NoResponseIsHeldWhenTheReplayWindowIsZeroAsync()
        {
            var first = Guid.NewGuid();

            await ClaimAsync(first);

            await Repository().CompleteAsync(Tenant, model, Hash, first, [1, 2, 3], "application/json",
                TimeSpan.Zero, now);

            (await Repository().GetResponseAsync(Tenant, model, first)).Should().BeNull();
            (await ClaimAsync(Guid.NewGuid())).Outcome.Should().Be(InvokeIdempotencyOutcome.Completed);
        }

        [Fact]
        public async Task AFailedRequestIsTakenOverOnceWithTheOriginalGuidAsync()
        {
            var first = Guid.NewGuid();

            await ClaimAsync(first);
            await Repository().FailAsync(Tenant, model, Hash, first, now.AddSeconds(1));

            var retry = await ClaimAsync(Guid.NewGuid(), now.AddSeconds(2));
            var concurrent = await ClaimAsync(Guid.NewGuid(), now.AddSeconds(2));

            retry.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.TakenOver, first));
            concurrent.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.InFlight, first));
        }

        [Fact]
        public async Task ATakenOverRequestThatFailsAgainCanBeTakenOverAgainAsync()
        {
            var first = Guid.NewGuid();

            await ClaimAsync(first);
            await Repository().FailAsync(Tenant, model, Hash, first, now.AddSeconds(1));
            await ClaimAsync(Guid.NewGuid(), now.AddSeconds(2));
            await Repository().FailAsync(Tenant, model, Hash, first, now.AddSeconds(3));

            var second = await ClaimAsync(Guid.NewGuid(), now.AddSeconds(4));

            second.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.TakenOver, first));
        }

        [Fact]
        public async Task AnInFlightRequestIsOnlyTakenOverOnceItsLeaseHasPassedAsync()
        {
            var first = Guid.NewGuid();

            await ClaimAsync(first);

            var withinLease = await ClaimAsync(Guid.NewGuid(), now.AddSeconds(59));
            var pastLease = await ClaimAsync(Guid.NewGuid(), now.AddSeconds(61));

            withinLease.Outcome.Should().Be(InvokeIdempotencyOutcome.InFlight);
            pastLease.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.TakenOver, first));
        }

        [Fact]
        public async Task AReleasedClaimLeavesNothingBehindAndTheNextRequestClaimsAfreshAsync()
        {
            var second = Guid.NewGuid();

            await ClaimAsync(Guid.NewGuid());
            await Repository().ReleaseAsync(Tenant, model, Hash);

            var claim = await ClaimAsync(second);

            claim.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Claimed, second));
        }

        [Fact]
        public async Task TheSameBodyIsIndependentAcrossTenantsAndModelsAsync()
        {
            await ClaimAsync(Guid.NewGuid());

            var otherTenant = await ClaimAsync(Guid.NewGuid(), tenant: Tenant + 1);
            var otherModel = await ClaimAsync(Guid.NewGuid(), modelGuid: Guid.NewGuid());

            otherTenant.Outcome.Should().Be(InvokeIdempotencyOutcome.Claimed);
            otherModel.Outcome.Should().Be(InvokeIdempotencyOutcome.Claimed);
        }

        [Fact]
        public async Task ACacheFailureIsReportedAsUnavailableAndNeverAsADuplicateOrAClaimAsync()
        {
            fake.ThrowOnMethod = nameof(IHybridResilientRespDatabase.KeyFieldSetAsync);

            var claim = await ClaimAsync(Guid.NewGuid());

            claim.Outcome.Should().Be(InvokeIdempotencyOutcome.Unavailable);
        }

        [Fact]
        public async Task AClaimThatCannotBeIndexedForPurgeIsWithdrawnAsync()
        {
            fake.ThrowOnMethod = nameof(IHybridResilientRespDatabase.SortedSetAddAsync);

            var refused = await ClaimAsync(Guid.NewGuid());

            fake.ThrowOnMethod = null;

            var next = Guid.NewGuid();
            var claim = await ClaimAsync(next);

            refused.Outcome.Should().Be(InvokeIdempotencyOutcome.Unavailable);
            claim.Should().Be(new InvokeIdempotencyClaim(InvokeIdempotencyOutcome.Claimed, next));
        }

        [Fact]
        public async Task PurgeRemovesRecordsOlderThanTheThresholdAndKeepsTheRestAsync()
        {
            const string oldHash = "OLD";
            const string newHash = "NEW";

            await ClaimAsync(Guid.NewGuid(), hash: oldHash, reference: referenceDate.AddDays(-10),
                at: now.AddDays(-10));

            await ClaimAsync(Guid.NewGuid(), hash: newHash, reference: referenceDate, at: now);

            var deleted = await Repository().DeleteByReferenceDateAsync(Tenant, model,
                referenceDate.AddDays(-1), 100, TimeSpan.FromHours(1), now);

            deleted.Should().Be(1);
            (await ClaimAsync(Guid.NewGuid(), hash: oldHash)).Outcome.Should().Be(InvokeIdempotencyOutcome.Claimed);
            (await ClaimAsync(Guid.NewGuid(), hash: newHash)).Outcome.Should().Be(InvokeIdempotencyOutcome.InFlight);
        }

        [Fact]
        public async Task PurgeKeepsABackDatedRecordUntilTheMinimumRetentionHasPassedAsync()
        {
            await ClaimAsync(Guid.NewGuid(), reference: referenceDate.AddDays(-10), at: now);

            var early = await Repository().DeleteByReferenceDateAsync(Tenant, model, referenceDate.AddDays(-1),
                100, TimeSpan.FromHours(1), now.AddMinutes(30));

            var stillHeld = await ClaimAsync(Guid.NewGuid(), now.AddSeconds(30));

            var late = await Repository().DeleteByReferenceDateAsync(Tenant, model, referenceDate.AddDays(-1),
                100, TimeSpan.FromHours(1), now.AddHours(2));

            early.Should().Be(0);
            stillHeld.Outcome.Should().NotBe(InvokeIdempotencyOutcome.Claimed);
            late.Should().Be(1);
        }

        [Fact]
        public async Task PurgeWorksThroughMoreRecordsThanOneBatchAsync()
        {
            for (var i = 0; i < 25; i++)
            {
                await ClaimAsync(Guid.NewGuid(), hash: $"H{i}", reference: referenceDate.AddDays(-10),
                    at: now.AddDays(-10));
            }

            var deleted = await Repository().DeleteByReferenceDateAsync(Tenant, model, referenceDate.AddDays(-1),
                10, TimeSpan.FromHours(1), now);

            deleted.Should().Be(25);
        }

        [Fact]
        public void TheRecordSurvivesARoundTripAndRejectsMalformedBytes()
        {
            var record = new InvokeIdempotencyRecord(Guid.NewGuid(), InvokeIdempotencyState.Failed, 1234567890123);

            InvokeIdempotencyRecord.TryParse(record.ToBytes(), out var parsed).Should().BeTrue();
            parsed.Should().Be(record);
            var keyed = record with { IdempotencyKeyHash = Key };

            InvokeIdempotencyRecord.TryParse(keyed.ToBytes(), out var parsedKeyed).Should().BeTrue();
            parsedKeyed.Should().Be(keyed);
            InvokeIdempotencyRecord.TryParse(new byte[24], out _).Should().BeFalse();
            InvokeIdempotencyRecord.TryParse(new byte[25], out _).Should().BeFalse();
        }
    }
}
