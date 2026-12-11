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
using Jube.Data.Helpers;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Data.Seeding;
using Jube.Process.Abstractions.Models;
using LinqToDB;
using LinqToDB.Async;
using LinqToDB.Data;

namespace Jube.Data.Repository
{
    public class ProcessDefinitionRepository(DbContext dbContext, int tenantRegistryId, string userName)
    {
        public Task<List<ProcessDefinition>> ListAsync(CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .OrderBy(o => o.DefinitionKey)
                .ToListAsync(token);
        }

        public async Task<Dictionary<string, string>> GetNamesByDefinitionKeysAsync(
            IReadOnlyCollection<string> definitionKeys, CancellationToken token = default)
        {
            var keys = definitionKeys.Where(k => !string.IsNullOrEmpty(k)).Distinct().ToList();

            if (keys.Count == 0)
            {
                return new Dictionary<string, string>(StringComparer.Ordinal);
            }

            var rows = await dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                                                                   && w.KindId == (byte)ProcessDefinitionKind.Bpmn
                                                                   && keys.Contains(w.DefinitionKey))
                .Select(s => new { s.DefinitionKey, s.Name })
                .ToListAsync(token);

            return rows.ToDictionary(r => r.DefinitionKey, r => r.Name, StringComparer.Ordinal);
        }

        public Task<ProcessDefinition> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .FirstOrDefaultAsync(token);
        }

        public Task<ProcessDefinition> GetByKeyAsync(byte kindId, string definitionKey,
            CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId && w.Deleted == 0 && w.KindId == kindId
                                                                   && w.DefinitionKey == definitionKey)
                .FirstOrDefaultAsync(token);
        }

        public async Task<ProcessDefinition> InsertAsync(ProcessDefinition model, CancellationToken token = default)
        {
            model.Guid = Guid.NewGuid();
            model.TenantRegistryId = tenantRegistryId;
            model.CreatedDate = DateTime.UtcNow;
            model.CreatedUser = userName;
            model.Deleted = 0;
            model.DeletedDate = null;
            model.DeletedUser = null;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<int> DeleteAsync(int id, int? importId, CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.Deleted == 0)
                .Set(s => s.Deleted, (byte)1)
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .Set(s => s.DeletedUser, userName)
                .Set(s => s.ImportId, importId)
                .UpdateAsync(token);
        }

        public Task<int> UpdateNameAsync(int id, string name, CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId)
                .Set(s => s.Name, name)
                .UpdateAsync(token);
        }

        public Task<int> UpdateProcessTypeIdWhereNullAsync(int id, short processTypeId,
            CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.Id == id && w.TenantRegistryId == tenantRegistryId && w.Deleted == 0
                            && w.ProcessTypeId == null)
                .Set(s => s.ProcessTypeId, processTypeId)
                .UpdateAsync(token);
        }

        public Task<List<ProcessDefinition>> GetByDefinitionKeysAsync(IReadOnlyCollection<string> definitionKeys,
            CancellationToken token = default)
        {
            return dbContext.ProcessDefinition
                .Where(w => w.TenantRegistryId == tenantRegistryId && definitionKeys.Contains(w.DefinitionKey)
                                                                   && w.Deleted == 0)
                .ToListAsync(token);
        }

        public Task<List<int>> ListTenantRegistryIdAllTenantsAsync(CancellationToken token = default)
        {
            return dbContext.ProcessDefinition.Where(w => w.Deleted == 0).Select(s => s.TenantRegistryId).Distinct()
                .ToListAsync(token);
        }

        public Task<DefaultProvisionOutcome> InsertDefaultsAsync(string namesJson, int generation,
            CancellationToken token = default)
        {
            return CopyDefaultsAsync(
                "SELECT pg_temp.default_process_provision(@tenant, @user, @names::jsonb, @generation)::text",
                namesJson, generation, token);
        }

        public Task<DefaultProvisionOutcome> ResetDefaultsAsync(string namesJson, int generation,
            CancellationToken token = default)
        {
            return CopyDefaultsAsync(
                "SELECT pg_temp.default_process_reset(@tenant, @user, @names::jsonb, @generation)::text",
                namesJson, generation, token);
        }

        private Task<DefaultProvisionOutcome> CopyDefaultsAsync(string statement, string namesJson,
            int generation, CancellationToken token)
        {
            return DefaultProvisionCopy.CopyAsync(dbContext, DefaultProvisionSql.Process, statement, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("user", userName, DataType.NVarChar),
                new DataParameter("names", namesJson, DataType.NVarChar),
                new DataParameter("generation", generation, DataType.Int32));
        }
    }
}
