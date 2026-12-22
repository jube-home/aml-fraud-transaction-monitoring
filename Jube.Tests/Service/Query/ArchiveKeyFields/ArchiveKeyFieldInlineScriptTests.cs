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
using Jube.Data.Helpers;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Dto.Options;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.Service.Query.ArchiveKeyFields.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Service.Query.ArchiveKeyFields
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyFieldInlineScriptTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Script = """
                                      public class Group
                                      {
                                          [ReportTable]
                                          public string CustomerGroupId { get; set; }

                                          public string Segment { get; set; }

                                          [ReportTable]
                                          public double? Score { get; set; }
                                      }
                                      """;

        private readonly List<int> createdInlineFunctionIds = [];
        private readonly List<int> createdInlineScriptIds = [];
        private readonly List<int> createdInlineScriptRegistrationIds = [];
        private readonly List<int> createdModelIds = [];
        private readonly List<int> createdXpathIds = [];
        public Task InitializeAsync() => Task.CompletedTask;

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.EntityAnalysisModelRequestXpath.Where(w => createdXpathIds.Contains(w.Id)).DeleteAsync();

            await dbContext.EntityAnalysisModelInlineFunction.Where(w => createdInlineFunctionIds.Contains(w.Id))
                .DeleteAsync();

            await dbContext.EntityAnalysisModelInlineScript
                .Where(w => createdInlineScriptRegistrationIds.Contains(w.Id)).DeleteAsync();

            await dbContext.EntityAnalysisInlineScript.Where(w => createdInlineScriptIds.Contains(w.Id))
                .DeleteAsync();

            await dbContext.EntityAnalysisModel.Where(w => createdModelIds.Contains(w.Id)).DeleteAsync();
        }

        private static string UniqueName(string label)
        {
            return $"{DatabaseFixture.Prefix}{label}{Guid.NewGuid():N}"[
                ..(DatabaseFixture.Prefix.Length + label.Length + 12)];
        }

        private async Task<Data.Poco.EntityAnalysisModel> CreateModelAsync(DbContext dbContext)
        {
            var tenantRegistryId = await dbContext.UserInTenant.Where(w => w.User == fx.Seed.UserWithPermission)
                .Select(s => s.TenantRegistryId).FirstAsync();

            var model = new Data.Poco.EntityAnalysisModel
            {
                Name = UniqueName("Model"),
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantRegistryId,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            };

            model.Id = await dbContext.InsertWithInt32IdentityAsync(model);
            createdModelIds.Add(model.Id);

            return model;
        }

        private async Task<Guid> AddInlineScriptAsync(DbContext dbContext, int modelId, string code)
        {
            var scriptId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.EntityAnalysisInlineScript
            {
                Name = UniqueName("Script"), Code = code, LanguageId = 2, CreatedDate = DateTime.UtcNow
            });

            createdInlineScriptIds.Add(scriptId);

            var guid = Guid.NewGuid();

            createdInlineScriptRegistrationIds.Add(await dbContext.InsertWithInt32IdentityAsync(
                new Data.Poco.EntityAnalysisModelInlineScript
                {
                    EntityAnalysisModelId = modelId,
                    EntityAnalysisInlineScriptId = scriptId,
                    Name = UniqueName("Registration"),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    Guid = guid,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                }));

            return guid;
        }

        private async Task AddInlineFunctionAsync(DbContext dbContext, int modelId, string name, byte reportTable)
        {
            createdInlineFunctionIds.Add(await dbContext.InsertWithInt32IdentityAsync(
                new Data.Poco.EntityAnalysisModelInlineFunction
                {
                    EntityAnalysisModelId = modelId,
                    Name = name,
                    ReturnDataTypeId = 1,
                    ReportTable = reportTable,
                    FunctionScript = "Return 1",
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    Guid = Guid.NewGuid(),
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                }));
        }

        private async Task AddXpathAsync(DbContext dbContext, int modelId, string name)
        {
            createdXpathIds.Add(await dbContext.InsertWithInt32IdentityAsync(
                new Data.Poco.EntityAnalysisModelRequestXpath
                {
                    EntityAnalysisModelId = modelId,
                    Name = name,
                    DataTypeId = 1,
                    XPath = "$.x",
                    ReportTable = 1,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    Guid = Guid.NewGuid(),
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                }));
        }

        [Fact]
        public async Task APropertyOfAnInlineScriptDecoratedWithReportTableIsAnArchiveKeyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await CreateModelAsync(dbContext);
            var registration = await AddInlineScriptAsync(dbContext, model.Id, Script);

            var field = await new ArchiveKeyFieldResolver(dbContext).FindAsync(model.Id, "CustomerGroupId");

            field.Should().NotBeNull();
            field!.Kind.Should().Be(ArchiveKeySourceKind.EntityAnalysisModelInlineScript);
            field.Guid.Should().Be(InlineScriptPropertyGuid.Of(registration, "CustomerGroupId"));
            field.IsArchiveKey.Should().BeTrue();
            field.ProcessingTypeId.Should().Be(ArchiveKeyPredicate.RequestXPathProcessingTypeId);
            field.Column.Should().Be(ArchiveKeyValueColumn.String);
            field.SelectTokenPath.Should().Be("payload.CustomerGroupId");
        }

        [Fact]
        public async Task EachPropertyOfAnInlineScriptIsAFieldOfItsOwnAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await CreateModelAsync(dbContext);

            await AddInlineScriptAsync(dbContext, model.Id, Script);

            var fields = (await new ArchiveKeyFieldResolver(dbContext).FieldsAsync(model.Id))
                .Where(f => f.Kind == ArchiveKeySourceKind.EntityAnalysisModelInlineScript).ToList();

            fields.Select(f => f.Name).Should().BeEquivalentTo("CustomerGroupId", "Segment", "Score");
            fields.Select(f => f.Guid).Should().OnlyHaveUniqueItems();
            fields.Single(f => f.Name == "Score").Column.Should().Be(ArchiveKeyValueColumn.Float);
        }

        [Fact]
        public async Task ACaseKeyOnAReportTablePropertyOfAnInlineScriptResolvesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await CreateModelAsync(dbContext);

            await AddInlineScriptAsync(dbContext, model.Id, Script);

            var resolution = await new ArchiveKeyFieldResolver(dbContext).ResolveAsync(model.Id, "CustomerGroupId",
                "GRP7");

            resolution.State.Should().Be(ArchiveKeyResolutionState.Resolved);
            resolution.Predicate.Should().NotBeNull();
        }

        [Fact]
        public async Task ACaseKeyOnAPropertyWithoutReportTableIsNotAnArchiveKeyAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await CreateModelAsync(dbContext);

            await AddInlineScriptAsync(dbContext, model.Id, Script);

            var resolution = await new ArchiveKeyFieldResolver(dbContext).ResolveAsync(model.Id, "Segment", "Retail");

            resolution.State.Should().Be(ArchiveKeyResolutionState.NotArchiveKey);
            resolution.Field.Should().NotBeNull();
        }

        [Fact]
        public async Task ARequestXPathOfTheSameNameIsTheFieldAndThePropertyIsNotListedTwiceAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await CreateModelAsync(dbContext);

            await AddXpathAsync(dbContext, model.Id, "CustomerGroupId");
            await AddInlineScriptAsync(dbContext, model.Id, Script);

            var fields = (await new ArchiveKeyFieldResolver(dbContext).FieldsAsync(model.Id))
                .Where(f => f.Name == "CustomerGroupId").ToList();

            fields.Should().ContainSingle().Which.Kind.Should()
                .Be(ArchiveKeySourceKind.EntityAnalysisModelRequestXPath);
        }

        [Fact]
        public async Task ACaseKeyOnAnInlineFunctionWithReportTableResolvesAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await CreateModelAsync(dbContext);

            await AddInlineFunctionAsync(dbContext, model.Id, "Region", 1);
            await AddInlineFunctionAsync(dbContext, model.Id, "Channel", 0);

            var resolver = new ArchiveKeyFieldResolver(dbContext);

            (await resolver.ResolveAsync(model.Id, "Region", "EMEA")).State.Should()
                .Be(ArchiveKeyResolutionState.Resolved);

            (await resolver.ResolveAsync(model.Id, "Channel", "Web")).State.Should()
                .Be(ArchiveKeyResolutionState.NotArchiveKey);
        }

        [Fact]
        public async Task AKeyIsResolvedAcrossTheTenantForAnInlineScriptPropertyAndAnInlineFunctionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var model = await CreateModelAsync(dbContext);
            var property = UniqueName("Prop").Replace("-", string.Empty);
            var function = UniqueName("Func");

            await AddInlineScriptAsync(dbContext, model.Id,
                $"public class Group {{ [ReportTable] public string {property} {{ get; set; }} }}");

            await AddInlineFunctionAsync(dbContext, model.Id, function, 1);

            var resolver = new ArchiveKeyFieldResolver(dbContext);

            (await resolver.ResolveAcrossTenantAsync(model.TenantRegistryId!.Value, property, "GRP7")).State.Should()
                .Be(ArchiveKeyResolutionState.Resolved);

            (await resolver.ResolveAcrossTenantAsync(model.TenantRegistryId!.Value, function, "EMEA")).State.Should()
                .Be(ArchiveKeyResolutionState.Resolved);
        }
    }
}