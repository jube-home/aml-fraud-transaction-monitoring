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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Query.ArchiveKeyLookup;
using Jube.Data.Query.GetArchiveKeyFieldsByEntityAnalysisModelIdQuery;
using Jube.Dto.Options;
using Jube.Migrations.ArchiveKeyUpgrade;
using Jube.Service.Query.ArchiveKeyFields;
using Jube.Service.Query.ArchiveKeyFields.Models;
using Jube.Service.Query.ArchiveKeyReindex;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Jube.Test.Service.Invoke.Models;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyEngineSpacedNameTests(InvokeModelFixture fixture, DatabaseFixture database)
        : IClassFixture<InvokeModelFixture>, IAsyncLifetime
    {
        private const string RequestName = "Customer Ref";
        private const string FunctionName = "Amount Usd Two";

        private readonly List<Guid> archiveGuids = [];

        private ModelScaffold? model;

        private long reindexHighWater;

        private ModelScaffold Model => model ?? throw new InvalidOperationException();

        public async Task InitializeAsync()
        {
            await ArchiveKeyEngineProbe.ApplySeedAsync();

            reindexHighWater = await ArchiveKeyEngineProbe.ScalarAsync(
                "SELECT coalesce(max(\"Id\"), 0) FROM \"ArchiveKeyReindex\"");

            model = await fixture.CreateIsolatedAsync(new ModelScaffoldOptions
            {
                SourceModelId = await ArchiveKeyEngineProbe.SeededModelIdAsync(),
                ModelGuid = null
            }, async scaffold =>
            {
                await ArchiveKeyEngineProbe.FlagAllKindsAsync(scaffold);

                await ArchiveKeyEngineProbe.CloneApprovedRowAsync(scaffold, "EntityAnalysisModelRequestXpath", 6,
                    "Channel", new Dictionary<string, object?>
                    {
                        ["Name"] = RequestName, ["XPath"] = "$.Customer_Ref", ["ReportTable"] = 1, ["SearchKey"] = 0,
                        ["DataTypeId"] = 1, ["CacheIndexId"] = null
                    });

                await ArchiveKeyEngineProbe.CloneApprovedRowAsync(scaffold, "EntityAnalysisModelInlineFunction", 8,
                    "AmountUsd", new Dictionary<string, object?> { ["Name"] = FunctionName, ["ReportTable"] = 1 });
            });
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = database.GetDbContext();

            await dbContext.ArchiveKeyReindex.Where(w => w.Id > reindexHighWater).DeleteAsync();
            await ArchiveKeyEngineProbe.RemoveClonedApprovalsAsync();

            await ArchiveKeySeed.CleanupAsync(dbContext, archiveGuids: archiveGuids);
        }

        [Fact]
        public async Task AFieldNamedWithASpaceIsKeyedLookedUpAndAgreedByTheMigrationUnderTheEnginesFormAsync()
        {
            var reference = $"CR{Guid.NewGuid():N}"[..14];

            var response = await fixture.Api.InvokeAsync(Model,
                ArchiveKeyEngineProbe.Request(5000, extra: $",\n  \"Customer_Ref\": \"{reference}\""));
            var entryGuid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(entryGuid);

            var archive = await ArchiveKeyEngineProbe.ArchivedJsonAsync(entryGuid);
            await ArchiveKeyEngineProbe.WaitForKeysAsync(entryGuid, 10);

            archive.SelectToken("payload.Customer_Ref")!.ToObject<string>().Should().Be(reference);
            archive.SelectToken("payload.Amount_Usd_Two").Should().NotBeNull();

            var requestRow = await ArchiveKeyEngineProbe.KeyRowAsync(entryGuid, (int)ArchiveKeyProcessingType.Payload,
                "Customer_Ref");
            var functionRow = await ArchiveKeyEngineProbe.KeyRowAsync(entryGuid,
                (int)ArchiveKeyProcessingType.InlineFunction, "Amount_Usd_Two");

            requestRow.Should().NotBeNull();
            requestRow!["KeyValueString"].Should().Be(reference);
            functionRow.Should().NotBeNull();

            await using var dbContext = database.GetDbContext();

            var fields = await new GetArchiveKeyFieldsByEntityAnalysisModelIdQuery(dbContext)
                .ExecuteAsync(Model.ModelId);
            var requestField = fields.Single(s => s.DisplayName == RequestName);
            var functionField = fields.Single(s => s.DisplayName == FunctionName);

            requestField.Name.Should().Be("Customer_Ref");
            requestField.JsonPath.Should().Be("payload.Customer_Ref");
            functionField.Name.Should().Be("Amount_Usd_Two");
            functionField.JsonPath.Should().Be("payload.Amount_Usd_Two");

            var state = await ArchiveKeyEngineProbe.SnapshotAsync(Model);

            state.Loaded.Select(s => s.Name).Should().Contain(["Customer_Ref", "Amount_Usd_Two"]);

            var declaredRequest = state.ArchiveKeys!.Single(s => s.SourceGuid == requestField.Guid);
            var declaredFunction = state.ArchiveKeys!.Single(s => s.SourceGuid == functionField.Guid);

            declaredRequest.Key.Should().Be(requestField.Name);
            declaredRequest.JsonPath.Should().Equal(requestField.PathSegments);
            declaredFunction.Key.Should().Be(functionField.Name);
            declaredFunction.JsonPath.Should().Equal(functionField.PathSegments);

            var resolver = new ArchiveKeyFieldResolver(dbContext);

            foreach (var spelling in new[] { RequestName, "Customer_Ref" })
            {
                var resolution = await resolver.ResolveAsync(Model.ModelId, spelling, reference);

                resolution.State.Should().Be(ArchiveKeyResolutionState.Resolved, spelling);
                resolution.Predicate!.Key.Should().Be("Customer_Ref");

                var tokens = new List<object>();
                var sql = "select a.\"EntityAnalysisModelInstanceEntryGuid\" " +
                          ArchiveKeyLookupSql.From(resolution.Predicate, ArchiveKeyLookupSql.Ordered(tokens));

                (await FindAsync(sql, tokens)).Should().Contain(entryGuid, spelling);
            }

            await using var session = new ArchiveKeyUpgradeSession(ModelScaffold.ConnectionString, 100, _ => { },
                _ => { }, CancellationToken.None);

            await session.OpenAsync();
            await new ArchiveKeyUpgradeBackfill(session).SeedAsync();

            var seeded = await dbContext.ArchiveKeyReindex.Where(w => w.EntityAnalysisModelId == Model.ModelId
                                                                      && w.Deleted == 0).ToListAsync();

            foreach (var declared in new[] { declaredRequest, declaredFunction })
            {
                var row = seeded.Single(s => s.SourceGuid == declared.SourceGuid);

                row.Key.Should().Be(declared.Key);
                row.JsonPath.Should().Equal(declared.JsonPath);
                row.ProcessingTypeId.Should().Be((short)declared.ProcessingTypeId);
            }

            await new ArchiveKeyReindexReconciler(ModelScaffold.ConnectionString, TestLog.NoOp)
                .ReconcileAsync(DateTime.UtcNow, 0);

            var reconciled = await dbContext.ArchiveKeyReindex.Where(w => w.EntityAnalysisModelId == Model.ModelId
                                                                          && w.Deleted == 0).ToListAsync();

            reconciled.Should().OnlyContain(c => c.RequestKindId == (short)ArchiveKeyReindexRequestKind.Upgrade
                                                 || c.RequestKindId ==
                                                 (short)ArchiveKeyReindexRequestKind.FlagApproved);
            reconciled.Where(w => w.SourceGuid == declaredRequest.SourceGuid
                                  || w.SourceGuid == declaredFunction.SourceGuid)
                .Should().OnlyContain(c => c.RequestKindId == (short)ArchiveKeyReindexRequestKind.Upgrade);
        }

        private static async Task<List<Guid>> FindAsync(string sql, List<object> tokens)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            for (var i = 0; i < tokens.Count; i++)
            {
                command.Parameters.AddWithValue((i + 1).ToString(), tokens[i]);
            }

            var found = new List<Guid>();
            await using var reader = await command.ExecuteReaderAsync();

            while (await reader.ReadAsync())
            {
                found.Add(reader.GetGuid(0));
            }

            return found;
        }
    }
}