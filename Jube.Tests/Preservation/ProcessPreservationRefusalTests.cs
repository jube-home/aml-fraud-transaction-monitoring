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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.Preservation;
using Jube.Dto.Repository.PreservationSnapshot;
using Jube.Preservation.Models;
using Jube.Process.Guard;
using Jube.Service.Exceptions.Repository.Preservation;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json.Linq;
using Xunit;
using ProcessDocuments = Jube.Test.Process.ProcessDocuments;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessPreservationRefusalTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string ForbiddenScriptTask =
            "<bpmn:scriptTask id=\"t\" scriptFormat=\"groovy\"><bpmn:script>1</bpmn:script></bpmn:scriptTask>";

        private readonly PreservationHarness harness = new(fx);
        private readonly List<int> tenantIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();
            await ProcessPreservationSeed.CleanAsync(dbContext, tenantIds);
        }

        private async Task<ProcessPreservationSource> SourceAsync(string label)
        {
            var source = await ProcessPreservationSeed.SeedAsync(fx, harness, label);
            tenantIds.Add(source.Tenant.Id);

            return source;
        }

        private async Task<PreservationTenant> TargetAsync(string label)
        {
            var target = await harness.CreateTenantAsync(label);
            tenantIds.Add(target.Id);

            return target;
        }

        private async Task<Wrapper> TamperedAsync(PreservationTenant source)
        {
            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source,
                PreservationHarness.ExportOptionsFor()));

            Tamper(wrapper.Payload!.Process!);

            return wrapper;
        }

        private static void Tamper(ProcessPayload payload)
        {
            payload.ProcessDefinitionVersion!.Single(s =>
                    s is { StatusId: (byte)ProcessDefinitionVersionStatus.Approved, RunAsUser: not null })
                .Content = ProcessDocuments.Process(ForbiddenScriptTask, ProcessPreservationSeed.ReviewKey);
        }

        private async Task<List<ProcessDefinition>> DefinitionsAsync(int tenantId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ProcessDefinition.Where(w => w.Deleted == 0 && w.TenantRegistryId == tenantId)
                .OrderBy(o => o.DefinitionKey).ToListAsync();
        }

        [Fact]
        public void SkippingInvalidDefinitionsIsOffUnlessTheCallerAsksForIt()
        {
            new PreservationImportRequestDto().SkipInvalidProcessDefinitions.Should().BeFalse();
            new ImportOptions().SkipInvalidProcessDefinitions.Should().BeFalse();
        }

        [Fact]
        public async Task ARefusedPackageNamesTheDefinitionAndTheFindingCodeAndLeavesAnAuditRecordAsync()
        {
            var source = await SourceAsync("RfS");
            var target = await TargetAsync("RfT");
            var wrapper = await TamperedAsync(source.Tenant);
            var audit = new TestLog();

            var act = () => harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper), auditLog: audit);

            var refusal = (await act.Should().ThrowAsync<ProcessDefinitionRefusedPreservationException>()).Which;

            refusal.DefinitionKey.Should().Be(ProcessPreservationSeed.ReviewKey);
            refusal.FindingCodes.Should().NotBeEmpty().And.OnlyContain(o => !string.IsNullOrWhiteSpace(o));

            refusal.Message.Should().Contain(ProcessPreservationSeed.ReviewKey)
                .And.Contain(refusal.FindingCodes[0])
                .And.NotContain("Exception").And.NotContain("   at ");

            audit.Entries.Select(s => s.Message.ToString()).Should().Contain(m =>
                m.Contains("outcome=process-refused") && m.Contains("definition=" + ProcessPreservationSeed.ReviewKey)
                                                      && m.Contains("codes=" + refusal.FindingCodes[0]));

            await using var dbContext = fx.GetDbContext();

            var import = await dbContext.Import.Where(w => w.TenantRegistryId == target.Id).SingleAsync();

            import.InError.Should().Be(1);
            import.ErrorStack.Should().Contain(ProcessPreservationSeed.ReviewKey).And.Contain(refusal.FindingCodes[0]);
            import.CompletedDate.Should().BeNull();

            (await DefinitionsAsync(target.Id)).Should().BeEmpty();
        }

        [Fact]
        public async Task SkippingInvalidDefinitionsImportsEverythingElseAndListsWhatWasLeftOutAsync()
        {
            var source = await SourceAsync("SkS");
            var target = await TargetAsync("SkT");
            var wrapper = await TamperedAsync(source.Tenant);
            var audit = new TestLog();

            var result = await harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper),
                skipInvalidProcessDefinitions: true, auditLog: audit);

            var skipped = result.SkippedProcessDefinitions.Should().ContainSingle().Subject;

            skipped.DefinitionKey.Should().Be(ProcessPreservationSeed.ReviewKey);
            skipped.Codes.Should().NotBeEmpty();
            skipped.VersionNumber.Should().BeGreaterThan(0);

            (await DefinitionsAsync(target.Id)).Select(s => s.DefinitionKey).Should()
                .BeEquivalentTo([ProcessPreservationSeed.RiskKey],
                    "the failing definition is not imported, not even as a draft");

            await using var dbContext = fx.GetDbContext();

            (await dbContext.ProcessDefinitionVersion.CountAsync(w =>
                    dbContext.ProcessDefinition.Any(a => a.Id == w.ProcessDefinitionId
                                                         && a.TenantRegistryId == target.Id
                                                         && a.DefinitionKey == ProcessPreservationSeed.ReviewKey)))
                .Should().Be(0);

            (await dbContext.ProcessOffer.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)).Should()
                .Be(0,
                    "an offer of a definition that was left out has nothing to start");

            (await dbContext.ProcessBinding.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)).Should()
                .Be(0);
            (await dbContext.ProcessHook.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)).Should()
                .Be(0);

            (await dbContext.WorkingCalendar.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id))
                .Should().Be(1,
                    "everything else in the package imports");

            (await dbContext.EntityAnalysisModel.CountAsync(w => w.TenantRegistryId == target.Id
                                                                 && (w.Deleted == 0 || w.Deleted == null)))
                .Should().Be(1);

            audit.Entries.Select(s => s.Message.ToString()).Should().Contain(m =>
                m.Contains("outcome=process-definitions-skipped") && m.Contains(ProcessPreservationSeed.ReviewKey)
                                                                  && m.Contains(skipped.Codes[0]));
        }

        [Fact]
        public async Task SkippingInvalidDefinitionsReportsNothingWhenNothingFailsAsync()
        {
            var source = await SourceAsync("SnS");
            var target = await TargetAsync("SnT");

            var result = await harness.ImportAsync(target,
                await harness.ExportAsync(source.Tenant, PreservationHarness.ExportOptionsFor()),
                skipInvalidProcessDefinitions: true);

            result.SkippedProcessDefinitions.Should().BeEmpty();

            (await DefinitionsAsync(target.Id)).Select(s => s.DefinitionKey).Should()
                .Equal(ProcessPreservationSeed.ReviewKey, ProcessPreservationSeed.RiskKey);
        }

        [Fact]
        public async Task
            TheTargetsProcessConfigurationIsClearedBeforeThePackageIsInsertedAndRestoredIfAnythingFailsAsync()
        {
            var source = await SourceAsync("ClS");
            var target = await TargetAsync("ClT");
            var wrapper = PreservationHarness.Decrypt(await harness.ExportAsync(source.Tenant,
                PreservationHarness.ExportOptionsFor()));

            wrapper.Payload!.Process!.ProcessHook!.First().Name = new string('x', 500);

            int versionId;

            await using (var dbContext = fx.GetDbContext())
            {
                var definition = await new ProcessDefinitionRepository(dbContext, target.Id, target.UserName)
                    .InsertAsync(new ProcessDefinition
                        { DefinitionKey = "target-only", KindId = 1, Name = "Target only" });

                versionId = (await new ProcessDefinitionVersionRepository(dbContext, target.UserName).InsertAsync(
                    ProcessPreservationSeed.Version(definition.Id, 1, ProcessDefinitionVersionStatus.Approved,
                        ProcessDocuments.Plain(id: "target-only"), target.UserName))).Id;

                await new ProcessOfferRepository(dbContext, target.Id, target.UserName)
                    .ReplaceAsync(ProcessOfferRepository.StatusKind, Guid.NewGuid(), ["target-only"]);
            }

            var act = () => harness.ImportAsync(target, PreservationHarness.Encrypt(wrapper));

            await act.Should().ThrowAsync<Exception>();

            await using var check = fx.GetDbContext();

            (await DefinitionsAsync(target.Id)).Select(s => s.DefinitionKey).Should().Equal("target-only");

            (await check.ProcessDefinitionVersion.SingleAsync(w => w.Deleted == 0 && w.Id == versionId)).StatusId
                .Should()
                .Be((byte)ProcessDefinitionVersionStatus.Approved, "the clear is rolled back with the failed import");

            (await check.ProcessOffer.CountAsync(w => w.Deleted == 0 && w.TenantRegistryId == target.Id)).Should()
                .Be(1);
        }

        [Fact]
        public async Task TheClearRetiresAVersionAnInstanceRunsAndNeverDeletesItAsync()
        {
            var source = await SourceAsync("RtS");
            var target = await TargetAsync("RtT");
            int versionId;

            await using (var dbContext = fx.GetDbContext())
            {
                var definition = await new ProcessDefinitionRepository(dbContext, target.Id, target.UserName)
                    .InsertAsync(new ProcessDefinition
                        { DefinitionKey = "target-running", KindId = 1, Name = "Running" });

                versionId = (await new ProcessDefinitionVersionRepository(dbContext, target.UserName).InsertAsync(
                    ProcessPreservationSeed.Version(definition.Id, 1, ProcessDefinitionVersionStatus.Approved,
                        ProcessDocuments.Plain(id: "target-running"), target.UserName))).Id;

                await dbContext.InsertAsync(new ProcessInstance
                {
                    Guid = Guid.NewGuid(),
                    TenantRegistryId = target.Id,
                    DefinitionKey = "target-running",
                    DefinitionVersionId = versionId,
                    BusinessKey = "k",
                    DedupKey = Guid.NewGuid().ToString("N"),
                    StartedUser = target.UserName,
                    CreatedDate = DateTime.UtcNow,
                    StateId = 1
                });
            }

            await harness.ImportAsync(target,
                await harness.ExportAsync(source.Tenant, PreservationHarness.ExportOptionsFor()));

            await using var check = fx.GetDbContext();

            var version = await check.ProcessDefinitionVersion.SingleAsync(w => w.Deleted == 0 && w.Id == versionId);

            version.StatusId.Should().Be((byte)ProcessDefinitionVersionStatus.Retired);
            version.Content.Should().Contain("target-running");
            (await DefinitionsAsync(target.Id)).Select(s => s.DefinitionKey).Should().Contain("target-running");
        }

        [Fact]
        public async Task ThePreviewWarnsWhenAnApprovedVersionRunsAsAUserTheTargetDoesNotHaveAsync()
        {
            var source = await SourceAsync("RaS");
            var target = await TargetAsync("RaT");
            var bytes = await harness.ExportAsync(source.Tenant, PreservationHarness.ExportOptionsFor());

            var foreign = await harness.PreviewAsync(target, bytes);

            var warning = foreign.Warnings.Should().ContainSingle(c => c.Code == "RunAsUserMissing").Subject;

            warning.Message.Should().Contain(source.Tenant.UserName);
            foreign.Blockers.Should().NotContain(c => c.Code == "ProcessDefinitionRefused");

            var own = await harness.PreviewAsync(source.Tenant, bytes);

            own.Warnings.Should().NotContain(c => c.Code == "RunAsUserMissing",
                "the run as user exists in the tenant being previewed");
        }

        [Fact]
        public async Task ThePreviewBlocksOnAFailingDefinitionAndOnlyWarnsWhenTheCallerWillSkipItAsync()
        {
            var source = await SourceAsync("PvS");
            var target = await TargetAsync("PvT");
            var bytes = PreservationHarness.Encrypt(await TamperedAsync(source.Tenant));

            var blocked = await harness.PreviewAsync(target, bytes);

            var blocker = blocked.Blockers.Should().ContainSingle(c => c.Code == "ProcessDefinitionRefused").Subject;

            blocker.Message.Should().Contain(ProcessPreservationSeed.ReviewKey);
            blocked.Warnings.Should().NotContain(c => c.Code == "ProcessDefinitionSkipped");

            var skipping = await harness.PreviewAsync(target, bytes, true);

            skipping.Blockers.Should().NotContain(c => c.Code == "ProcessDefinitionRefused");

            skipping.Warnings.Should().ContainSingle(c => c.Code == "ProcessDefinitionSkipped").Which.Message
                .Should().Contain(ProcessPreservationSeed.ReviewKey);
        }

        [Fact]
        public async Task ARestoreThatFailsTheGuardSurfacesTheNamedReasonNotAnUnexpectedErrorAsync()
        {
            var source = await SourceAsync("SrS");

            await using (var dbContext = fx.GetDbContext())
            {
                var roleId = await dbContext.RoleRegistry.Where(w => w.Guid == source.Tenant.RoleGuid)
                    .Select(s => s.Id).SingleAsync();

                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    PermissionSpecificationId = 63,
                    RoleRegistryId = roleId,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            await using var library = new Jube.Preservation.Preservation(fx.GetApplicationDbContext(),
                source.Tenant.UserName,
                new ProcessDefinitionGuard());

            var snapshot = await library.SnapshotAsync(new ExportOptions { Lists = true, Dictionaries = true },
                (byte)PreservationSnapshotSource.PreservationPage, "ZzTest refused restore");

            await using (var dbContext = fx.GetDbContext())
            {
                var body = JObject.Parse((await dbContext.PreservationSnapshot.SingleAsync(w => w.Id == snapshot.Id))
                    .Json!);

                var approved = ((JArray)body["Payload"]!["Process"]!["ProcessDefinitionVersion"]!)
                    .Single(s => (int)s["StatusId"]! == (int)ProcessDefinitionVersionStatus.Approved
                                 && s["RunAsUser"] != null);

                approved["Content"] = ProcessDocuments.Process(ForbiddenScriptTask, ProcessPreservationSeed.ReviewKey);

                await dbContext.PreservationSnapshot.Where(w => w.Id == snapshot.Id)
                    .Set(s => s.Json, body.ToString(Newtonsoft.Json.Formatting.None))
                    .UpdateAsync();
            }

            var audit = new TestLog();

            await using var serviceContext = fx.GetApplicationDbContext();

            var snapshots = await PreservationHarness.BuildSnapshotServiceAsync(serviceContext,
                source.Tenant.UserName, audit);

            var act = () => snapshots.ImportAsync(snapshot.Id);

            var refusal = (await act.Should().ThrowAsync<ProcessDefinitionRefusedPreservationException>()).Which;

            refusal.DefinitionKey.Should().Be(ProcessPreservationSeed.ReviewKey);
            refusal.Message.Should().Contain(ProcessPreservationSeed.ReviewKey);

            audit.Entries.Select(s => s.Message.ToString()).Should().Contain(m =>
                m.Contains("process-refused") && m.Contains("definition=" + ProcessPreservationSeed.ReviewKey));
        }
    }
}