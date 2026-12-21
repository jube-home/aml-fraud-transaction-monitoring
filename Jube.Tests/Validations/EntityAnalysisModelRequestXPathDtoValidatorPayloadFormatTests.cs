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
using Jube.Dto.EntityAnalysisModelRequestXPath;
using Jube.Resources;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Validations.EntityAnalysisModelRequestXPath;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Validations
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EntityAnalysisModelRequestXPathDtoValidatorPayloadFormatTests(DatabaseFixture fx)
        : IAsyncLifetime
    {
        private static readonly IStringLocalizer localiser =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                    NullLoggerFactory.Instance)
                .Create(typeof(EntityAnalysisModelRequestXPathResources));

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
                await dbContext.GetTable<EntityAnalysisModel>().Where(w => w.Id == id).DeleteAsync()
                    .ConfigureAwait(false);
            }
        }

        private async Task<int> CreateModelAsync(DbContext dbContext, byte? format)
        {
            var repository = new EntityAnalysisModelRepository(dbContext, fx.Seed.UserWithPermission);

            var saved = await repository.InsertAsync(new EntityAnalysisModel
            {
                Name = $"{DatabaseFixture.Prefix}Model{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                EntryPayloadLocationTypeId = format
            }).ConfigureAwait(false);

            createdModelIds.Add(saved.Id);

            return saved.Id;
        }

        private async Task<string[]> CodesAsync(byte? format, string path)
        {
            await using var dbContext = fx.GetDbContext();
            var modelId = await CreateModelAsync(dbContext, format);

            var validator = new EntityAnalysisModelRequestXPathDtoValidator(
                new EntityAnalysisModelRequestXpathRepository(dbContext, fx.Seed.UserWithPermission), localiser,
                new EntityAnalysisModelRepository(dbContext, fx.Seed.UserWithPermission));

            var result = await validator.ValidateAsync(
                new EntityAnalysisModelRequestXPathDto { EntityAnalysisModelId = modelId, XPath = path },
                options => options.IncludeProperties(x => x.XPath));

            return
                [.. result.Errors.Select(e => e.ErrorCode).Distinct().OrderBy(c => c, StringComparer.CurrentCulture)];
        }

        [Theory]
        [InlineData("/Transaction/AccountId")]
        [InlineData("//AccountId")]
        [InlineData("/Transaction/Lines/Line[@n='2']")]
        [InlineData("string(/Transaction/AccountId)")]
        [InlineData("/*[local-name()='Transaction']/*[local-name()='AccountId']")]
        public async Task ValidXPathIsAcceptedForAnXmlModelAsync(string path)
        {
            (await CodesAsync(2, path)).Should().BeEmpty();
        }

        [Theory]
        [InlineData("$.AccountId")]
        [InlineData("/Transaction/[")]
        [InlineData("///")]
        [InlineData("foo(")]
        public async Task ANonXPathExpressionIsRefusedForAnXmlModelAsync(string path)
        {
            (await CodesAsync(2, path)).Should().Equal("XPathInvalid");
        }

        [Theory]
        [InlineData("$.AccountId")]
        [InlineData("$.a.b[0]")]
        [InlineData("$..x")]
        [InlineData("$.items[?(@.k == 1)].v")]
        [InlineData("AccountId")]
        public async Task ValidJsonPathIsAcceptedForAJsonModelAsync(string path)
        {
            (await CodesAsync(1, path)).Should().BeEmpty();
        }

        [Theory]
        [InlineData("$.a[")]
        [InlineData("$.a[?(")]
        [InlineData("$['a")]
        public async Task ANonJsonPathExpressionIsRefusedForAJsonModelAsync(string path)
        {
            (await CodesAsync(1, path)).Should().Equal("JsonPathInvalid");
        }

        [Fact]
        public async Task AModelWithNoStoredFormatIsTreatedAsJsonAndSoTheJsonPathCheckIsAppliedAsync()
        {
            (await CodesAsync(null, "$.a[")).Should().Equal("JsonPathInvalid");
            (await CodesAsync(null, "$.a.b")).Should().BeEmpty();
        }

        [Fact]
        public async Task TheRegexOperatorIsStillRefusedForAnXmlModelAsync()
        {
            (await CodesAsync(2, "/a[.=~'x']")).Should().Contain("XPathRegexNotPermitted");
        }

        [Fact]
        public async Task ABlankPathIsReportedAsRequiredAndNotAsInvalidXPathAsync()
        {
            var codes = await CodesAsync(2, "");

            codes.Should().Contain("XPathNotEmpty").And.NotContain("XPathInvalid");
        }
    }
}