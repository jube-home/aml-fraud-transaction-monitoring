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
using Jube.Data.Poco;
using Jube.Data.Repository;
using Jube.Preservation.Models;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Preservation
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class GraphPreservationTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const byte EventEdgeKind = 1;
        private const byte CaseEdgeKind = 5;

        private readonly PreservationHarness harness = new(fx);
        private readonly List<int> tenantIds = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var registryGuids = await dbContext.GraphRegistry.Where(w => tenantIds.Contains(w.TenantRegistryId ?? 0))
                .Select(s => s.Guid).ToListAsync();

            var edgeGuids = await dbContext.GraphRegistryEdge
                .Where(w => dbContext.GraphRegistry.Any(a => a.Id == w.GraphRegistryId
                                                             && tenantIds.Contains(a.TenantRegistryId ?? 0)))
                .Select(s => s.Guid).ToListAsync();

            await dbContext.GraphBuildState.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            await dbContext.GraphRegistryRole.Where(w => registryGuids.Contains(w.GraphRegistryGuid)).DeleteAsync();
            await dbContext.GraphRegistryEdge.Where(w => edgeGuids.Contains(w.Guid)).DeleteAsync();
            await dbContext.GraphRegistry.Where(w => registryGuids.Contains(w.Guid)).DeleteAsync();
        }

        private sealed record GraphSource(PreservationTenant Tenant, Guid RegistryGuid, Guid EventEdgeGuid,
            Guid CaseEdgeGuid, int ModelId, int WorkflowId);

        private async Task<PreservationTenant> TenantAsync(string label)
        {
            var tenant = await harness.CreateTenantAsync(label);
            tenantIds.Add(tenant.Id);

            return tenant;
        }

        private async Task<GraphSource> SeedAsync(string label)
        {
            var tenant = await TenantAsync(label);
            var modelId = await harness.CreateModelAsync(tenant, label);

            await using var dbContext = fx.GetDbContext();

            var registry = await new GraphRegistryRepository(dbContext, tenant.Id).InsertAsync(
                RegistryRow($"{DatabaseFixture.Prefix}Gr{label}{Guid.NewGuid():N}"[..40]));

            var edges = new GraphRegistryEdgeRepository(dbContext, tenant.Id);

            var eventEdge = await edges.InsertAsync(EdgeRow(registry.Id, "Pays", EventEdgeKind));
            var caseEdge = await edges.InsertAsync(EdgeRow(registry.Id, "In case", CaseEdgeKind));

            await new GraphRegistryRoleRepository(dbContext, tenant.Id).InsertAsync(new GraphRegistryRole
            {
                GraphRegistryGuid = registry.Guid,
                RoleRegistryGuid = tenant.RoleGuid,
                CreatedUser = tenant.UserName
            });

            var workflowId = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflow
            {
                Guid = Guid.NewGuid(),
                Name = $"{DatabaseFixture.Prefix}GrWorkflow{label}",
                EntityAnalysisModelId = modelId,
                GraphRegistryGuid = registry.Guid,
                EnableGraph = 1,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });

            await dbContext.InsertAsync(new EntityAnalysisModelGraphRecall
            {
                EntityAnalysisModelId = modelId,
                Name = "Recall",
                RequestXPathName = "Account",
                NodeKey = "AccountKey",
                ResponsePayload = 0,
                ReportTable = 0,
                GraphRegistryGuid = registry.Guid,
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = tenant.UserName
            });

            return new GraphSource(tenant, registry.Guid, eventEdge.Guid, caseEdge.Guid, modelId, workflowId);
        }

        private static GraphRegistry RegistryRow(string name)
        {
            return new GraphRegistry
            {
                Name = name,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                ContextKindId = 1,
                DefaultLayoutId = 1,
                DefaultHops = 2,
                DefaultWindowDays = 30,
                RenderCap = 150,
                HubPolicyId = 1
            };
        }

        private static GraphRegistryEdge EdgeRow(int registryId, string name, byte kind)
        {
            return new GraphRegistryEdge
            {
                GraphRegistryId = registryId,
                Name = name,
                KindId = kind,
                FromKey = "AccountKey",
                ToKey = "BeneficiaryKey",
                HalfLifeDays = 90,
                KindPrior = 1,
                Hard = 0,
                Restricted = 0,
                Active = 1,
                Locked = 0,
                Deleted = 0
            };
        }

        private async Task<byte[]> ExportAsync(PreservationTenant tenant, bool roles)
        {
            return await harness.ExportAsync(tenant, PreservationHarness.ExportOptionsFor(roles: roles));
        }

        private async Task<List<GraphRegistry>> LiveRegistriesAsync(int tenantId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.GraphRegistry
                .Where(w => w.TenantRegistryId == tenantId && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync();
        }

        [Fact]
        public async Task TheExportCarriesTheRegistryItsEdgesAndItsRoleGrantsAsync()
        {
            var source = await SeedAsync("GxE");

            var wrapper = PreservationHarness.Decrypt(await ExportAsync(source.Tenant, true));

            var registry = wrapper.Payload!.GraphRegistry.Should().ContainSingle().Subject;

            registry.Guid.Should().Be(source.RegistryGuid);
            registry.GraphRegistryEdge.Select(s => s.Name).Should().BeEquivalentTo("Pays", "In case");

            wrapper.Payload.EntityPermission!.GraphRegistryRole.Should().ContainSingle()
                .Which.RoleRegistryGuid.Should().Be(source.Tenant.RoleGuid);
        }

        [Fact]
        public async Task ARegistryRoundTripsIntoAnotherTenantRekeyedAndEveryReferenceResolvesAsync()
        {
            var source = await SeedAsync("GxR");
            var target = await TenantAsync("GxRT");

            await harness.ImportAsync(target, await ExportAsync(source.Tenant, false));

            var imported = (await LiveRegistriesAsync(target.Id)).Should().ContainSingle().Subject;

            imported.Guid.Should().NotBe(source.RegistryGuid, "the guid already exists in another tenant");

            await using var dbContext = fx.GetDbContext();

            var original = await dbContext.GraphRegistry.SingleAsync(w => w.Guid == source.RegistryGuid
                                                                          && w.TenantRegistryId == source.Tenant.Id);

            RowCompare.ColumnProperties(typeof(GraphRegistry))
                .Where(w => w.Name is nameof(GraphRegistry.Name) or nameof(GraphRegistry.ContextKindId)
                    or nameof(GraphRegistry.DefaultLayoutId) or nameof(GraphRegistry.DefaultHops)
                    or nameof(GraphRegistry.DefaultWindowDays) or nameof(GraphRegistry.RenderCap)
                    or nameof(GraphRegistry.HubPolicyId) or nameof(GraphRegistry.Active))
                .Should().OnlyContain(o => Equals(o.GetValue(imported), o.GetValue(original)));

            var edges = await dbContext.GraphRegistryEdge
                .Where(w => w.GraphRegistryId == imported.Id && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Name).ToListAsync();

            edges.Select(s => (s.Name, s.KindId, s.FromKey, s.ToKey, s.HalfLifeDays, s.KindPrior))
                .Should().Equal(("In case", (byte?)5, "AccountKey", "BeneficiaryKey", 90, 1d),
                    ("Pays", (byte?)1, "AccountKey", "BeneficiaryKey", 90, 1d));

            edges.Select(s => s.Guid).Should().NotContain([source.EventEdgeGuid, source.CaseEdgeGuid]);
            edges.Should().OnlyContain(o => o.ImportId != null);

            var model = await dbContext.EntityAnalysisModel.SingleAsync(w =>
                w.TenantRegistryId == target.Id && (w.Deleted == 0 || w.Deleted == null));

            var workflow = await dbContext.CaseWorkflow.SingleAsync(w =>
                w.EntityAnalysisModelId == model.Id && (w.Deleted == 0 || w.Deleted == null));

            workflow.GraphRegistryGuid.Should().Be(imported.Guid,
                "the workflow's graph reference follows the re-keyed registry");

            (await dbContext.EntityAnalysisModelGraphRecall.SingleAsync(w =>
                w.EntityAnalysisModelId == model.Id && (w.Deleted == 0 || w.Deleted == null)))
                .GraphRegistryGuid.Should().Be(imported.Guid);

            (await dbContext.GraphRegistryRole.CountAsync(w => w.GraphRegistryGuid == imported.Guid))
                .Should().Be(0, "the package carried no roles, so no role can be granted");

            var sourceAfter = await dbContext.GraphRegistry.SingleAsync(w => w.Guid == source.RegistryGuid);

            sourceAfter.TenantRegistryId.Should().Be(source.Tenant.Id);
            sourceAfter.Deleted.Should().NotBe(1, "the source is never changed");

            (await dbContext.CaseWorkflow.SingleAsync(w => w.Id == source.WorkflowId)).GraphRegistryGuid.Should()
                .Be(source.RegistryGuid);
        }

        [Fact]
        public async Task ReimportingIntoTheSameTenantKeepsGuidsSoftDeletesTheOldRowsAndResetsTheBuildOfEventEdgesOnlyAsync()
        {
            var source = await SeedAsync("GxS");
            var bytes = await ExportAsync(source.Tenant, true);

            await using (var seed = fx.GetDbContext())
            {
                await seed.InsertAsync(new GraphBuildState
                {
                    TenantRegistryId = source.Tenant.Id,
                    GraphRegistryEdgeGuid = source.EventEdgeGuid,
                    LastArchiveKeyId = 900,
                    StateId = 1
                });

                await seed.InsertAsync(new GraphBuildState
                {
                    TenantRegistryId = source.Tenant.Id,
                    GraphRegistryEdgeGuid = source.CaseEdgeGuid,
                    LastArchiveKeyId = 700,
                    StateId = 1
                });

                await new GraphRegistryRepository(seed, source.Tenant.Id).InsertAsync(
                    RegistryRow($"{DatabaseFixture.Prefix}GrOnlyHere{Guid.NewGuid():N}"[..40]));
            }

            await harness.ImportAsync(source.Tenant, bytes);

            await using var dbContext = fx.GetDbContext();

            var live = await LiveRegistriesAsync(source.Tenant.Id);

            live.Should().ContainSingle().Which.Guid.Should().Be(source.RegistryGuid,
                "the registry already belongs to this tenant, so its guid is kept");

            var all = await dbContext.GraphRegistry.Where(w => w.TenantRegistryId == source.Tenant.Id).ToListAsync();

            all.Should().HaveCount(3, "the original and the registry the package lacks are soft deleted, not removed");
            all.Where(w => w.Deleted == 1).Should().HaveCount(2).And.OnlyContain(o => o.ImportId != null
                && o.DeletedDate != null);

            all.Single(s => s.Deleted != 1).ImportId.Should().Be(all.First(f => f.Deleted == 1).ImportId);

            var edges = await dbContext.GraphRegistryEdge
                .Where(w => w.GraphRegistryId == live[0].Id && (w.Deleted == 0 || w.Deleted == null)).ToListAsync();

            edges.Select(s => s.Guid).Should().BeEquivalentTo([source.EventEdgeGuid, source.CaseEdgeGuid]);

            (await dbContext.GraphRegistryEdge.CountAsync(w => w.Guid == source.EventEdgeGuid && w.Deleted == 1))
                .Should().Be(1, "the superseded edge row is soft deleted");

            var states = await dbContext.GraphBuildState.Where(w => w.TenantRegistryId == source.Tenant.Id)
                .ToListAsync();

            states.Single(s => s.GraphRegistryEdgeGuid == source.CaseEdgeGuid).LastArchiveKeyId.Should().Be(700,
                "an event edge is rebuilt from its definition, but the case edge counts cases that must not be " +
                "counted twice");

            states.Where(s => s.GraphRegistryEdgeGuid == source.EventEdgeGuid).Should().OnlyContain(
                s => s.LastArchiveKeyId == 0 && s.Nodes == 0 && s.Edges == 0 && s.Events == 0 && s.StateId == 1,
                "the build state of an event edge is reset in place, because the application role cannot delete it");

            var roles = await dbContext.GraphRegistryRole.Where(w => w.GraphRegistryGuid == source.RegistryGuid)
                .ToListAsync();

            roles.Where(w => w.Deleted != 1).Should().ContainSingle().Which.RoleRegistryGuid.Should()
                .Be(source.Tenant.RoleGuid);

            roles.Count(c => c.Deleted == 1).Should().Be(1);
        }

        [Fact]
        public async Task APackageWithoutAGraphSectionLeavesTheTargetsGraphConfigurationAloneAsync()
        {
            var source = await SeedAsync("GxL");
            var target = await SeedAsync("GxLT");
            var wrapper = PreservationHarness.Decrypt(await ExportAsync(source.Tenant, false));

            wrapper.Payload!.GraphRegistry.Should().NotBeNull();
            wrapper.Payload.GraphRegistry = null;
            wrapper.Payload.EntityPermission!.GraphRegistryRole = null;

            await harness.ImportAsync(target.Tenant, PreservationHarness.Encrypt(wrapper));

            (await LiveRegistriesAsync(target.Tenant.Id)).Should().ContainSingle().Which.Guid.Should()
                .Be(target.RegistryGuid);

            await using var dbContext = fx.GetDbContext();

            (await dbContext.GraphRegistryEdge.CountAsync(w => w.Guid == target.EventEdgeGuid && w.Deleted == 0))
                .Should().Be(1);
        }

        [Fact]
        public async Task AGrantOnARegistryOrRoleThePackageDoesNotCarryIsDroppedAsync()
        {
            var source = await SeedAsync("GxD");
            var wrapper = PreservationHarness.Decrypt(await ExportAsync(source.Tenant, true));

            wrapper.Payload!.EntityPermission!.GraphRegistryRole =
            [
                .. wrapper.Payload.EntityPermission.GraphRegistryRole!,
                new GraphRegistryRole
                {
                    GraphRegistryGuid = Guid.NewGuid(), RoleRegistryGuid = source.Tenant.RoleGuid, Guid = Guid.NewGuid()
                },
                new GraphRegistryRole
                {
                    GraphRegistryGuid = source.RegistryGuid, RoleRegistryGuid = Guid.NewGuid(), Guid = Guid.NewGuid()
                }
            ];

            await harness.ImportAsync(source.Tenant, PreservationHarness.Encrypt(wrapper));

            await using var dbContext = fx.GetDbContext();

            var live = await dbContext.GraphRegistryRole.Where(w => w.GraphRegistryGuid == source.RegistryGuid
                                                                    && w.Deleted != 1).ToListAsync();

            live.Should().ContainSingle().Which.RoleRegistryGuid.Should().Be(source.Tenant.RoleGuid);
        }

        [Fact]
        public async Task AFailureAfterTheGraphIsImportedRollsTheGraphAndTheWholeImportBackAsync()
        {
            var source = await SeedAsync("GxF");
            var target = await SeedAsync("GxFT");
            var wrapper = PreservationHarness.Decrypt(await ExportAsync(source.Tenant, false));

            wrapper.Payload!.GraphRegistry.Should().NotBeEmpty();

            wrapper.Payload.Process = new ProcessPayload
            {
                ProcessHook = [ProcessPreservationSeed.Hook(new string('x', 500), null, null)]
            };

            var act = () => harness.ImportAsync(target.Tenant, PreservationHarness.Encrypt(wrapper));

            await act.Should().ThrowAsync<Exception>();

            (await LiveRegistriesAsync(target.Tenant.Id)).Should().ContainSingle().Which.Guid.Should()
                .Be(target.RegistryGuid, "the soft delete of the registry is rolled back with everything else");

            await using var dbContext = fx.GetDbContext();

            (await dbContext.EntityAnalysisModel.CountAsync(w => w.Id == target.ModelId && w.Deleted == 0))
                .Should().Be(1);

            (await dbContext.GraphRegistryEdge.CountAsync(w => w.Guid == target.EventEdgeGuid && w.Deleted == 0))
                .Should().Be(1);

            (await dbContext.GraphRegistryRole.CountAsync(w => w.GraphRegistryGuid == target.RegistryGuid
                                                               && w.Deleted != 1)).Should().Be(1);
        }
    }
}
