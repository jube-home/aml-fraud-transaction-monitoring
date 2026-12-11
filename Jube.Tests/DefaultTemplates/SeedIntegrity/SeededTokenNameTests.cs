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

using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Data.Naming;
using Jube.Test.DefaultTemplates.SeedIntegrity.Models;
using Jube.Test.DefaultTemplates.SeedIntegrity.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.SeedIntegrity;

[Trait("Category", "Service")]
[Collection("Database")]
public sealed class SeededTokenNameTests(DatabaseFixture fx) : IAsyncLifetime
{
    private static readonly SeededTokenColumn[] mustHoldRows =
    [
        new("EntityAnalysisModelRequestXpath", "Name"),
        new("EntityAnalysisModelAbstractionRule", "SearchKey"),
        new("EntityAnalysisModelActivationRule", "Name"),
        new("EntityAnalysisModelGraphRecall", "RequestXPathName"),
        new("CaseWorkflowXPath", "Name"),
        new("VisualisationRegistryParameter", "Name"),
        new("DefaultVisualisationRegistryParameter", "Name")
    ];

    private DbContext? db;
    private SeededDatabaseSnapshot? snapshot;
    private Dictionary<SeededTokenColumn, List<string>>? values;

    public async Task InitializeAsync()
    {
        db = fx.GetDbContext();
        snapshot = await SeededDatabaseSnapshot.LoadAsync(db);
        values = await SeededTokenNames.LoadAsync(db);
    }

    public async Task DisposeAsync()
    {
        if (db != null)
        {
            await db.DisposeAsync();
        }
    }

    [Fact]
    public void TheScanReadsSeededRowsAndFailsWhenItReadsNone()
    {
        foreach (var column in mustHoldRows)
        {
            values![column].Should().NotBeEmpty(column + " must be read from the seeds");
        }

        snapshot!.Parameters.Should().NotBeEmpty();
    }

    [Fact]
    public void EverySeededNameThatIsUsedAsATokenIsStoredAsItsToken()
    {
        var offenders = values!
            .SelectMany(pair => pair.Value.Where(value => TokenName.Escape(value) != value)
                .Select(value => pair.Key + " = " + value))
            .Concat(snapshot!.Parameters.Where(p => TokenName.Escape(p.Name) != p.Name)
                .Select(p => "VisualisationRegistryParameter.Name = " + p.Name))
            .Distinct()
            .ToList();

        offenders.Should().BeEmpty("a name used as a token is seeded in the form TokenName.Escape gives it");
    }
}
