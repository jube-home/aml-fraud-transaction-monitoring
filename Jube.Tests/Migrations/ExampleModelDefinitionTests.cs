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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Seeding;
using Jube.Service.Query.CaseSearch;
using Jube.Test.Infrastructure.SeedStateDatabase;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Migrations
{
    public sealed class ExampleModelDefinitionTests
    {
        [Trait("Category", "Unit")]
        [Fact]
        public void TheDefinitionHoldsOneHundredAndSixtyFourEntriesWithNoDuplicate()
        {
            var entries = JArray.Parse(ExampleModelDefinition.Json);

            entries.Should().HaveCount(164);

            entries.Select(e => (Table: (string?)e["t"], Parent: (string?)e["pk"], Key: (string?)e["k"]))
                .Should().OnlyHaveUniqueItems();
        }

        [Trait("Category", "Unit")]
        [Fact]
        public void TheSeededCaseWorkflowFilterTheDocumentationDemonstratesStoresTheColumnsTheCasesListDraws()
        {
            var filter = JArray.Parse(ExampleModelDefinition.Json).Single(e =>
                (string?)e["t"] == "CaseWorkflowFilter" && (string?)e["k"] == "OpenCasesNotLockedByCreatedDate");

            var rules = filter["c"]!["SelectJson"]!["rules"]!.Select(r => (Id: (string)r["id"]!,
                    Value: (string?)r["value"], Operator: (string?)r["operator"]))
                .Where(r => r.Value is "ASC" or "DESC" && r.Operator == "order")
                .ToList();

            var drawn = rules.Select(r => r.Id).Distinct()
                .Where(id => !CaseSearchColumnCatalogue.RepeatsFlowColumn(id)).ToList();

            drawn.Should().Equal("Payload.CurrencyAmount", "Payload.BusinessModel", "Payload.IP", "Payload.Email",
                "Payload.BillingAddress", "Payload.BillingCountry", "CreatedDate");

            CaseSearchColumnCatalogue.TryCaseField("CreatedDate", out _, out _).Should().BeTrue();

            rules.Last().Should().Be(("CreatedDate", "DESC", "order"));
        }

        [Trait("Category", "SeedState")]
        [Fact]
        public async Task TheRestatedDefinitionRecreatesTheBaselineAsync()
        {
            await using var database = await SeedStateDatabase.CreateAsync(SeedState.Named("intact"));

            var result = await database.DefinitionCheckAsync();

            result.Should().Equal("164 | 164 | 65");
        }
    }
}
