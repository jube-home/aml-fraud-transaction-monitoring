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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Dto.Query.ModelGovernance;
using Jube.Service.Exceptions.Query.ModelGovernance;
using Jube.Service.Query.ModelGovernance;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;
using ExhaustiveInstancePoco = Jube.Data.Poco.ExhaustiveSearchInstance;

namespace Jube.Test.Service.Query.ModelGovernance
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ModelGovernanceServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> models = [];
        private readonly List<Guid> guids = [];
        private readonly List<Guid> tagged = [];

        private readonly List<string> userNames = [];
        private readonly List<int> roleIds = [];

        private string User => fx.Seed.UserWithPermission;

        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.ArchiveTag.Where(w => tagged.Contains(w.EntityAnalysisModelInstanceEntryGuid))
                .DeleteAsync();
            await dbContext.ExecuteAsync("DELETE FROM \"Archive\" WHERE \"EntryKeyValue\" = 'ZzActivity'");
            await dbContext.ExecuteAsync(
                "DELETE FROM \"EntityAnalysisModelResponseElevationRange\" WHERE \"EntityAnalysisModelId\" = ANY(@m)",
                new DataParameter("m", models.ToArray()));
            await dbContext.ModelDriftObservation.Where(w => models.Contains(w.EntityAnalysisModelId)).DeleteAsync();
            await dbContext.ModelGovernanceRecord.Where(w => guids.Contains(w.ModelGuid)).DeleteAsync();
            await dbContext.GetTable<ExhaustiveInstancePoco>()
                .Where(w => models.Contains(w.EntityAnalysisModelId!.Value)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => models.Contains(w.Id)).DeleteAsync();
            await dbContext.UserInTenant.Where(w => userNames.Contains(w.User)).DeleteAsync();
            await dbContext.UserRegistry.Where(w => userNames.Contains(w.Name)).DeleteAsync();
            await dbContext.RoleRegistryPermission
                .Where(w => roleIds.Contains(w.RoleRegistryId!.Value)).DeleteAsync();
            await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
        }

        private async Task<string> UserAsync(DbContext dbContext, string tenantOf, int? specification,
            bool active = true, bool deleted = false)
        {
            var tenant = (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, tenantOf))!.Value;
            var name = $"{DatabaseFixture.Prefix}Gov{Guid.NewGuid():N}"[..40];
            var roleGuid = Guid.NewGuid();
            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid, Name = name, Active = 1, Locked = 0, Deleted = 0, TenantRegistryId = tenant,
                Version = 1, CreatedDate = DateTime.UtcNow, CreatedUser = DatabaseFixture.Prefix
            });
            roleIds.Add(roleId);

            if (specification is { } granted)
            {
                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(), PermissionSpecificationId = granted, RoleRegistryId = roleId, Active = 1,
                    Locked = 0, Deleted = 0, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(), RoleRegistryGuid = roleGuid, Name = name, Email = $"{name}@example.invalid",
                Password = "not-used-by-permission-checks", Active = (byte)(active ? 1 : 0), PasswordLocked = 0,
                Deleted = (byte)(deleted ? 1 : 0), Version = 1, CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });
            await dbContext.InsertAsync(new UserInTenant { User = name, TenantRegistryId = tenant });
            userNames.Add(name);

            return name;
        }

        private static Task<ModelGovernanceService> BuildAsync(DbContext dbContext, string user) =>
            ModelGovernanceService.CreateAsync(dbContext, user, TestLog.NoOp, localizers, new NullServiceChangeBus());

        private async Task<(int Id, Guid Guid)> ModelAsync(DbContext dbContext, string name = "<b>Governed</b> model")
        {
            var tenant = (await UserInTenantRepository.GetTenantRegistryIdAsync(dbContext, User))!.Value;
            var guid = Guid.NewGuid();
            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = name, Guid = guid, Active = 1, Locked = 0, Deleted = 0, TenantRegistryId = tenant
            });
            models.Add(id);
            guids.Add(guid);

            return (id, guid);
        }

        private ModelGovernanceRecordDto Statement(Guid guid, string? owner = null,
            DateTime? review = null, int tier = 2) =>
            new()
            {
                KindId = 1, ModelGuid = guid, OwnerUser = owner ?? User,
                IntendedPurpose = "Score card payments for fraud.",
                RiskTierId = tier, HumanOversight = "Analysts review every alert.", NextReviewDate = review
            };

        [Fact]
        public async Task EachSaveAppendsAVersionAndTheHistoryIsKeptAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, guid) = await ModelAsync(dbContext);
            var service = await BuildAsync(dbContext, User);

            var first = await service.SetAsync(Statement(guid));
            var second = await service.SetAsync(Statement(guid, $"  {User.ToUpperInvariant()}  ", tier: 3));

            (first.Version, second.Version, second.OwnerUser, second.CreatedUser).Should().Be((1, 2, User, User));

            var history = await service.GetAsync(1, guid);
            history.Current!.RiskTierId.Should().Be(3);
            history.History.Select(h => h.Version).Should().Equal(2, 1);
        }

        [Fact]
        public async Task BadStatementsAndUnknownModelsAreRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, guid) = await ModelAsync(dbContext);
            var service = await BuildAsync(dbContext, User);

            foreach (var bad in new[]
                     {
                         Statement(guid, ""), Statement(guid, new string('o', 201)), Statement(guid, tier: 0),
                         Statement(guid, tier: 4),
                         new ModelGovernanceRecordDto
                         {
                             KindId = 1, ModelGuid = guid, OwnerUser = "o", IntendedPurpose = "", RiskTierId = 1,
                             HumanOversight = "h"
                         },
                         new ModelGovernanceRecordDto
                         {
                             KindId = 1, ModelGuid = guid, OwnerUser = "o", IntendedPurpose = "p", RiskTierId = 1,
                             HumanOversight = new string('h', 2001)
                         },
                         new ModelGovernanceRecordDto
                         {
                             KindId = 9, ModelGuid = guid, OwnerUser = "o", IntendedPurpose = "p", RiskTierId = 1,
                             HumanOversight = "h"
                         }
                     })
            {
                await FluentActions.Awaiting(() => service.SetAsync(bad)).Should().ThrowAsync<DtoValidationException>();
            }

            await FluentActions.Awaiting(() => service.SetAsync(Statement(Guid.NewGuid())))
                .Should().ThrowAsync<NotFoundException>();
            await FluentActions.Awaiting(() => service.GetAsync(1, Guid.NewGuid()))
                .Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task EveryVerbNeedsThePermissionAndAnotherTenantSeesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, guid) = await ModelAsync(dbContext);
            var without = await BuildAsync(dbContext, fx.Seed.UserWithoutPermission);

            await FluentActions.Awaiting(() => without.InventoryAsync()).Should().ThrowAsync<ForbiddenException>();
            await FluentActions.Awaiting(() => without.GetAsync(1, guid)).Should().ThrowAsync<ForbiddenException>();
            await FluentActions.Awaiting(() => without.SetAsync(Statement(guid))).Should()
                .ThrowAsync<ForbiddenException>();

            var other = await BuildAsync(dbContext, fx.Seed.UserTenantB);
            await FluentActions.Awaiting(() => other.GetAsync(1, guid)).Should().ThrowAsync<NotFoundException>();
            (await other.InventoryAsync()).Should().NotContain(r => r.ModelGuid == guid);
        }

        [Fact]
        public async Task TheInventoryShowsEveryModelWithItsReviewStatusAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, none) = await ModelAsync(dbContext);
            var (_, current) = await ModelAsync(dbContext);
            var (_, soon) = await ModelAsync(dbContext);
            var (_, overdue) = await ModelAsync(dbContext);
            var service = await BuildAsync(dbContext, User);

            await service.SetAsync(Statement(current, review: DateTime.UtcNow.AddDays(200)));
            await service.SetAsync(Statement(soon, review: DateTime.UtcNow.AddDays(5)));
            await service.SetAsync(Statement(overdue, review: DateTime.UtcNow.AddDays(-1)));

            var rows = (await service.InventoryAsync()).ToDictionary(r => r.ModelGuid);

            rows[none].ReviewStatusId.Should().Be((int)ModelReviewStatus.NotRecorded);
            rows[none].Recorded.Should().BeFalse();
            rows[current].ReviewStatusId.Should().Be((int)ModelReviewStatus.Current);
            rows[soon].ReviewStatusId.Should().Be((int)ModelReviewStatus.DueSoon);
            rows[overdue].ReviewStatusId.Should().Be((int)ModelReviewStatus.Overdue);
            rows[current].OwnerUser.Should().Be(User);
        }

        private async Task TransactionAsync(DbContext dbContext, int model, DateTime when, string json = "{}",
            bool hold = false, bool decline = false, params string[] tags)
        {
            var guid = Guid.NewGuid();

            await dbContext.ExecuteAsync(
                "INSERT INTO \"Archive\" (\"Json\",\"EntityAnalysisModelInstanceEntryGuid\",\"EntryKeyValue\",\"EntityAnalysisModelId\",\"CreatedDate\",\"ReferenceDate\",\"ResponseElevationOutcomeId\") VALUES (@j::jsonb,@g,@k,@m,@d,@d,@o)",
                new DataParameter("j", json),
                new DataParameter("g", guid), new DataParameter("k", "ZzActivity"),
                new DataParameter("m", model), new DataParameter("d", when),
                new DataParameter("o", (short)(decline ? 2 : hold ? 1 : 0)));

            foreach (var tag in tags)
            {
                await dbContext.InsertAsync(new ArchiveTag
                {
                    EntityAnalysisModelInstanceEntryGuid = guid, Name = tag, Version = 1, CreatedDate = DateTime.UtcNow,
                    CreatedUser = User
                });
            }

            tagged.Add(guid);
        }

        private const string Fired = "{\"activation\":{\"ZzVelocity\":{\"visible\":true}}}";

        [Fact]
        public async Task SignalsCountWhatEachRuleFiredOnByMonthAndByEveryTagAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (id, guid) = await ModelAsync(dbContext);
            var recent = DateTime.UtcNow.AddDays(-2);
            var earlier = DateTime.UtcNow.AddDays(-40);

            await TransactionAsync(dbContext, id, recent, Fired, true, false, "ZzFraud", "ZzVerified");
            await TransactionAsync(dbContext, id, recent, Fired, false, true, "ZzFraud");
            await TransactionAsync(dbContext, id, recent, Fired);
            await TransactionAsync(dbContext, id, recent, "{}", false, false, "ZzVerified");
            await TransactionAsync(dbContext, id, earlier, Fired);
            await TransactionAsync(dbContext, id, DateTime.UtcNow.AddDays(-200), Fired, true);

            var analysis = await (await BuildAsync(dbContext, User)).SignalAnalysisAsync(guid, 90);

            analysis.Days.Should().Be(90);
            analysis.Tags.Should().Equal("ZzFraud", "ZzVerified");

            var all = analysis.Rows.Single(r => r is { SourceId: 0, Month: "" });
            (all.Transactions, all.Held, all.Declined, all.Untagged).Should().Be((5, 1, 1, 2));
            all.TagCounts.Should().Equal(2, 2);

            var rule = analysis.Rows.Single(r => r is { SourceId: 5, Name: "ZzVelocity", Month: "" });
            (rule.Transactions, rule.Observed, rule.Fired, rule.Held, rule.Declined, rule.Untagged)
                .Should().Be((5, 5, 4, 1, 1, 2));
            rule.TagCounts.Should().Equal(2, 1);

            var month = analysis.Rows.Single(r =>
                r is { SourceId: 5, Name: "ZzVelocity" } &&
                r.Month == recent.ToString("yyyy-MM", CultureInfo.InvariantCulture));
            month.Fired.Should().BeGreaterThanOrEqualTo(3);

            (await (await BuildAsync(dbContext, User)).SignalAnalysisAsync(guid, 5000)).Days.Should().Be(366);
            (await (await BuildAsync(dbContext, User)).SignalAnalysisAsync(guid, -4)).Days.Should().Be(1);
        }

        [Fact]
        public async Task SignalsNeedThePermissionAndAnotherTenantSeesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (id, guid) = await ModelAsync(dbContext);
            await TransactionAsync(dbContext, id, DateTime.UtcNow.AddDays(-1), Fired, true);

            await FluentActions.Awaiting(async () =>
                    // ReSharper disable once AccessToDisposedClosure
                    await (await BuildAsync(dbContext, fx.Seed.UserWithoutPermission)).SignalAnalysisAsync(guid, 90))
                .Should().ThrowAsync<ForbiddenException>();
            await FluentActions.Awaiting(async () =>
                    // ReSharper disable once AccessToDisposedClosure
                    await (await BuildAsync(dbContext, fx.Seed.UserTenantB)).SignalAnalysisAsync(guid, 90))
                .Should().ThrowAsync<NotFoundException>();
            await FluentActions.Awaiting(async () =>
                    // ReSharper disable once AccessToDisposedClosure
                    await (await BuildAsync(dbContext, User)).SignalAnalysisAsync(Guid.NewGuid(), 90))
                .Should().ThrowAsync<NotFoundException>();
        }

        [Fact]
        public async Task AnOwnerWhoIsNotAnActiveHolderIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (_, guid) = await ModelAsync(dbContext);
            var inactive = await UserAsync(dbContext, User, ModelGovernanceService.ModelPermission, false);
            var service = await BuildAsync(dbContext, User);

            foreach (var owner in new[] { "Head of Fraud", inactive, fx.Seed.UserWithoutPermission })
            {
                var refused = await FluentActions.Awaiting(() => service.SetAsync(Statement(guid, owner)))
                    .Should().ThrowAsync<DtoValidationException>();

                refused.Which.Result.Errors.Should().ContainSingle(e => e.ErrorCode == "OwnerUserNotAUser");
            }

            (await service.GetAsync(1, guid)).History.Should().BeEmpty();
        }

        [Fact]
        public async Task TheOwnerListHoldsOnlyActiveHoldersOfTheCallersTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var holder = await UserAsync(dbContext, User, ModelGovernanceService.ModelPermission);
            var inactive = await UserAsync(dbContext, User, ModelGovernanceService.ModelPermission, false);
            var deleted = await UserAsync(dbContext, User, ModelGovernanceService.ModelPermission, deleted: true);
            var unpermitted = await UserAsync(dbContext, User, null);
            var foreign = await UserAsync(dbContext, fx.Seed.UserTenantB, ModelGovernanceService.ModelPermission);

            var owners = await (await BuildAsync(dbContext, User)).ListOwnersAsync();

            owners.Should().Contain([User, holder]).And.NotContain([inactive, deleted, unpermitted, foreign]);
            owners.Should().BeInAscendingOrder(StringComparer.OrdinalIgnoreCase);
            await FluentActions.Awaiting(async () =>
                    // ReSharper disable once AccessToDisposedClosure
                    await (await BuildAsync(dbContext, fx.Seed.UserWithoutPermission)).ListOwnersAsync())
                .Should().ThrowAsync<ForbiddenException>();
        }

        [Fact]
        public async Task SavingAStatementLeavesTheThresholdOfTheScoreUntouchedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (id, _) = await ModelAsync(dbContext);
            var score = Guid.NewGuid();
            guids.Add(score);
            var instanceId = await dbContext.InsertWithInt32IdentityAsync(new ExhaustiveInstancePoco
            {
                EntityAnalysisModelId = id, Guid = score, Name = "ZzTestScore", Active = 1, Locked = 0, Deleted = 0,
                Version = 1, MonitoringThreshold = 0.7, CreatedDate = DateTime.UtcNow, CreatedUser = User
            });
            var statement = Statement(score);
            statement.KindId = (int)ModelGovernanceKind.ExhaustiveAdaptation;

            await (await BuildAsync(dbContext, User)).SetAsync(statement);

            var row = await dbContext.GetTable<ExhaustiveInstancePoco>().FirstAsync(w => w.Id == instanceId);
            (row.MonitoringThreshold, row.Version).Should().Be((0.7, 1));
        }

        [Fact]
        public void ReviewStatusIsWorkedOutFromTheNextReviewDate()
        {
            var now = new DateTime(2026, 11, 11, 0, 0, 0, DateTimeKind.Utc);

            ModelGovernanceService.ReviewStatus(false, null, now).Should().Be(ModelReviewStatus.NotRecorded);
            ModelGovernanceService.ReviewStatus(true, null, now).Should().Be(ModelReviewStatus.Current);
            ModelGovernanceService.ReviewStatus(true, now.AddDays(-1), now).Should().Be(ModelReviewStatus.Overdue);
            ModelGovernanceService.ReviewStatus(true, now.AddDays(29), now).Should().Be(ModelReviewStatus.DueSoon);
            ModelGovernanceService.ReviewStatus(true, now.AddDays(31), now).Should().Be(ModelReviewStatus.Current);
        }
    }
}