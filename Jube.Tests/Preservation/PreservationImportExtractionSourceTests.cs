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
using Jube.Data.Poco;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Dto.Options;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class PreservationImportExtractionSourceTests(DatabaseFixture fx)
    {
        private readonly PreservationHarness harness = new(fx);

        [Fact]
        public async Task AnImportThatRekeysKeepsEachExtractionPointingAtItsImportedSourceAsync()
        {
            var source = await harness.CreateTenantAsync("ExS");
            var target = await harness.CreateTenantAsync("ExT");
            var modelId = await harness.CreateModelAsync(source, "Ex");
            var requestXPathGuid = Guid.NewGuid();
            var activationRuleGuid = Guid.NewGuid();

            await using var db = fx.GetDbContext();

            await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelRequestXpath
            {
                Guid = requestXPathGuid,
                Name = "Amount",
                EntityAnalysisModelId = modelId,
                Active = 1,
                Deleted = 0,
                Version = 1,
                CreatedUser = source.UserName,
                CreatedDate = DateTime.UtcNow
            });

            await db.InsertWithInt32IdentityAsync(new EntityAnalysisModelActivationRule
            {
                Guid = activationRuleGuid,
                Name = "HighValue",
                EntityAnalysisModelId = modelId,
                Active = 1,
                Deleted = 0,
                Version = 1,
                CreatedUser = source.UserName,
                CreatedDate = DateTime.UtcNow
            });

            var workflowId = await db.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = Guid.NewGuid(),
                Name = $"{DatabaseFixture.Prefix}ExWf{Guid.NewGuid():N}"[..30],
                EntityAnalysisModelId = modelId,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedUser = source.UserName,
                CreatedDate = DateTime.UtcNow
            });

            foreach (var (name, kind, sourceGuid) in new[]
                     {
                         ("Amount", ArchiveKeySourceKind.EntityAnalysisModelRequestXPath, requestXPathGuid),
                         ("Fired", ArchiveKeySourceKind.EntityAnalysisModelActivationRule, activationRuleGuid)
                     })
            {
                await db.InsertWithInt32IdentityAsync(new CaseWorkflowXPath
                {
                    Guid = Guid.NewGuid(),
                    CaseWorkflowId = workflowId,
                    Name = name,
                    SourceKindId = (byte)kind,
                    SourceGuid = sourceGuid,
                    Active = 1,
                    Deleted = 0,
                    Version = 1,
                    CreatedUser = source.UserName,
                    CreatedDate = DateTime.UtcNow
                });
            }

            const string composition = "{\"inputs\": [{\"id\": \"Payload.Amount\"}]}";

            await db.InsertWithInt32IdentityAsync(new CaseWorkflowXPath
            {
                Guid = Guid.NewGuid(),
                CaseWorkflowId = workflowId,
                Name = "Derived",
                CompositionKindId = (byte)CompositionKind.FirstPresent,
                Composition = composition,
                Active = 1,
                Deleted = 0,
                Version = 1,
                CreatedUser = source.UserName,
                CreatedDate = DateTime.UtcNow
            });

            await harness.ImportAsync(target,
                await harness.ExportAsync(source, PreservationHarness.ExportOptionsFor()));

            var imported = await db.CaseWorkflowXPath
                .Where(w => w.CaseWorkflow.EntityAnalysisModel.TenantRegistryId == target.Id
                            && (w.Deleted == 0 || w.Deleted == null))
                .ToListAsync();

            var requestXPath = await db.EntityAnalysisModelRequestXpath.SingleAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null));
            var activationRule = await db.EntityAnalysisModelActivationRule.SingleAsync(w =>
                w.EntityAnalysisModel.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null));

            requestXPath.Guid.Should().NotBe(requestXPathGuid, "this import is expected to rekey");
            imported.Single(w => w.Name == "Amount").SourceGuid.Should().Be(requestXPath.Guid);
            imported.Single(w => w.Name == "Fired").SourceGuid.Should().Be(activationRule.Guid);
            var derived = imported.Single(w => w.Name == "Derived");
            derived.CompositionKindId.Should().Be((byte)CompositionKind.FirstPresent);
            derived.Composition.Should().Be(composition);
            derived.SourceGuid.Should().BeNull();
        }
    }
}