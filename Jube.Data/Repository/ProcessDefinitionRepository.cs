/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Process.Abstractions.Models;
using LinqToDB;
using LinqToDB.Async;

namespace Jube.Data.Repository
{
    public class ProcessDefinitionRepository(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public Task<List<ProcessDefinition>> ListAsync(CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId)
                .OrderBy(o => o.DefinitionKey)
                .ToListAsync(token);
        }

        public async Task<Dictionary<string, string>> NamesByKeysAsync(
            IReadOnlyCollection<string> definitionKeys, CancellationToken token = default)
        {
            var keys = definitionKeys.Where(k => !string.IsNullOrEmpty(k)).Distinct().ToList();

            if (keys.Count == 0)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            var rows = await dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.KindId == (byte)ProcessDefinitionKind.Bpmn
                                                                   && keys.Contains(w.DefinitionKey))
                .Select(s => new { s.DefinitionKey, s.Name })
                .ToListAsync(token);

            return rows.ToDictionary(r => r.DefinitionKey, r => r.Name, StringComparer.Ordinal);
        }

        public async Task<List<(string DefinitionKey, string Name)>> ListApprovedBpmnAsync(
            CancellationToken token = default)
        {
            var approved = (byte)ProcessDefinitionVersionStatus.Approved;
            var bpmn = (byte)ProcessDefinitionKind.Bpmn;

            var rows = await (from d in dbContext.ProcessDefinition
                              where d.TenantRegistryId == tenantRegistryId && d.KindId == bpmn
                                    && dbContext.ProcessDefinitionVersion.Any(v =>
                                        v.ProcessDefinitionId == d.Id && v.StatusId == approved)
                              orderby d.Name, d.DefinitionKey
                              select new { d.DefinitionKey, d.Name }).ToListAsync(token);

            return [.. rows.Select(r => (r.DefinitionKey, r.Name))];
        }

        public Task<ProcessDefinition> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .FirstOrDefaultAsync(token);
        }

        public Task<ProcessDefinition> GetByKeyAsync(byte kindId, string definitionKey,
            CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.KindId == kindId
                                                                   && w.DefinitionKey == definitionKey)
                .FirstOrDefaultAsync(token);
        }

        public async Task<ProcessDefinition> InsertAsync(ProcessDefinition model, CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.TenantRegistryId = tenantRegistryId;
            model.CreatedDate = DateTime.UtcNow;
            model.CreatedUser = userName;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }
    }
}
