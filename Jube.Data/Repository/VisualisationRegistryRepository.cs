using Jube.Data.Extensions;
using Jube.Data.Helpers;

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

namespace Jube.Data.Repository
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Threading;
    using System.Threading.Tasks;
    using Context;
    using LinqToDB;
    using LinqToDB.Async;
    using LinqToDB.Data;
    using Models;
    using Poco;
    using Security;
    using Seeding;

    public class VisualisationRegistryRepository
    {
        private readonly DbContext dbContext;
        private readonly int tenantRegistryId;
        private readonly string userName;

        public VisualisationRegistryRepository(DbContext dbContext, string userName)
        {
            this.dbContext = dbContext;
            this.userName = userName;

            tenantRegistryId = this.dbContext.UserInTenant.Where(w => w.User == this.userName)
                .Select(s => s.TenantRegistryId).FirstOrDefault();
        }

        public VisualisationRegistryRepository(DbContext dbContext, int tenantRegistryId)
        {
            this.dbContext = dbContext;
            this.tenantRegistryId = tenantRegistryId;
        }

        public Task<List<VisualisationRegistry>> GetAllTenantsAsync(CancellationToken token = default)
        {
            return dbContext.VisualisationRegistry.Where(w => w.Deleted == null || w.Deleted == 0).ToListAsync(token);
        }

        public Task<VisualisationRegistry> GetByNameAsync(string name, CancellationToken token = default)
        {
            return dbContext.VisualisationRegistry
                .FirstOrDefaultAsync(f =>
                    f.TenantRegistryId == tenantRegistryId
                    && (f.Deleted == 0 || f.Deleted == null)
                    && f.Name.ToLower() == name.ToLower(), token);
        }

        public async Task<IEnumerable<VisualisationRegistry>> GetOrderByIdAsync(CancellationToken token = default)
        {
            return await dbContext.VisualisationRegistry.Where(w =>
                    w.TenantRegistryId == tenantRegistryId
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<VisualisationRegistry> GetByGuidAsync(Guid guid, CancellationToken token = default)
        {
            return dbContext.VisualisationRegistry.FirstOrDefaultAsync(w => w.Guid == guid
                                                                            && w.TenantRegistryId == tenantRegistryId
                                                                            && (w.Deleted == 0 || w.Deleted == null),
                token);
        }

        public Task<VisualisationRegistry> GetByGuidActiveOnlyAsync(Guid guid, CancellationToken token = default)
        {
            return VisualisationVisibility.Visible(dbContext, userName).FirstOrDefaultAsync(w => w.Guid == guid
                && w.TenantRegistryId == tenantRegistryId
                && w.Active == 1
                && (w.Deleted == 0 || w.Deleted == null), token);
        }

        public Task<List<VisualisationRegistry>> GetActiveOnlyAsync(CancellationToken token = default)
        {
            return VisualisationVisibility.Visible(dbContext, userName).Where(w =>
                    w.TenantRegistryId == tenantRegistryId
                    && w.Active == 1
                    && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public Task<VisualisationRegistry> GetByIdAsync(int id, CancellationToken token = default)
        {
            return dbContext.VisualisationRegistry.FirstOrDefaultAsync(w => w.Id == id
                                                                            && w.TenantRegistryId == tenantRegistryId
                                                                            && (w.Deleted == 0 || w.Deleted == null),
                token);
        }

        public async Task<IEnumerable<VisualisationRegistry>> GetByDirectoryActiveOrderByIdDescAsync(
            CancellationToken token = default)
        {
            return await VisualisationVisibility.Visible(dbContext, userName)
                .Where(w => (w.ContextKindId == null || w.ContextKindId == 1)
                            && w.Active == 1
                            && w.TenantRegistryId == tenantRegistryId
                            && (w.Deleted == 0 || w.Deleted == null))
                .OrderBy(o => o.Id).ToListAsync(token);
        }

        public async Task<VisualisationRegistry> InsertAsync(VisualisationRegistry model,
            CancellationToken token = default)
        {
            model.CreatedUser = userName ?? model.CreatedUser;
            model.Guid = model.Guid == Guid.Empty ? Guid.NewGuid() : model.Guid;
            model.CreatedDate = DateTime.UtcNow;
            model.TenantRegistryId = tenantRegistryId;
            model.Version = 1;
            model.Id = await dbContext.InsertWithInt32IdentityAsync(model, token: token);

            return model;
        }

        public Task<VisualisationRegistry> UpdateAsync(VisualisationRegistry model, CancellationToken token = default)
        {
            return dbContext.InTransactionAsync(() => UpdateVersionedAsync(model, token), token);
        }

        public async Task DeleteAsync(int id, CancellationToken token = default)
        {
            var record = await dbContext.VisualisationRegistry
                .FirstOrDefaultAsync(w => w.TenantRegistryId == tenantRegistryId
                                          && w.Id == id
                                          && (w.Deleted == 0 || w.Deleted == null)
                                          && (w.Locked == 0 || w.Locked == null), token);

            if (record == null)
            {
                throw new KeyNotFoundException();
            }

            record.DeletedUser = userName;
            record.DeletedDate = DateTime.UtcNow;
            record.Deleted = 1;
            await dbContext.UpdateAsync(record, token: token);
        }

        public Task DeleteByTenantRegistryIdOutsideOfInstanceAsync(int tenantRegistryIdOutsideOfInstance, int importId,
            CancellationToken token = default)
        {
            return dbContext.VisualisationRegistry
                .Where(d => d.TenantRegistryId == tenantRegistryIdOutsideOfInstance
                            && (d.Deleted == 0 || d.Deleted == null))
                .Set(s => s.ImportId, importId)
                .Set(s => s.Deleted, Convert.ToByte(1))
                .Set(s => s.DeletedDate, DateTime.UtcNow)
                .UpdateAsync(token);
        }

        public Task<DefaultProvisionOutcome> InsertDefaultsAsync(string createdUser, Guid roleRegistryGuid,
            string namesJson, int generation, CancellationToken token = default)
        {
            return CopyDefaultsAsync(
                "SELECT pg_temp.default_visualisation_provision(@tenant, @user, @role, @names::jsonb, " +
                "@generation)::text",
                createdUser, roleRegistryGuid, namesJson, generation, token);
        }

        public Task<DefaultProvisionOutcome> ResetDefaultsAsync(string createdUser, Guid roleRegistryGuid,
            string namesJson, int generation, CancellationToken token = default)
        {
            return CopyDefaultsAsync(
                "SELECT pg_temp.default_visualisation_reset(@tenant, @user, @role, @names::jsonb, @generation)::text",
                createdUser, roleRegistryGuid, namesJson, generation, token);
        }

        private async Task<VisualisationRegistry> UpdateVersionedAsync(VisualisationRegistry model,
            CancellationToken token)
        {
            var existing = await dbContext.VisualisationRegistry.FirstOrDefaultAsync(w => w.Id
                == model.Id
                && w.TenantRegistryId == tenantRegistryId
                && (w.Deleted == 0 || w.Deleted == null)
                && (w.Locked == 0 || w.Locked == null), token);

            if (existing == null)
            {
                throw new KeyNotFoundException();
            }

            model.CreatedUser = existing.CreatedUser;
            model.CreatedDate = existing.CreatedDate;
            model.UpdatedUser = userName;
            model.UpdatedDate = DateTime.UtcNow;
            model.TenantRegistryId = tenantRegistryId;
            await OptimisticConcurrency.ClaimAsync<VisualisationRegistry>(dbContext, existing.Id, model.Version,
                existing.Version, token);
            model.Version = existing.Version.GetValueOrDefault() + 1;
            model.Guid = existing.Guid;
            model.ImportId = existing.ImportId;
            model.DefaultTemplateGuid = existing.DefaultTemplateGuid;

            await dbContext.UpdateAsync(model, token: token);

            var audit = new VisualisationRegistryVersion
            {
                VisualisationRegistryId = existing.Id,
                Name = existing.Name,
                Description = existing.Description,
                Active = existing.Active,
                Locked = existing.Locked,
                ContextKindId = existing.ContextKindId,
                Columns = existing.Columns,
                ColumnWidth = existing.ColumnWidth,
                RowHeight = existing.RowHeight,
                CreatedUser = existing.CreatedUser,
                CreatedDate = existing.CreatedDate,
                UpdatedUser = existing.UpdatedUser,
                UpdatedDate = existing.UpdatedDate,
                Deleted = existing.Deleted,
                DeletedUser = existing.DeletedUser,
                DeletedDate = existing.DeletedDate,
                Version = existing.Version,
                DefaultTemplateGuid = existing.DefaultTemplateGuid
            };

            await dbContext.InsertAsync(audit, token: token);

            return model;
        }

        private Task<DefaultProvisionOutcome> CopyDefaultsAsync(string statement, string createdUser,
            Guid roleRegistryGuid, string namesJson, int generation, CancellationToken token)
        {
            return DefaultProvisionCopy.CopyAsync(dbContext, DefaultProvisionSql.Visualisation, statement, token,
                new DataParameter("tenant", tenantRegistryId, DataType.Int32),
                new DataParameter("user", createdUser, DataType.NVarChar),
                new DataParameter("role", roleRegistryGuid, DataType.Guid),
                new DataParameter("names", namesJson, DataType.NVarChar),
                new DataParameter("generation", generation, DataType.Int32));
        }
    }
}