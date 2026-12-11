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
using Jube.Data.Poco;
using Jube.Data.Query.GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery;
using Jube.Data.Query.GetRuleParseEnvironmentQuery;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.EntityAnalysisModelRequestXPath;
using Jube.Parser;
using Jube.Service.EntityAnalysisModelRequestXPath;
using Jube.Service.Exceptions.EntityAnalysisModelRequestXPath;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.RuleParser;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.EntityAnalysisModelRequestXPath
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelRequestXPathTokenNameTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdIds = [];
        private readonly List<int> createdModelIds = [];
        private int tenantRegistryId;

        public async Task InitializeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            tenantRegistryId = await dbContext.UserInTenant
                .Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId)
                .FirstAsync();
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.EntityApproval.Where(w => createdIds.Contains(w.EntityId ?? 0)
                                                      && w.EntityApprovalKindId ==
                                                      (int)EntityApprovalKind.EntityAnalysisModelRequestXPath)
                .DeleteAsync();

            foreach (var id in createdIds)
            {
                await dbContext.GetTable<EntityAnalysisModelRequestXpathVersion>()
                    .Where(w => w.EntityAnalysisModelRequestXpathId == id).DeleteAsync();

                await dbContext.EntityAnalysisModelRequestXpath.Where(w => w.Id == id).DeleteAsync();
            }

            foreach (var modelId in createdModelIds)
            {
                await dbContext.GetTable<EntityAnalysisModelVersion>().Where(w => w.EntityAnalysisModelId == modelId)
                    .DeleteAsync();

                await dbContext.EntityAnalysisModel.Where(w => w.Id == modelId).DeleteAsync();
            }
        }

        private static Task<EntityAnalysisModelRequestXPathService> BuildServiceAsync(DbContext dbContext,
            string userName)
        {
            return EntityAnalysisModelRequestXPathService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        private async Task<int> CreateParentModelAsync(DbContext dbContext)
        {
            var saved = await new EntityAnalysisModelRepository(dbContext, fx.Seed.UserWithPermission).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}Model{Guid.NewGuid():N}"[..40],
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0
                });

            createdModelIds.Add(saved.Id);

            return saved.Id;
        }

        private static EntityAnalysisModelRequestXPathDto NewDto(int entityAnalysisModelId, string name)
        {
            return new EntityAnalysisModelRequestXPathDto
            {
                EntityAnalysisModelId = entityAnalysisModelId,
                Name = name,
                Active = true,
                Cache = true,
                DataTypeId = 3,
                XPath = "$.Amount",
                DefaultValue = "0",
                EncryptionId = 0,
                SearchKeyTtlInterval = "h",
                SearchKeyTtlIntervalValue = 1,
                SearchKeyFetchLimit = 100,
                SearchKeyCacheInterval = "h",
                SearchKeyCacheValue = 1,
                SearchKeyCacheFetchLimit = 100000,
                SearchKeyCacheTtlInterval = "h",
                SearchKeyCacheTtlValue = 1
            };
        }

        private async Task<EntityAnalysisModelRequestXPathDto> InsertAsync(
            EntityAnalysisModelRequestXPathService service, EntityAnalysisModelRequestXPathDto dto)
        {
            var saved = await service.InsertAsync(dto);
            createdIds.Add(saved.Id);

            return saved;
        }

        [Fact]
        public async Task ATypedNameIsStoredAndReturnedAsItsTokenAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var saved = await InsertAsync(service, NewDto(modelId, " Txn Amount "));

            saved.Name.Should().Be("Txn_Amount");
            (await service.GetByIdAsync(saved.Id))!.Name.Should().Be("Txn_Amount");
            (await dbContext.EntityAnalysisModelRequestXpath.Where(w => w.Id == saved.Id).Select(s => s.Name)
                .FirstAsync()).Should().Be("Txn_Amount");
        }

        [Fact]
        public async Task AnUpdateStoresTheTokenAndARepeatedSaveLeavesItUnchangedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            var saved = await InsertAsync(service, NewDto(modelId, "Amount"));

            var renamed = NewDto(modelId, "Txn-Value.1");
            renamed.Id = saved.Id;
            var updated = await service.UpdateAsync(renamed);

            updated.Name.Should().Be("Txn_Value_1");

            var again = NewDto(modelId, updated.Name!);
            again.Id = saved.Id;

            (await service.UpdateAsync(again)).Name.Should().Be("Txn_Value_1");
        }

        [Fact]
        public async Task NamesThatEscapeAlikeAreOneNameAndTheSecondIsRefusedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            await InsertAsync(service, NewDto(modelId, "Txn Amount"));

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.InsertAsync(NewDto(modelId, "Txn-Amount")));

            ex.Result.Errors.Should().Contain(e => e.ErrorCode == "NameDuplicate");
        }

        [Fact]
        public async Task TheDryRunEscapesBeforeItChecksSoItAgreesWithTheSaveAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            await InsertAsync(service, NewDto(modelId, "Txn_Amount"));

            var result = await service.ValidateAsync(NewDto(modelId, "Txn Amount"));

            result.Errors.Should().Contain(e => e.ErrorCode == "NameDuplicate");
        }

        [Fact]
        public async Task ANameOfOnlyCharactersOutsideTheGrammarIsStillRequiredAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);

            var result = await service.ValidateAsync(NewDto(modelId, "   "));

            result.Errors.Should().Contain(e => e.ErrorCode == "NameNotEmpty");
        }

        [Fact]
        public async Task TheVocabularyOffersTheTokenTheEngineHoldsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            await InsertAsync(service, NewDto(modelId, "Txn Amount"));

            var fields = (await new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery(dbContext,
                tenantRegistryId).ExecuteAsync(modelId, 1, false)).ToList();

            var field = fields.Should().ContainSingle(f => f.Group == "Payload").Subject;
            field.Name.Should().Be("Payload.Txn_Amount");
            field.ValueSqlPath.Should().Contain("'Txn_Amount'");
        }

        [Fact]
        public async Task ARuleOnTheTokenCompilesAndRunsForAFieldTypedWithASpaceAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateParentModelAsync(dbContext);
            var service = await BuildServiceAsync(dbContext, fx.Seed.UserWithPermission);
            await InsertAsync(service, NewDto(modelId, "Txn Amount"));

            var environment = await new GetRuleParseEnvironmentQuery(dbContext, tenantRegistryId)
                .ExecuteAsync(modelId, RuleParse.ActivationRule);

            environment.RequestXPaths.Keys.Should().Contain("Txn_Amount");

            var run = await RuleLanguageRunner.RunAsync("Return Payload.Txn_Amount > 100", RuleParse.ActivationRule,
                new Dictionary<string, string> { ["Payload.Txn_Amount"] = "150" }, environment: environment);

            run.Error.Should().BeNull();
            run.Value.Should().Be(true);
        }
    }
}
