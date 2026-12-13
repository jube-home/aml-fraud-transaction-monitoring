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
using FluentValidation;
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Dto.EntityAnalysisModel;
using Jube.Resources;
using Jube.Service.EntityAnalysisModel;
using Jube.Service.Exceptions.EntityAnalysisModel;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Validations.EntityAnalysisModel;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelPayloadFormatChangeTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly ResourceManagerStringLocalizerFactory localizers =
            new(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private static readonly IStringLocalizer localiser = localizers.Create(typeof(EntityAnalysisModelResources));

        private readonly List<int> createdModelIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            foreach (var id in createdModelIds)
            {
                await dbContext.EntityApproval.Where(w => w.EntityId == id
                                                          && w.EntityApprovalKindId == 1).DeleteAsync();
                await dbContext.GetTable<EntityAnalysisModelRequestXpath>().Where(w => w.EntityAnalysisModelId == id)
                    .DeleteAsync();
                await dbContext.GetTable<EntityAnalysisModelVersion>().Where(w => w.EntityAnalysisModelId == id)
                    .DeleteAsync();
                await dbContext.GetTable<EntityAnalysisModel>().Where(w => w.Id == id).DeleteAsync();
            }
        }

        private async Task<int> CreateModelAsync(DbContext dbContext, byte? format)
        {
            var saved = await new EntityAnalysisModelRepository(dbContext, fx.Seed.UserWithPermission).InsertAsync(
                new EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}Fmt{Guid.NewGuid():N}"[..40],
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    EntryName = "TxnId",
                    EntryXPath = format == 2 ? "/Transaction/TxnId" : "$.TxnId",
                    ReferenceDateName = "TxnDateTime",
                    ReferenceDateXPath = format == 2 ? "/Transaction/TxnDateTime" : "$.TxnDateTime",
                    ReferenceDatePayloadLocationTypeId = 1,
                    CacheTtlInterval = 'h',
                    MaxResponseElevationInterval = 'd',
                    MaxActivationWatcherInterval = 'd',
                    EntryPayloadLocationTypeId = format
                });

            createdModelIds.Add(saved.Id);

            return saved.Id;
        }

        private Task<EntityAnalysisModelRequestXpath> AddFieldAsync(DbContext dbContext, int modelId, string name,
            string path, byte active = 1,
            byte deleted = 0)
        {
            return new EntityAnalysisModelRequestXpathRepository(dbContext, fx.Seed.UserWithPermission).InsertAsync(
                new EntityAnalysisModelRequestXpath
                {
                    EntityAnalysisModelId = modelId,
                    Name = name,
                    XPath = path,
                    DataTypeId = 1,
                    Active = active,
                    Locked = 0,
                    Deleted = deleted
                });
        }

        private Task<FluentValidation.Results.ValidationResult> ValidateAsync(DbContext dbContext, int modelId,
            byte newFormat, bool withRepository = true)
        {
            var user = fx.Seed.UserWithPermission;

            var validator = new EntityAnalysisModelDtoValidator(new EntityAnalysisModelRepository(dbContext, user),
                localiser, withRepository ? new EntityAnalysisModelRequestXpathRepository(dbContext, user) : null);

            return validator.ValidateAsync(
                new EntityAnalysisModelDto { Id = modelId, EntryPayloadLocationTypeId = newFormat },
                options => options.IncludeProperties(x => x.EntryPayloadLocationTypeId));
        }

        private static string[] Codes(FluentValidation.Results.ValidationResult result)
        {
            return [.. result.Errors.Select(e => e.ErrorCode).Distinct()];
        }

        [Fact]
        public async Task SwitchingAJsonModelToXmlIsRefusedWhileAnActiveRequestPathIsNotValidXPathAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "AccountId", "$.AccountId");

            var result = await ValidateAsync(dbContext, id, 2);

            Codes(result).Should().Equal("PayloadFormatRequestPathsInvalid");
            result.Errors.Single().PropertyName.Should().Be(nameof(EntityAnalysisModelDto.EntryPayloadLocationTypeId));
            result.Errors.Single().ErrorMessage.Should().Contain("AccountId").And.Contain("1");
        }

        [Fact]
        public async Task SwitchingAJsonModelToXmlIsAllowedWhenEveryActiveRequestPathIsAlreadyValidXPathAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "AccountId", "/Transaction/AccountId");
            await AddFieldAsync(dbContext, id, "Amount", "string(/Transaction/Amount)");

            (await ValidateAsync(dbContext, id, 2)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task AnInactiveRequestPathThatIsNotValidForTheNewFormatDoesNotBlockTheSwitchAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "Old", "$.Old", active: 0);
            await AddFieldAsync(dbContext, id, "Live", "/Transaction/Live");

            (await ValidateAsync(dbContext, id, 2)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task ADeletedRequestPathThatIsNotValidForTheNewFormatDoesNotBlockTheSwitchAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "Gone", "$.Gone", deleted: 1);

            (await ValidateAsync(dbContext, id, 2)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task SwitchingAnXmlModelBackToJsonIsRefusedWhileAnActiveRequestPathIsNotValidJsonPathAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 2);
            await AddFieldAsync(dbContext, id, "Second", "/Transaction/Lines/Line[@n='2']");

            var result = await ValidateAsync(dbContext, id, 1);

            Codes(result).Should().Equal("PayloadFormatRequestPathsInvalid");
            result.Errors.Single().ErrorMessage.Should().Contain("Second");
        }

        [Fact]
        public async Task SwitchingAnXmlModelBackToJsonIsAllowedWhenEveryActivePathIsAlreadyValidJsonPathAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 2);
            await AddFieldAsync(dbContext, id, "AccountId", "$.AccountId");

            (await ValidateAsync(dbContext, id, 1)).IsValid.Should().BeTrue();
        }

        [Theory]
        [InlineData((byte)1, (byte)1)]
        [InlineData((byte)1, (byte)0)]
        [InlineData((byte)2, (byte)2)]
        public async Task WhenTheFormatIsNotChangedTheRequestPathsAreNotExaminedAsync(byte stored, byte sent)
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, stored);
            await AddFieldAsync(dbContext, id, "Odd", stored == 2 ? "$.NotXPath" : "/Transaction/NotJsonPath[");

            (await ValidateAsync(dbContext, id, sent)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task AModelWithNoStoredFormatIsTreatedAsJsonSoSendingXmlIsAChangeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, null);
            await AddFieldAsync(dbContext, id, "AccountId", "$.AccountId");

            Codes(await ValidateAsync(dbContext, id, 2)).Should().Equal("PayloadFormatRequestPathsInvalid");
        }

        [Fact]
        public async Task TheMessageNamesTheOffendersInOrderAndCountsThemAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "Alpha", "$.Alpha");
            await AddFieldAsync(dbContext, id, "Beta", "$.Beta");
            await AddFieldAsync(dbContext, id, "Gamma", "$.Gamma");

            var message = (await ValidateAsync(dbContext, id, 2)).Errors.Single().ErrorMessage;

            message.Should().Contain("3").And.Contain("Alpha, Beta, Gamma");
            message.IndexOf("Alpha", StringComparison.Ordinal).Should()
                .BeLessThan(message.IndexOf("Beta", StringComparison.Ordinal));
        }

        [Fact]
        public async Task MoreThanTenOffendersAreCountedInFullAndOnlyTheFirstTenAreListedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);

            for (var i = 1; i <= 14; i++)
            {
                await AddFieldAsync(dbContext, id, $"Field{i:00}", $"$.Field{i:00}");
            }

            var message = (await ValidateAsync(dbContext, id, 2)).Errors.Single().ErrorMessage;

            message.Should().Contain("14").And.Contain("Field10, ...");
            message.Should().NotContain("Field11");
        }

        [Fact]
        public async Task OnlyTheOffendersAreListedWhenSomePathsAreAlreadyValidAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "Good", "/Transaction/Good");
            await AddFieldAsync(dbContext, id, "Bad", "$.Bad");

            var message = (await ValidateAsync(dbContext, id, 2)).Errors.Single().ErrorMessage;

            message.Should().Contain("Bad").And.NotContain("Good");
        }

        [Fact]
        public async Task TheRequestPathsOfAnotherModelAreNeverExaminedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var mine = await CreateModelAsync(dbContext, 1);
            var other = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, other, "Theirs", "$.Theirs");

            (await ValidateAsync(dbContext, mine, 2)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task AModelThatDoesNotExistIsLeftToTheNotFoundOfTheUpdateAsync()
        {
            await using var dbContext = fx.GetDbContext();

            (await ValidateAsync(dbContext, 2147483000, 2)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task ANewModelWithNoIdHasNothingToCheckAsync()
        {
            await using var dbContext = fx.GetDbContext();

            (await ValidateAsync(dbContext, 0, 2)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task WithoutARequestPathRepositoryTheCheckIsNotAppliedAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "AccountId", "$.AccountId");

            (await ValidateAsync(dbContext, id, 2, withRepository: false)).IsValid.Should().BeTrue();
        }

        [Fact]
        public async Task TheServiceRefusesTheUpdateAndLeavesTheStoredFormatAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "AccountId", "$.AccountId");

            var service = await EntityAnalysisModelService.CreateAsync(dbContext, fx.Seed.UserWithPermission,
                TestLog.NoOp, localizers, new NullServiceChangeBus(), TestLog.NoOp);

            var current = (await service.GetByIdAsync(id))!;

            var act = () => service.UpdateAsync(new EntityAnalysisModelDto
            {
                Id = id,
                Name = current.Name,
                EntryName = "TxnId",
                EntryXPath = "/Transaction/TxnId",
                ReferenceDateName = "TxnDateTime",
                ReferenceDateXPath = "/Transaction/TxnDateTime",
                ReferenceDatePayloadLocationTypeId = 1,
                EntryPayloadLocationTypeId = 2,
                CacheTtlInterval = 'h',
                CacheFetchLimit = 100,
                CacheTtlIntervalValue = 1,
                MaxResponseElevation = 10,
                MaxResponseElevationInterval = 'd',
                MaxActivationWatcherInterval = 'd',
                ActivationWatcherSample = 1,
                Version = current.Version
            });

            var thrown = (await act.Should().ThrowAsync<DtoValidationException>()).Which;
            thrown.Result.Errors.Should().Contain(e => e.ErrorCode == "PayloadFormatRequestPathsInvalid");

            (await service.GetByIdAsync(id))!.EntryPayloadLocationTypeId.Should().Be(1);
        }

        [Fact]
        public async Task TheServiceAcceptsTheUpdateOnceTheOffendingPathsAreDeactivatedAndPersistsXmlAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var id = await CreateModelAsync(dbContext, 1);
            await AddFieldAsync(dbContext, id, "AccountId", "$.AccountId", active: 0);

            var service = await EntityAnalysisModelService.CreateAsync(dbContext, fx.Seed.UserWithPermission,
                TestLog.NoOp, localizers, new NullServiceChangeBus(), TestLog.NoOp);

            var current = (await service.GetByIdAsync(id))!;

            var updated = await service.UpdateAsync(new EntityAnalysisModelDto
            {
                Id = id,
                Name = current.Name,
                EntryName = "TxnId",
                EntryXPath = "/Transaction/TxnId",
                ReferenceDateName = "TxnDateTime",
                ReferenceDateXPath = "/Transaction/TxnDateTime",
                ReferenceDatePayloadLocationTypeId = 1,
                EntryPayloadLocationTypeId = 2,
                CacheTtlInterval = 'h',
                CacheFetchLimit = 100,
                CacheTtlIntervalValue = 1,
                MaxResponseElevation = 10,
                MaxResponseElevationInterval = 'd',
                MaxActivationWatcherInterval = 'd',
                ActivationWatcherSample = 1,
                Version = current.Version
            });

            updated.EntryPayloadLocationTypeId.Should().Be(2);
            (await service.GetByIdAsync(id))!.EntryPayloadLocationTypeId.Should().Be(2);
        }
    }
}