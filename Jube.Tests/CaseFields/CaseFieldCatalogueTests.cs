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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery;
using Jube.Data.Query.GetCaseFieldCatalogueByEntityAnalysisModelIdQuery.Models;
using Jube.Data.Query.GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery;
using Jube.Dto.Options;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.CaseFields
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class CaseFieldCatalogueTests(DatabaseFixture fx)
    {
        private const string Document = """
                                        {"payload":{"A":1},"activation":{"R":{"visible":true,"forced":false}},
                                         "tag":["Fraud"],"graph":{"Device":{"edge":{"count":3}}}}
                                        """;

        [Fact]
        public async Task TheCatalogueCarriesEveryFieldTheCaseCompletionsOfferWithTheSameTypeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var models = await dbContext.EntityAnalysisModel
                .Where(m => (m.Deleted == null || m.Deleted == 0) && m.TenantRegistryId != null)
                .Select(m => new { m.Id, m.TenantRegistryId }).ToListAsync();

            foreach (var model in models)
            {
                var offered = await new GetEntityAnalysisModelFieldByEntityAnalysisModelIdParseTypeIdQuery(dbContext,
                    model.TenantRegistryId!.Value).ExecuteAsync(model.Id, 5, true);
                var catalogue = (await new GetCaseFieldCatalogueByEntityAnalysisModelIdQuery(dbContext)
                    .ExecuteAsync(model.Id)).GroupBy(f => f.Id).ToDictionary(g => g.Key, g => g.First());

                foreach (var field in offered)
                {
                    catalogue.Should().ContainKey(field.Name, $"model {model.Id} offers it");

                    if (field.DataTypeId != 0 && !field.Name.StartsWith("Tag.", StringComparison.Ordinal))
                    {
                        catalogue[field.Name].DataTypeId.Should().Be(field.DataTypeId, field.Name);
                    }
                }
            }
        }

        [Theory]
        [InlineData(CaseFieldExtraction.Value, "1", "payload", "A")]
        [InlineData(CaseFieldExtraction.Value, "True", "activation", "R", "visible")]
        [InlineData(CaseFieldExtraction.Value, "3", "graph", "Device", "edge", "count")]
        [InlineData(CaseFieldExtraction.ArrayContains, "Fraud", "tag", "Fraud")]
        public void EachExtractionResolvesAgainstAnArchivedDocument(CaseFieldExtraction extraction, string expected,
            params string[] segments)
        {
            var field = new CaseField(CaseFieldSourceKind.EntityAnalysisModelTag, Guid.NewGuid(),
                ExtractionSourceMember.Value, "Id", "Group", "Key", 1, 0, segments, extraction, false, null);

            JObject.Parse(Document).SelectToken(field.SelectTokenPath)!.ToString().Should().Be(expected);
        }
    }
}
