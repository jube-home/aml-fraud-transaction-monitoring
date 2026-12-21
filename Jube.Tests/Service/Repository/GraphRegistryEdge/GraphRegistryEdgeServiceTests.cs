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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Repository.GraphRegistryEdge;
using Jube.Service.Exceptions.Repository.GraphRegistryEdge;
using Jube.Service.Query.Graph.Jobs;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using GraphRegistryEdgeService = Jube.Service.Repository.GraphRegistryEdge.GraphRegistryEdgeService;
using System.Threading;

namespace Jube.Test.Service.Repository.GraphRegistryEdge
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class GraphRegistryEdgeServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int AuthorPermission = 50;

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdEdgeIds = [];
        private readonly List<int> createdModelIds = [];
        private readonly List<int> createdRegistryIds = [];
        private readonly List<int> createdRoleRegistryIds = [];
        private readonly List<string> createdUserNames = [];
        private readonly List<int> createdXpathIds = [];
        private string authorA = string.Empty;
        private int registryId;
        private int tenantAId;
        private Guid modelGuid;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            tenantAId = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(w => w.TenantRegistryId).FirstAsync();
            authorA = await SeedActorAsync(dbContext, tenantAId, "EdgeAuthorA", [AuthorPermission]);
            var registry = await new GraphRegistryRepository(dbContext, authorA).InsertAsync(new Data.Poco.GraphRegistry
            {
                Name = $"{DatabaseFixture.Prefix}GraphE{Guid.NewGuid():N}"[..40], Active = 1, Locked = 0, Deleted = 0,
                ContextKindId = 1
            });
            registryId = registry.Id;
            createdRegistryIds.Add(registry.Id);
            modelGuid = await SeedModelAsync(dbContext, authorA,
                ["AccountId", "ToAccountId", "AmountEUR", "FingerprintHash"]);
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.GraphRegistryEdgeVersion.Where(w => createdEdgeIds.Contains(w.GraphRegistryEdgeId))
                .DeleteAsync();
            await dbContext.GraphRegistryEdge
                .Where(w => w.GraphRegistryId != null && createdRegistryIds.Contains(w.GraphRegistryId.Value))
                .DeleteAsync();
            await dbContext.GraphRegistryVersion.Where(w => createdRegistryIds.Contains(w.GraphRegistryId))
                .DeleteAsync();
            await dbContext.GraphRegistry.Where(w => createdRegistryIds.Contains(w.Id)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.EntityAnalysisModelRequestXpathVersion>()
                .Where(w => w.EntityAnalysisModelRequestXpathId != null &&
                            createdXpathIds.Contains(w.EntityAnalysisModelRequestXpathId.Value)).DeleteAsync();
            await dbContext.EntityAnalysisModelRequestXpath.Where(w => createdXpathIds.Contains(w.Id)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => createdModelIds.Contains(w.Id)).DeleteAsync();
            await CleanupActorsAsync(dbContext);
        }

        [Fact]
        public async Task CreatesUpdatesAndDeletesAnEdgeDefinitionWithAVersionRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, authorA);
            var created = await service.InsertAsync(ValidDto("Pays", 2, "AccountId", "ToAccountId", "AmountEUR"));
            createdEdgeIds.Add(created.Id);
            created.Guid.Should().NotBeEmpty();
            created.HalfLifeDays.Should().Be(90);

            created.KindPrior = 0.7;
            var updated = await service.UpdateAsync(created);
            updated.Version.Should().Be(2);
            (await dbContext.GraphRegistryEdgeVersion.CountAsync(v => v.GraphRegistryEdgeId == created.Id)).Should()
                .Be(1);
            (await service.GetByGraphRegistryIdAsync(registryId)).Should().ContainSingle(e => e.Id == created.Id);

            await service.DeleteAsync(created.Id);
            (await service.GetByIdAsync(created.Id)).Should().BeNull();
        }

        [Fact]
        public async Task ValidatesKeysKindAndWeightsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, authorA);
            var same = ValidDto("Same", 1, "AccountId", "AccountId", null);
            var money = ValidDto("Money", 2, "AccountId", "ToAccountId", null);
            money.KindPrior = 1.5;
            money.HalfLifeDays = 0;
            money.HubThreshold = 1;

            (await service.ValidateAsync(same)).Errors.Select(e => e.ErrorCode).Should().Contain("KeysMustDiffer");
            (await service.ValidateAsync(money)).Errors.Select(e => e.ErrorCode).Should()
                .Contain(["AmountKeyNotEmpty", "KindPriorOutOfRange", "HalfLifeOutOfRange", "HubThresholdOutOfRange"]);

            var act = () => service.InsertAsync(same);
            await act.Should().ThrowAsync<DtoValidationException>();
        }

        [Fact]
        public async Task StoresTheLinkAndNodeIconsAndKeepsThePreviousOnesInTheVersionRowAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, authorA);
            var dto = ValidDto("Shares device", 1, "AccountId", "FingerprintHash", null);
            dto.IconName = " smartphone ";
            dto.FromNodeIcon = "landmark";
            var created = await service.InsertAsync(dto);
            createdEdgeIds.Add(created.Id);

            created.IconName.Should().Be("smartphone");
            created.FromNodeIcon.Should().Be("landmark");
            created.ToNodeIcon.Should().BeNull();

            created.IconName = "wifi";
            created.ToNodeIcon = "router";
            var updated = await service.UpdateAsync(created);

            updated.IconName.Should().Be("wifi");
            updated.ToNodeIcon.Should().Be("router");
            var version =
                await dbContext.GraphRegistryEdgeVersion.SingleAsync(v => v.GraphRegistryEdgeId == created.Id);
            version.IconName.Should().Be("smartphone");
            version.ToNodeIcon.Should().BeNull();
        }

        [Theory]
        [InlineData("not-a-real-icon")]
        [InlineData("<script>alert(1)</script>")]
        [InlineData("../../etc/passwd")]
        public async Task RefusesAnIconOutsideTheCuratedSetOnAnyOfTheThreeFieldsAsync(string icon)
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, authorA);

            foreach (var (field, code) in new[]
                     {
                         ("IconName", "IconInvalid"), ("FromNodeIcon", "FromNodeIconInvalid"),
                         ("ToNodeIcon", "ToNodeIconInvalid")
                     })
            {
                var dto = ValidDto("Bad icon", 1, "AccountId", "FingerprintHash", null);

                switch (field)
                {
                    case "IconName": dto.IconName = icon; break;
                    case "FromNodeIcon": dto.FromNodeIcon = icon; break;
                    default: dto.ToNodeIcon = icon; break;
                }

                (await service.ValidateAsync(dto)).Errors.Select(e => e.ErrorCode).Should().Contain(code);
            }
        }

        [Fact]
        public async Task ListsTheReportKeysOfTheTenantsModelsWithFlagsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await new EntityAnalysisModelRepository(dbContext, authorA).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}GraphKeys{Guid.NewGuid():N}"[..40], Guid = Guid.NewGuid(),
                    Active = 1, Locked = 0, Deleted = 0
                });
            createdModelIds.Add(model.Id);
            var flagged = $"{DatabaseFixture.Prefix}Flagged{Guid.NewGuid():N}"[..30];
            var unflagged = $"{DatabaseFixture.Prefix}Plain{Guid.NewGuid():N}"[..30];

            foreach (var (name, report) in new[] { (flagged, (byte)1), (unflagged, (byte)0) })
            {
                createdXpathIds.Add(await dbContext.InsertWithInt32IdentityAsync(
                    new Data.Poco.EntityAnalysisModelRequestXpath
                    {
                        EntityAnalysisModelId = model.Id, Name = name, XPath = "$." + name, DataTypeId = 1, Active = 1,
                        Deleted = 0, ReportTable = report, Version = 1, CreatedDate = DateTime.UtcNow,
                        CreatedUser = authorA,
                        Guid = Guid.NewGuid()
                    }));
            }

            var service = await BuildServiceAsync(dbContext, authorA);
            var keys = await service.KeysAsync();
            var found = keys.Should().ContainSingle(k => k.Key == flagged).Subject;
            found.Models.Should().Contain(model.Name);
            found.UnflaggedModels.Should().BeEmpty();
            keys.Should().ContainSingle(k => k.Key == unflagged).Which.UnflaggedModels.Should().Contain(model.Name);
        }

        [Fact]
        public async Task RefusesAnEdgeWithoutAModelAndAFieldThatIsNotOfTheModelAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, authorA);
            var missing = ValidDto("NoModel", 1, "AccountId", "FingerprintHash", null);
            missing.EntityAnalysisModelGuid = null;
            var unknown = ValidDto("Unknown", 1, "AccountId", "FingerprintHash", null);
            unknown.EntityAnalysisModelGuid = Guid.NewGuid();
            var foreignField = ValidDto("Field", 1, "AccountId", "NotAField", null);

            (await service.ValidateAsync(missing)).Errors.Select(e => e.ErrorCode).Should()
                .Contain("EntityAnalysisModelGuidNotEmpty");
            (await service.ValidateAsync(unknown)).Errors.Select(e => e.ErrorCode).Should()
                .Contain("EntityAnalysisModelNotFound");
            (await service.ValidateAsync(foreignField)).Errors.Select(e => e.ErrorCode).Should()
                .Contain("ToKeyNotOnModel");
        }

        [Fact]
        public async Task ListsTheModelsFieldsAndNodesAndNamesTheModelOnAnEdgeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, authorA);
            var dto = ValidDto("Pays", 1, "AccountId", "ToAccountId", null);
            dto.ToSameAsFrom = true;
            dto.JoinNodes = false;

            var created = await service.InsertAsync(dto);
            createdEdgeIds.Add(created.Id);

            created.ToSameAsFrom.Should().BeTrue();
            created.EntityAnalysisModelName.Should().NotBeNullOrEmpty();
            (await service.ModelsAsync()).Should().Contain(m => m.Guid == modelGuid && m.ArchiveKeyFields == 4);
            (await service.FieldsAsync(modelGuid)).Select(f => f.Key).Should().Contain("ToAccountId");
            (await service.FieldsAsync(Guid.NewGuid())).Should().BeEmpty();
            (await service.NodesAsync(registryId)).Should().ContainSingle().Which.Key.Should().Be("AccountId");
            (await service.NodesAsync(int.MaxValue)).Should().BeEmpty();
        }

        [Fact]
        public async Task TheModelsFieldsAndNodesNeedThePermissionAndStayInTheTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var tenantB = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserTenantB)
                .Select(w => w.TenantRegistryId).FirstAsync();
            var outsider = await SeedActorAsync(dbContext, tenantB, "EdgeAuthorB", [AuthorPermission]);
            var unpermitted = await SeedActorAsync(dbContext, tenantAId, "EdgeNone", []);
            var service = await BuildServiceAsync(dbContext, outsider);

            (await service.ModelsAsync()).Should().NotContain(m => m.Guid == modelGuid);
            (await service.FieldsAsync(modelGuid)).Should().BeEmpty();
            (await service.NodesAsync(registryId)).Should().BeEmpty();
            var foreignModel = ValidDto("Foreign", 1, "AccountId", "FingerprintHash", null);
            (await service.ValidateAsync(foreignModel)).Errors.Select(e => e.ErrorCode).Should()
                .Contain("EntityAnalysisModelNotFound");

            var refused = await BuildServiceAsync(dbContext, unpermitted);
            await Assert.ThrowsAsync<ForbiddenException>(() => refused.ModelsAsync());
            await Assert.ThrowsAsync<ForbiddenException>(() => refused.FieldsAsync(modelGuid));
            await Assert.ThrowsAsync<ForbiddenException>(() => refused.NodesAsync(registryId));
        }

        [Fact]
        public async Task EdgesAreListedByModelThenNameAndAnEdgeWithoutAModelIsGivenOneByAnUpdateAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, authorA);
            var zeta = await service.InsertAsync(ValidDto("Zeta", 1, "AccountId", "ToAccountId", null));
            createdEdgeIds.Add(zeta.Id);
            var alpha = await service.InsertAsync(ValidDto("Alpha", 1, "AccountId", "FingerprintHash", null));
            createdEdgeIds.Add(alpha.Id);

            var listed = await service.GetByGraphRegistryIdAsync(registryId);

            listed.Select(e => e.Id).Should().Equal(alpha.Id, zeta.Id);
            listed.Should().OnlyContain(e => !string.IsNullOrEmpty(e.EntityAnalysisModelName));

            await dbContext.GraphRegistryEdge.Where(w => w.Id == alpha.Id)
                .Set(s => s.EntityAnalysisModelGuid, (Guid?)null).UpdateAsync();
            var legacy = (await service.GetByIdAsync(alpha.Id))!;
            legacy.EntityAnalysisModelGuid.Should().BeNull();
            await Assert.ThrowsAsync<DtoValidationException>(() => service.UpdateAsync(legacy));

            legacy.EntityAnalysisModelGuid = modelGuid;
            (await service.UpdateAsync(legacy)).EntityAnalysisModelGuid.Should().Be(modelGuid);
        }

        [Fact]
        public async Task TheInCaseEdgeIsReadWithKindFiveAndNoModelAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var inserted = await new GraphRegistryEdgeRepository(dbContext, authorA)
                .InsertAsync(new Data.Poco.GraphRegistryEdge
                {
                    GraphRegistryId = registryId, Name = GraphCaseEdge.Name, KindId = GraphCaseEdge.KindId,
                    FromKey = "AccountId", ToKey = GraphCaseEdge.NodeKey, Active = 1, Locked = 1, Deleted = 0
                });
            createdEdgeIds.Add(inserted.Id);
            var service = await BuildServiceAsync(dbContext, authorA);

            var read = await service.GetByIdAsync(inserted.Id);

            read.Should().NotBeNull();
            read!.KindId.Should().Be(GraphCaseEdge.KindId);
            read.EntityAnalysisModelGuid.Should().BeNull();
            read.EntityAnalysisModelName.Should().BeNullOrEmpty();
        }

        private async Task<Guid> SeedModelAsync(DbContext dbContext, string userName, string[] fields)
        {
            var model = await new EntityAnalysisModelRepository(dbContext, userName).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}GraphEdge{Guid.NewGuid():N}"[..40], Guid = Guid.NewGuid(),
                    Active = 1, Locked = 0, Deleted = 0
                });
            createdModelIds.Add(model.Id);

            foreach (var name in fields)
            {
                createdXpathIds.Add(await dbContext.InsertWithInt32IdentityAsync(
                    new Data.Poco.EntityAnalysisModelRequestXpath
                    {
                        EntityAnalysisModelId = model.Id, Name = name, XPath = "$." + name, DataTypeId = 1, Active = 1,
                        Deleted = 0, ReportTable = 1, Version = 1, CreatedDate = DateTime.UtcNow,
                        CreatedUser = userName,
                        Guid = Guid.NewGuid()
                    }));
            }

            return model.Guid;
        }

        private static Task<GraphRegistryEdgeService> BuildServiceAsync(DbContext dbContext, string? userName)
        {
            return GraphRegistryEdgeService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private GraphRegistryEdgeDto ValidDto(string name, int kind, string from, string to, string? amount) => new()
        {
            GraphRegistryId = registryId,
            EntityAnalysisModelGuid = modelGuid,
            Name = $"{DatabaseFixture.Prefix}{name}{Guid.NewGuid():N}"[..40],
            Active = true,
            Locked = false,
            KindId = kind,
            FromKey = from,
            ToKey = to,
            AmountKey = amount,
            HalfLifeDays = 90,
            KindPrior = 1,
            MinimumAmount = 0
        };

        private async Task<string> SeedActorAsync(DbContext dbContext, int tenantRegistryId, string label,
            int[] specs)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];
            var roleGuid = Guid.NewGuid();
            var roleId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.RoleRegistry
            {
                Guid = roleGuid,
                Name = $"{DatabaseFixture.Prefix}RoleGraph{label}{suffix}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantRegistryId,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            createdRoleRegistryIds.Add(roleId);

            foreach (var spec in specs)
            {
                await dbContext.InsertAsync(new Data.Poco.RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    PermissionSpecificationId = spec,
                    RoleRegistryId = roleId,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var userName = $"{DatabaseFixture.Prefix}UserGraph{label}{suffix}";
            await dbContext.InsertAsync(new Data.Poco.UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1,
                PasswordLocked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            await dbContext.InsertAsync(new Data.Poco.UserInTenant
                { User = userName, TenantRegistryId = tenantRegistryId });
            createdUserNames.Add(userName);

            return userName;
        }

        private async Task CleanupActorsAsync(DbContext dbContext)
        {
            await dbContext.UserInTenant.Where(w => createdUserNames.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => createdUserNames.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistryPermission
                .Where(w => w.RoleRegistryId != null && createdRoleRegistryIds.Contains(w.RoleRegistryId.Value))
                .DeleteAsync();
            await dbContext.RoleRegistry.Where(w => createdRoleRegistryIds.Contains(w.Id)).DeleteAsync();
        }

        [Fact]
        public async Task APreCancelledTokenStopsGetWithOperationCancelledAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            using var cancellation = new CancellationTokenSource();
            await cancellation.CancelAsync();

            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => service.GetAsync(cancellation.Token));
        }

        [Fact]
        public async Task ASignedOutOrTenantlessCallerIsNotAuthenticatedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await Assert.ThrowsAsync<NotAuthenticatedException>(() => BuildServiceAsync(dbContext, null));
            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UserNoTenant));
            await Assert.ThrowsAsync<NotAuthenticatedException>(() =>
                BuildServiceAsync(dbContext, fx.Seed.UnknownUser));
        }
    }
}