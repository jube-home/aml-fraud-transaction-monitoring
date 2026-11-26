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
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Query;
using Jube.Data.Query.Models;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityAnalysisModelGatewayRule;
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.EntityAnalysisModelGatewayRule;
using Jube.Service.Exceptions.EntityAnalysisModelGatewayRule;
using Jube.Service.Exceptions.EntityApproval;
using Jube.Service.Observability;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Service.Reactivity.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Reactivity;
using LinqToDB;
using LinqToDB.Async;
using log4net;
using Microsoft.Extensions.Diagnostics.Metrics.Testing;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;


namespace Jube.Test.Service.EntityAnalysisModelGatewayRule
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelGatewayRuleDescriptionTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdIds = [];
        private readonly List<int> createdModelIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.EntityApproval.Where(w => createdIds.Contains(w.EntityId ?? 0)
                                                      && w.EntityApprovalKindId ==
                                                      (int)EntityApprovalKind.EntityAnalysisModelGatewayRule)
                .DeleteAsync();

            foreach (var id in createdIds)
            {
                await dbContext.GetTable<EntityAnalysisModelGatewayRuleVersion>()
                    .Where(w => w.EntityAnalysisModelGatewayRuleId == id).DeleteAsync();

                await dbContext.GetTable<Data.Poco.EntityAnalysisModelGatewayRule>().Where(w => w.Id == id)
                    .DeleteAsync();
            }

            foreach (var modelId in createdModelIds)
            {
                await dbContext.GetTable<EntityAnalysisModelVersion>().Where(w => w.EntityAnalysisModelId == modelId)
                    .DeleteAsync();

                await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId).DeleteAsync();
            }
        }

        private static Task<EntityAnalysisModelGatewayRuleService> BuildServiceAsync(DbContext dbContext,
            string? userName)
        {
            return EntityAnalysisModelGatewayRuleService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private async Task<int> CreateParentModelAsync(DbContext dbContext, string createdUser)
        {
            var repository = new EntityAnalysisModelRepository(dbContext, createdUser);

            var saved = await repository.InsertAsync(new Data.Poco.EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Model{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0
            }).ConfigureAwait(false);

            createdModelIds.Add(saved.Id);

            return saved.Id;
        }

        private static EntityAnalysisModelGatewayRuleDto NewDto(int entityAnalysisModelId, string? description)
        {
            return new EntityAnalysisModelGatewayRuleDto
            {
                EntityAnalysisModelId = entityAnalysisModelId,
                Name = $"{DatabaseFixture.Prefix}Desc{Guid.NewGuid():N}"[..40],
                Description = description,
                BuilderRuleScript = "If (1 > 0) Then\n   Return True\nEnd If",
                Json = "{\"valid\":true,\"condition\":\"AND\",\"rules\":[]}",
                CoderRuleScript = "Return True",
                RuleScriptTypeId = 1,
                GatewaySample = 1,
                MaxResponseElevation = 10,
                Priority = 0
            };
        }

        [Fact]
        public async Task InsertPersistsTheDescriptionAndGetByIdAndListReturnItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, "Only evaluate card present transactions."));
            createdIds.Add(saved.Id);

            saved.Description.Should().Be("Only evaluate card present transactions.");

            var byId = await service.GetByIdAsync(saved.Id);
            byId!.Description.Should().Be("Only evaluate card present transactions.");

            var all = await service.GetAsync();
            all.Single(w => w.Id == saved.Id).Description.Should().Be("Only evaluate card present transactions.");

            var column = await dbContext.GetTable<Data.Poco.EntityAnalysisModelGatewayRule>()
                .Where(w => w.Id == saved.Id).Select(s => s.Description).SingleAsync();
            column.Should().Be("Only evaluate card present transactions.");
        }

        [Fact]
        public async Task UpdateChangesTheDescriptionAndTheVersionRowCarriesTheSupersededOneAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, "First description."));
            createdIds.Add(saved.Id);

            var dto = NewDto(modelId, "Second description.");
            dto.Id = saved.Id;
            dto.Name = saved.Name;

            var updated = await service.UpdateAsync(dto);

            updated.Description.Should().Be("Second description.");

            var version = await dbContext.GetTable<EntityAnalysisModelGatewayRuleVersion>()
                .Where(w => w.EntityAnalysisModelGatewayRuleId == saved.Id).SingleAsync();
            version.Description.Should().Be("First description.");
        }

        [Fact]
        public async Task ADescriptionOfFiveHundredCharactersIsAcceptedAndFiveHundredAndOneIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, new string('d', 500)));
            createdIds.Add(saved.Id);
            saved.Description!.Length.Should().Be(500);

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.InsertAsync(NewDto(modelId, new string('d', 501))));

            var error = ex.Result.Errors.Single(w => w.ErrorCode == "DescriptionMaximumLength");
            error.PropertyName.Should().Be("Description");
            error.ErrorMessage.Should().Be("The description must be 500 characters or fewer.");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task AnEmptyOrNullDescriptionIsAcceptedAsync(string? description)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext, fx.Seed.UserWithPermission);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await service.InsertAsync(NewDto(modelId, description));
            createdIds.Add(saved.Id);

            saved.Id.Should().BeGreaterThan(0);
        }
    }
}
