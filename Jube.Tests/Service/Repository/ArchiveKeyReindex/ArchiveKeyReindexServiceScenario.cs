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
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Dto.Options;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ArchiveKeyReindex;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Npgsql;

namespace Jube.Test.Service.Repository.ArchiveKeyReindex
{
// ReSharper disable MemberCanBeMadeStatic.Global, MemberCanBeMadeStatic.Local
    internal sealed class ArchiveKeyReindexServiceScenario : IAsyncDisposable
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly DatabaseFixture fx;

        private ArchiveKeyReindexServiceScenario(DatabaseFixture fx)
        {
            this.fx = fx;
        }

        public ArchiveKeyReindexServiceScenarioModel A { get; private set; } = null!;

        public ArchiveKeyReindexServiceScenarioModel B { get; private set; } = null!;

        public List<Guid> RowGuids { get; } = [];

        private int landlordTenantRegistryId;

        public static async Task<ArchiveKeyReindexServiceScenario> CreateAsync(DatabaseFixture fx)
        {
            var scenario = new ArchiveKeyReindexServiceScenario(fx);

            await using var dbContext = fx.GetDbContext();

            scenario.A = await CreateModelAsync(dbContext, fx.Seed.UserWithPermission);
            scenario.B = await CreateModelAsync(dbContext, fx.Seed.UserTenantB);

            scenario.landlordTenantRegistryId = await dbContext.UserInTenant
                .Where(w => w.User == fx.Seed.LandlordUser).Select(s => s.TenantRegistryId).FirstAsync();

            await scenario.SwitchLandlordAsync(scenario.A.TenantRegistryId);

            return scenario;
        }

        public async Task SwitchLandlordAsync(int tenantRegistryId)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.UserInTenant.Where(w => w.User == fx.Seed.LandlordUser)
                .Set(s => s.TenantRegistryId, tenantRegistryId).UpdateAsync();
        }

        public Task<ArchiveKeyReindexService> ServiceAsync(DbContext dbContext, string? userName)
        {
            return ArchiveKeyReindexService.CreateAsync(dbContext, userName, TestLog.NoOp, localizers,
                new NullServiceChangeBus(), TestLog.NoOp);
        }

        public async Task<Data.Poco.ArchiveKeyReindex> InsertAsync(ArchiveKeyReindexServiceScenarioModel model,
            string key,
            ArchiveKeyReindexStatus status, short sourceKindId = 6, Action<Data.Poco.ArchiveKeyReindex>? shape = null)
        {
            await using var dbContext = fx.GetDbContext();

            var row = new Data.Poco.ArchiveKeyReindex
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = model.TenantRegistryId,
                EntityAnalysisModelId = model.Id,
                SourceKindId = sourceKindId,
                SourceGuid = Guid.NewGuid(),
                Key = key,
                ProcessingTypeId = 1,
                ValueColumnId = 1,
                DataTypeId = 1,
                ExtractionId = 1,
                JsonPath = ["payload", key],
                StatusId = (short)status,
                RequestKindId = (short)ArchiveKeyReindexRequestKind.FlagApproved,
                RequestedDate = DateTime.UtcNow,
                RequestedUser = DatabaseFixture.Prefix
            };

            shape?.Invoke(row);

            var inserted = await new ArchiveKeyReindexRepository(dbContext).InsertAsync(row);

            RowGuids.Add(inserted.Guid);

            return inserted;
        }

        public async Task<Data.Poco.ArchiveKeyReindex> ReadAsync(Guid guid)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ArchiveKeyReindex.FirstAsync(w => w.Guid == guid);
        }

        public async Task ExecuteAsync(string sql, params (string Name, object Value)[] parameters)
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);

            foreach (var (name, value) in parameters)
            {
                command.Parameters.AddWithValue(name, value);
            }

            await command.ExecuteNonQueryAsync();
        }

        public async ValueTask DisposeAsync()
        {
            await SwitchLandlordAsync(landlordTenantRegistryId);

            var ids = new[] { A.Id, B.Id };

            await ExecuteAsync("DELETE FROM \"ArchiveKeyReindex\" WHERE \"EntityAnalysisModelId\" = ANY(@ids)",
                ("ids", ids));

            await ExecuteAsync("DELETE FROM \"EntityAnalysisModel\" WHERE \"Id\" = ANY(@ids)", ("ids", ids));
        }

        private static async Task<ArchiveKeyReindexServiceScenarioModel> CreateModelAsync(DbContext dbContext,
            string user)
        {
            var saved = await new EntityAnalysisModelRepository(dbContext, user).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}Rk{Guid.NewGuid():N}"[..40],
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0
                });

            return new ArchiveKeyReindexServiceScenarioModel(saved.Id, saved.Guid,
                saved.TenantRegistryId.GetValueOrDefault(), saved.Name);
        }
    }
}
// ReSharper restore MemberCanBeMadeStatic.Local, MemberCanBeMadeStatic.Global