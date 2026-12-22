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

using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository;

namespace Jube.Preservation
{
    internal sealed class GraphPreservation(DbContext dbContext, int tenantRegistryId)
    {
        private const byte CaseEdgeKindId = 5;

        private readonly Dictionary<Guid, Guid> rekey = new();
        private readonly List<Guid> resettable = [];
        private List<GraphRegistry> registriesAcrossAllTenants = [];

        public IReadOnlyDictionary<Guid, Guid> Rekey => rekey;

        public static async Task<List<GraphRegistry>> ExportAsync(DbContext dbContext, int tenantRegistryId,
            CancellationToken token)
        {
            var registries = (await new GraphRegistryRepository(dbContext, tenantRegistryId)
                .GetOrderByIdAsync(token).ConfigureAwait(false)).ToList();

            var edgeRepository = new GraphRegistryEdgeRepository(dbContext, tenantRegistryId);

            foreach (var registry in registries)
            {
                registry.GraphRegistryEdge =
                [
                    .. await edgeRepository
                        .GetByGraphRegistryIdOrderByIdAsync(registry.Id, token).ConfigureAwait(false)
                ];
            }

            DateTimeKinds.MarkUtc(registries);
            DateTimeKinds.MarkUtc(registries.SelectMany(s => s.GraphRegistryEdge));

            return registries;
        }

        public static async Task<List<GraphRegistryRole>> ExportRolesAsync(DbContext dbContext, int tenantRegistryId,
            CancellationToken token)
        {
            var roles = (await new GraphRegistryRoleRepository(dbContext, tenantRegistryId)
                .GetAllDescAsync(token).ConfigureAwait(false)).ToList();

            DateTimeKinds.MarkUtc(roles);

            return roles;
        }

        public Guid Remap(Guid guid)
        {
            return rekey.GetValueOrDefault(guid, guid);
        }

        public async Task ClearAsync(int importId, CancellationToken token)
        {
            var registryRepository = new GraphRegistryRepository(dbContext, tenantRegistryId);
            registriesAcrossAllTenants = await registryRepository.GetAllTenantsAsync(token).ConfigureAwait(false);

            var edgeRepository = new GraphRegistryEdgeRepository(dbContext, tenantRegistryId);

            resettable.AddRange((await edgeRepository.GetOrderByIdAsync(token).ConfigureAwait(false))
                .Where(w => w.KindId != CaseEdgeKindId)
                .Select(s => s.Guid));

            await new GraphRegistryRoleRepository(dbContext, tenantRegistryId)
                .DeleteByTenantRegistryIdOutsideOfInstanceAsync(tenantRegistryId, importId, token)
                .ConfigureAwait(false);

            await edgeRepository.DeleteByTenantRegistryIdOutsideOfInstanceAsync(tenantRegistryId, importId, token)
                .ConfigureAwait(false);

            await registryRepository.DeleteByTenantRegistryIdOutsideOfInstanceAsync(tenantRegistryId, importId, token)
                .ConfigureAwait(false);
        }

        public async Task ImportAsync(IEnumerable<GraphRegistry> registries, int importId, CancellationToken token)
        {
            var registryRepository = new GraphRegistryRepository(dbContext, tenantRegistryId);
            var edgeRepository = new GraphRegistryEdgeRepository(dbContext, tenantRegistryId);

            foreach (var registry in registries)
            {
                var rekeyRegistry = registriesAcrossAllTenants.Any(a => a.Guid == registry.Guid)
                                    && registriesAcrossAllTenants.All(a =>
                                        a.Guid != registry.Guid || a.TenantRegistryId != tenantRegistryId);

                var edges = (registry.GraphRegistryEdge ?? []).ToList();

                if (rekeyRegistry)
                {
                    rekey.TryAdd(registry.Guid, Guid.NewGuid());
                    registry.Guid = rekey[registry.Guid];
                }

                registry.ImportId = importId;

                var registryId = (await registryRepository.InsertAsync(registry, token).ConfigureAwait(false)).Id;

                foreach (var edge in edges)
                {
                    edge.GraphRegistryId = registryId;
                    edge.ImportId = importId;

                    if (rekeyRegistry)
                    {
                        rekey.TryAdd(edge.Guid, Guid.NewGuid());
                        edge.Guid = rekey[edge.Guid];
                    }

                    await edgeRepository.InsertAsync(edge, token).ConfigureAwait(false);

                    if (edge.KindId != CaseEdgeKindId)
                    {
                        resettable.Add(edge.Guid);
                    }
                }
            }

            await new GraphBuildStateRepository(dbContext, tenantRegistryId)
                .ResetAsync([.. resettable.Distinct()], token).ConfigureAwait(false);
        }

        public async Task RemapModelsAsync(IReadOnlyDictionary<Guid, Guid> modelRekey, int importId,
            CancellationToken token)
        {
            var edgeRepository = new GraphRegistryEdgeRepository(dbContext, tenantRegistryId);

            foreach (var (fromGuid, toGuid) in modelRekey)
            {
                await edgeRepository.UpdateEntityAnalysisModelGuidByImportIdAsync(fromGuid, toGuid, importId, token)
                    .ConfigureAwait(false);
            }
        }

        public async Task ImportRolesAsync(IEnumerable<GraphRegistryRole> roles,
            IReadOnlyDictionary<Guid, Guid> roleRegistryRekey, int importId, CancellationToken token)
        {
            var roleRepository = new GraphRegistryRoleRepository(dbContext, tenantRegistryId);

            foreach (var role in roles)
            {
                role.GraphRegistryGuid = Remap(role.GraphRegistryGuid);

                role.RoleRegistryGuid = roleRegistryRekey.TryGetValue(role.RoleRegistryGuid, out var roleGuid)
                    ? roleGuid
                    : role.RoleRegistryGuid;

                role.ImportId = importId;

                await roleRepository.InsertAsync(role, token).ConfigureAwait(false);
            }
        }
    }
}