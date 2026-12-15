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
using Jube.Dto.Repository.CaseTag;
using Jube.Service.Exceptions.Repository.CaseTag;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Models;
using Jube.Service.Repository.CaseTag;
using Jube.Test.CaseRisk;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Repository.CaseTag
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseTagServiceMergeTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly CaseRiskSeeder seeder = new(fx);
        private readonly List<int> tagIds = [];

        private string Me => fx.Seed.UserWithPermission;

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await dbContext.GetTable<Data.Poco.CaseTag>().Where(w => seeder.CaseIds.Contains(w.CaseId)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.EntityAnalysisModelTag>().Where(w => tagIds.Contains(w.Id))
                .DeleteAsync();
            await dbContext.GetTable<Data.Poco.CaseStatusTransition>().Where(w => seeder.CaseIds.Contains(w.CaseId))
                .DeleteAsync();
            await seeder.CleanAsync(dbContext);
        }

        private static Task<CaseTagService> BuildAsync(DbContext dbContext, string user,
            Jube.Service.Reactivity.Interfaces.IServiceChangeBus? bus = null, log4net.ILog? auditLog = null)
        {
            return CaseTagService.CreateAsync(dbContext, user, TestLog.NoOp, localizers,
                bus ?? new NullServiceChangeBus(), auditLog ?? TestLog.NoOp);
        }

        private async Task<(int CaseId, int ModelId)> CaseWithVocabularyAsync(DbContext dbContext,
            params string[] names)
        {
            var workflow = await seeder.SeedWorkflowAsync(dbContext);
            await seeder.GrantAsync(dbContext, workflow, Me);
            var caseId = await seeder.SeedCaseAsync(dbContext, workflow, workflow.Neutral);
            var modelId = (await dbContext.CaseWorkflow.Where(w => w.Guid == workflow.WorkflowGuid)
                .Select(w => w.EntityAnalysisModelId).FirstAsync())!.Value;

            foreach (var name in names)
            {
                await InsertTagAsync(dbContext, modelId, name, 1);
            }

            return (caseId, modelId);
        }

        private async Task InsertTagAsync(DbContext dbContext, int modelId, string name, byte active)
        {
            tagIds.Add(await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisModelTag
            {
                EntityAnalysisModelId = modelId, Name = name, Active = active, Deleted = 0, Version = 1,
                Guid = Guid.NewGuid(), CreatedUser = Me, CreatedDate = DateTime.UtcNow
            }));
        }

        [Fact]
        public async Task MergeReplacesTheTagsOnTheCaseAppliesNewNamesAndRemovesAbsentOnesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, _) = await CaseWithVocabularyAsync(dbContext, "alpha", "beta", "gamma");
            var service = await BuildAsync(dbContext, Me);

            var first = await service.MergeAsync(new CaseTagMergeRequestDto
                { CaseId = caseId, Tags = ["alpha", "beta"] });
            first.Select(s => s.Name).Should().BeEquivalentTo("alpha", "beta");
            first.Should().OnlyContain(s => s.CreatedUser == Me && s.CaseId == caseId);

            var second = await service.MergeAsync(new CaseTagMergeRequestDto
                { CaseId = caseId, Tags = ["beta", "gamma"] });
            second.Select(s => s.Name).Should().BeEquivalentTo("beta", "gamma");

            (await service.GetByCaseIdAsync(caseId)).Select(s => s.Name).Should().BeEquivalentTo("beta", "gamma");
        }

        [Fact]
        public async Task MergeTrimsBlankAndDuplicateNamesBeforeApplyingThemAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, _) = await CaseWithVocabularyAsync(dbContext, "alpha");
            var service = await BuildAsync(dbContext, Me);

            var merged = await service.MergeAsync(new CaseTagMergeRequestDto
                { CaseId = caseId, Tags = ["  alpha ", "alpha", "   ", ""] });

            merged.Select(s => s.Name).Should().Equal("alpha");
        }

        [Fact]
        public async Task MergeRefusesANameOutsideTheVocabularyOrAnInactiveOneAndChangesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, modelId) = await CaseWithVocabularyAsync(dbContext, "alpha");
            await InsertTagAsync(dbContext, modelId, "retired", 0);
            var service = await BuildAsync(dbContext, Me);
            await service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = ["alpha"] });

            foreach (var tags in new[] { new[] { "alpha", "unknown" }, ["retired"], ["ALPHA"] })
            {
                var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                    service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = [.. tags] }));
                ex.Result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("TagsNotInVocabulary");
            }

            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = null! }));
            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = ["alpha", null!] }));

            (await service.GetByCaseIdAsync(caseId)).Select(s => s.Name).Should().Equal("alpha");
        }

        [Fact]
        public async Task MergeRefusesMoreThanTheMaximumNumberOfTagsAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, _) = await CaseWithVocabularyAsync(dbContext);
            var service = await BuildAsync(dbContext, Me);
            var tags = Enumerable.Range(0, CaseTagService.MaximumTags + 1).Select(i => $"tag{i}").ToArray();

            var ex = await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = [.. tags] }));

            ex.Result.Errors.Should().ContainSingle().Which.ErrorCode.Should().Be("TagsMaximumCount");
        }

        [Fact]
        public async Task ChoicesAreTheActiveTagsOfTheCasesModelOnlyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, modelId) = await CaseWithVocabularyAsync(dbContext, "beta", "alpha");
            await InsertTagAsync(dbContext, modelId, "retired", 0);
            var service = await BuildAsync(dbContext, Me);

            (await service.GetChoicesAsync(caseId)).Should().Equal("alpha", "beta");
        }

        [Fact]
        public async Task EveryOperationWithoutThePermissionIsForbiddenAndAppliesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, _) = await CaseWithVocabularyAsync(dbContext, "alpha");
            var service = await BuildAsync(dbContext, fx.Seed.UserWithoutPermission);

            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetByCaseIdAsync(caseId));
            await Assert.ThrowsAsync<ForbiddenException>(() => service.GetChoicesAsync(caseId));
            await Assert.ThrowsAsync<ForbiddenException>(() =>
                service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = ["alpha"] }));

            (await dbContext.GetTable<Data.Poco.CaseTag>().CountAsync(w => w.CaseId == caseId)).Should().Be(0);
        }

        [Fact]
        public async Task AUserOfAnotherTenantGetsNotFoundForTheCaseOnEveryOperationAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, _) = await CaseWithVocabularyAsync(dbContext, "alpha");
            var service = await BuildAsync(dbContext, fx.Seed.UserTenantB);

            await Assert.ThrowsAsync<NotFoundException>(() => service.GetByCaseIdAsync(caseId));
            await Assert.ThrowsAsync<NotFoundException>(() => service.GetChoicesAsync(caseId));
            await Assert.ThrowsAsync<NotFoundException>(() =>
                service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = ["alpha"] }));
            await Assert.ThrowsAsync<NotFoundException>(() => service.GetByCaseIdAsync(int.MaxValue));

            (await dbContext.GetTable<Data.Poco.CaseTag>().CountAsync(w => w.CaseId == caseId)).Should().Be(0);
        }

        [Fact]
        public async Task AMergeWritesOneAuditLineAndPublishesOneUpdatedEventAndAReadPublishesNothingAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var (caseId, _) = await CaseWithVocabularyAsync(dbContext, "alpha");
            var bus = new RecordingServiceChangeBus();
            var auditLog = new TestLog();
            var service = await BuildAsync(dbContext, Me, bus, auditLog);

            await service.GetByCaseIdAsync(caseId);
            bus.Events.Should().BeEmpty();
            auditLog.Entries.Should().ContainSingle().Which.Message.Should().Contain("op=ListByCaseId");

            await service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = ["alpha"] });

            auditLog.Entries.Should().HaveCount(2);
            auditLog.Entries[1].Message.Should().Contain("op=Merge");
            var published = bus.Events.Should().ContainSingle().Subject;
            published.Area.Should().Be("CaseTag");
            published.Kind.Should().Be(ServiceChangeKind.Updated);
            published.EntityId.Should().Be(caseId);

            await Assert.ThrowsAsync<DtoValidationException>(() =>
                service.MergeAsync(new CaseTagMergeRequestDto { CaseId = caseId, Tags = ["unknown"] }));
            bus.Events.Should().ContainSingle("a refused merge publishes nothing");
        }
    }
}