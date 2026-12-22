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
using Jube.Data.Query.GetArchiveKeyFieldsByEntityAnalysisModelIdQuery;
using Jube.Dto.Options;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Service.Invoke.Models;
using Xunit;

namespace Jube.Test.Service.Invoke
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ArchiveKeyEngineCollisionTests(InvokeModelFixture fixture, DatabaseFixture database)
        : IClassFixture<InvokeModelFixture>, IAsyncLifetime
    {
        private static readonly string[] collisions = ["Channel", "TxnId"];

        private readonly List<Guid> archiveGuids = [];

        private ModelScaffold? model;

        private ModelScaffold Model => model ?? throw new InvalidOperationException();

        public async Task InitializeAsync()
        {
            await ArchiveKeyEngineProbe.ApplySeedAsync();

            model = await fixture.CreateIsolatedAsync(new ModelScaffoldOptions
            {
                SourceModelId = await ArchiveKeyEngineProbe.SeededModelIdAsync(),
                ModelGuid = null
            }, async scaffold =>
            {
                await ArchiveKeyEngineProbe.FlagAllKindsAsync(scaffold);

                foreach (var name in collisions)
                {
                    await ArchiveKeyEngineProbe.CloneApprovedRowAsync(scaffold, "EntityAnalysisModelInlineFunction", 8,
                        "AmountUsd", new Dictionary<string, object?>
                        {
                            ["Name"] = name, ["ReportTable"] = 1, ["FunctionScript"] = "Return \"Computed\"",
                            ["ReturnDataTypeId"] = 1
                        });
                }
            });
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = database.GetDbContext();

            await ArchiveKeySeed.CleanupAsync(dbContext, archiveGuids: archiveGuids);
            await ArchiveKeyEngineProbe.RemoveClonedApprovalsAsync();
        }

        [Fact]
        public async Task
            AnInlineFunctionNamedLikeARequestFieldWritesNoKeyBecauseItsValueIsNotInTheArchivedPayloadAsync()
        {
            var response = await fixture.Api.InvokeAsync(Model, ArchiveKeyEngineProbe.Request(5000));
            response.Status.Should().Be(200, response.Body);

            var entryGuid = Guid.Parse(response.String("EntityAnalysisModelInstanceEntryGuid")!);
            archiveGuids.Add(entryGuid);

            var archive = await ArchiveKeyEngineProbe.ArchivedJsonAsync(entryGuid);
            await ArchiveKeyEngineProbe.WaitForKeysAsync(entryGuid, 8);

            archive.SelectToken("payload.Channel")!.ToObject<string>().Should().Be("CardNotPresent");
            archive.SelectToken("payload.TxnId")!.ToObject<string>().Should().NotBe("Computed");

            foreach (var name in collisions)
            {
                (await ArchiveKeyEngineProbe.KeyRowAsync(entryGuid, (int)ArchiveKeyProcessingType.InlineFunction,
                    name)).Should().BeNull(name);
            }

            var state = await ArchiveKeyEngineProbe.SnapshotAsync(Model);

            state.Loaded.Where(w => w.Kind == "InlineFunction").Select(s => s.Name).Should()
                .Contain(collisions);
            state.ArchiveKeys!.Select(k => k.Key).Should().NotContain(collisions);

            await using var dbContext = database.GetDbContext();

            var fields = await new GetArchiveKeyFieldsByEntityAnalysisModelIdQuery(dbContext)
                .ExecuteAsync(Model.ModelId);

            fields.Where(w => w.Kind == ArchiveKeySourceKind.EntityAnalysisModelInlineFunction)
                .Select(s => s.Name).Should().NotContain(collisions);
            fields.Where(w => w.IsArchiveKey && !w.IsEntryKey).Select(s => s.Guid).Should()
                .BeEquivalentTo(state.ArchiveKeys!.Select(s => s.SourceGuid));
        }
    }
}