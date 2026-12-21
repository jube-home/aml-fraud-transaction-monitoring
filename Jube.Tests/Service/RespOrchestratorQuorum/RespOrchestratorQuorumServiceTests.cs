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
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Helpers.Exceptions;
using Jube.Data.Repository.Models;
using Jube.Service.Exceptions.RespOrchestratorQuorum;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.RespOrchestratorQuorum;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.RespOrchestratorQuorum
{
    using RespOrchestratorQuorumService = RespOrchestratorQuorumService;

    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RespOrchestratorQuorumServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var id in createdIds)
            {
                await dbContext.RespOrchestratorQuorum.Where(w => w.Id == id).DeleteAsync();
            }
        }

        private static Task<RespOrchestratorQuorumService> BuildServiceAsync(
            DbContext dbContext, string? userName, ILog? log = null, ILog? auditLog = null,
            IServiceChangeBus? serviceChangeBus = null)
        {
            return RespOrchestratorQuorumService.CreateAsync(
                dbContext, userName, log ?? TestLog.NoOp, localizers, serviceChangeBus ?? new NullServiceChangeBus(),
                auditLog ?? TestLog.NoOp);
        }

        private static string Tag()
        {
            return $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";
        }

        private async Task<int> CreateEntryAsync(DbContext dbContext, string cluster, string suffix,
            DateTime? at = null, long? lag = null, int redundancy = 1, int state = 1, int? evidence = null,
            string endpoint = "resp1:6379")
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.RespOrchestratorQuorum
            {
                CreatedDate = at ?? DateTime.UtcNow, Instance = $"{cluster}{suffix}", ClusterName = cluster,
                EtcdQuorumMet = true, EtcdMembersHealthy = 5, ObserversLive = 3, NodesReachable = 4,
                ReplicasAttached = 3, MaximumReplicaLagBytes = lag, ModeId = (int)RespOrchestratorMode.Act,
                RedundancyId = redundancy, QuorumStateId = state, EvidenceId = evidence, PrimaryEndpoint = endpoint
            }).ConfigureAwait(false);

            createdIds.Add(id);

            return id;
        }

        [Fact]
        public async Task ListReturnsMostRecentFirstAndProjectsFieldsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tag = Tag();
            var firstId = await CreateEntryAsync(dbContext, tag, "a");
            var secondId = await CreateEntryAsync(dbContext, tag, "b");

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var result = await service.ListAsync(search: tag);

            result.Rows.Select(r => r.Id).Should().Equal(secondId, firstId);
            result.Rows[0].ClusterName.Should().Be(tag);
            result.Rows[0].Instance.Should().Be($"{tag}b");
        }

        [Fact]
        public async Task ListClampsTakeToOneHundredThousandAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            var result = await service.ListAsync(500000);

            result.Rows.Count.Should().BeLessOrEqualTo(100000);
        }

        [Fact]
        public async Task ListWithoutPermissionThrowsForbiddenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
        }

        [Fact]
        public async Task NonLandlordHoldingEverySpecificationIsForbiddenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
        }

        [Fact]
        public async Task CreateWithNullUserNameThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, null));
        }

        [Fact]
        public async Task CreateWithUnknownTenantThrowsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UnknownUser));
        }

        [Fact]
        public async Task ListDefaultsToTheLastHourAndHonoursFromAndToAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tag = Tag();
            await CreateEntryAsync(dbContext, tag, "old", DateTime.UtcNow.AddHours(-2));
            await CreateEntryAsync(dbContext, tag, "new");

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.ListAsync(search: tag)).Rows.Should().ContainSingle()
                .Which.Instance.Should().Be($"{tag}new");
            (await service.ListAsync(search: tag, from: DateTime.UtcNow.AddHours(-3))).Rows.Should().HaveCount(2);
            (await service.ListAsync(search: tag, from: DateTime.UtcNow.AddHours(-3),
                    to: DateTime.UtcNow.AddHours(-1))).Rows.Should().ContainSingle()
                .Which.Instance.Should().Be($"{tag}old");
        }

        [Fact]
        public async Task ListSortsByInstanceAndRefusesAnUnknownSortAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tag = Tag();
            await CreateEntryAsync(dbContext, tag, "b");
            await CreateEntryAsync(dbContext, tag, "a");

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.ListAsync(search: tag.ToUpperInvariant(), sortField: "instance", sortDirection: "ASC"))
                .Rows.Select(r => r.Instance).Should().Equal($"{tag}a", $"{tag}b");

            var direction = () => service.ListAsync(search: tag, sortField: "instance", sortDirection: "banana");
            var field = () => service.ListAsync(search: tag, sortField: "notARealColumn");

            await direction.Should().ThrowAsync<SortNotRecognisedException>();
            await field.Should().ThrowAsync<SortNotRecognisedException>();
        }

        [Fact]
        public async Task ListSamplesAndCountsTheWholeFilteredSetAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tag = Tag();

            for (var n = 0; n < 5; n++)
            {
                await CreateEntryAsync(dbContext, tag, $"{n}", lag: (n + 1) * 100);
            }

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var result = await service.ListAsync(2, search: tag);

            result.Rows.Should().HaveCount(2);
            result.Total.Should().Be(5);
            result.Statistics.Columns.Should().ContainKey("maximumReplicaLagBytes");
            (await service.ListAsync(search: tag, samplePercentage: 0)).Rows.Should().BeEmpty();
            (await service.ListAsync(search: tag, samplePercentage: 100)).Rows.Should().HaveCount(5);
        }

        [Fact]
        public async Task ListRedactsASecretCarriedInStoredTextAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tag = Tag();
            await CreateEntryAsync(dbContext, tag, "a", endpoint: "resp1:6379,password=hunter2pw,ssl=true");

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var result = await service.ListAsync(search: tag);

            result.Rows.Should().ContainSingle().Which.PrimaryEndpoint.Should().NotContain("hunter2pw");
        }

        [Fact]
        public async Task ListNamesEveryEnumerationAndKeepsAnAbsentEvidenceEmptyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tag = Tag();
            await CreateEntryAsync(dbContext, tag, "a", redundancy: 3, state: 3, evidence: 2);
            await CreateEntryAsync(dbContext, tag, "b");

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            var result = await service.ListAsync(search: tag, sortField: "instance", sortDirection: "asc");

            result.Rows[0].RedundancyName.Should().Be("None");
            result.Rows[0].QuorumStateName.Should().Be("Lost");
            result.Rows[0].ModeName.Should().Be("Act");
            result.Rows[0].EvidenceName.Should().Be("Silent");
            result.Rows[1].EvidenceId.Should().BeNull();
            result.Rows[1].EvidenceName.Should().BeNull();
        }

        [Fact]
        public async Task ListFiltersByQuorumStateRedundancyAndModeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tag = Tag();
            await CreateEntryAsync(dbContext, tag, "a", redundancy: 3, state: 3);
            await CreateEntryAsync(dbContext, tag, "b");

            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);

            (await service.ListAsync(search: tag, quorumStateId: 3)).Rows.Should().ContainSingle()
                .Which.Instance.Should().Be($"{tag}a");
            (await service.ListAsync(search: tag, redundancyId: 1)).Rows.Should().ContainSingle()
                .Which.Instance.Should().Be($"{tag}b");
            (await service.ListAsync(search: tag, modeId: 4)).Rows.Should().BeEmpty();
        }

        [Fact]
        public async Task ATenantlessUserIsRefusedBeforeAnyQueryAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UserNoTenant));
        }

        [Fact]
        public async Task AUserOfAnotherTenantIsForbiddenBecauseTheReadIsLandlordOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserTenantB);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.ListAsync());
        }

        [Fact]
        public async Task APreCancelledTokenStopsTheListWithOperationCancelledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.LandlordUser);
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.ListAsync(token: cancellation.Token));
        }
    }
}