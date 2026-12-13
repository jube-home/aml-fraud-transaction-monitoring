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
using Jube.Dto.Repository.VisualisationRegistryDatasource;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using VisualisationRegistryDatasourceService =
    Jube.Service.Repository.VisualisationRegistryDatasource.VisualisationRegistryDatasourceService;

namespace Jube.Test.Audit.Features.Support
{
// ReSharper disable MemberCanBeMadeStatic.Global, MemberCanBeMadeStatic.Local
    internal sealed class VisualisationHarness(DatabaseFixture fx)
    {
        public const int DatasourcePermissionSpec = 33;

        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> createdDatasourceIds = [];
        private readonly List<int> createdParameterIds = [];
        private readonly List<int> createdRegistryIds = [];
        private readonly List<int> createdRoleIds = [];
        private readonly List<int> createdTenantIds = [];
        private readonly List<string> createdUserNames = [];

        public Task<VisualisationRegistryDatasourceService> BuildServiceAsync(DbContext dbContext, string userName,
            ILog? log = null)
        {
            var dynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ReportConnectionString"] = Environment.GetEnvironmentVariable("JubeTestConnectionString")
                                             ?? Environment.GetEnvironmentVariable("ConnectionString")
                                             ?? string.Empty
            });

            return VisualisationRegistryDatasourceService.CreateAsync(dbContext, userName, log ?? TestLog.NoOp,
                localizers, new NullServiceChangeBus(), dynamicEnvironment, TestLog.NoOp);
        }

        public async Task<(int TenantRegistryId, string UserName)> CreateTenantWithPermissionAsync(DbContext dbContext,
            string label, int[] specs)
        {
            var suffix = Guid.NewGuid().ToString("N")[..8];

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Tenant{label}{suffix}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }).ConfigureAwait(false);
            createdTenantIds.Add(tenantId);

            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.RoleRegistry
            {
                Guid = roleGuid,
                Name = $"{DatabaseFixture.Prefix}Role{label}{suffix}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantId,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }).ConfigureAwait(false);
            createdRoleIds.Add(roleId);

            foreach (var spec in specs)
            {
                await dbContext.InsertAsync(new Data.Poco.RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    PermissionSpecificationId = spec,
                    RoleRegistryId = roleId,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                }).ConfigureAwait(false);
            }

            var userName = $"{DatabaseFixture.Prefix}User{label}{suffix}";

            await dbContext.InsertAsync(new Data.Poco.UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1,
                PasswordLocked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            }).ConfigureAwait(false);
            createdUserNames.Add(userName);

            await dbContext.InsertAsync(new Data.Poco.UserInTenant { User = userName, TenantRegistryId = tenantId })
                .ConfigureAwait(false);

            return (tenantId, userName);
        }

        public async Task<int> CreateRegistryAsync(DbContext dbContext, int tenantRegistryId, string createdUser)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.VisualisationRegistry
            {
                Name = $"{DatabaseFixture.Prefix}Registry{Guid.NewGuid():N}"[..40],
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantRegistryId,
                Version = 1,
                CreatedUser = createdUser,
                CreatedDate = DateTime.UtcNow
            }).ConfigureAwait(false);

            createdRegistryIds.Add(id);

            return id;
        }

        public async Task<int> CreateParameterAsync(DbContext dbContext, int registryId, string name, int dataTypeId,
            string createdUser)
        {
            var id = await dbContext.InsertWithInt32IdentityAsync(new Data.Poco.VisualisationRegistryParameter
            {
                VisualisationRegistryId = registryId,
                Name = name,
                DataTypeId = dataTypeId,
                Guid = Guid.NewGuid(),
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Version = 1,
                CreatedUser = createdUser,
                CreatedDate = DateTime.UtcNow
            }).ConfigureAwait(false);

            createdParameterIds.Add(id);

            return id;
        }

        public static VisualisationRegistryDatasourceDto NewDto(int registryId, string name, string command)
        {
            return new VisualisationRegistryDatasourceDto
            {
                VisualisationRegistryId = registryId,
                Name = name,
                Active = true,
                Locked = false,
                Command = command,
                Priority = 1,
                RowSpan = 1,
                ColumnSpan = 1,
                IncludeGrid = true
            };
        }

        public void Track(int datasourceId)
        {
            createdDatasourceIds.Add(datasourceId);
        }

        public async Task CleanupAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceSeries>()
                .Where(w => createdDatasourceIds.Contains(w.VisualisationRegistryDatasourceId ?? 0)).DeleteAsync();

            await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasourceVersion>()
                .Where(w => createdDatasourceIds.Contains(w.VisualisationRegistryDatasourceId ?? 0)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.VisualisationRegistryDatasource>()
                .Where(w => createdDatasourceIds.Contains(w.Id)).DeleteAsync();

            await dbContext.GetTable<Data.Poco.VisualisationRegistryParameter>()
                .Where(w => createdParameterIds.Contains(w.Id)).DeleteAsync();

            var registryGuids = dbContext.GetTable<Data.Poco.VisualisationRegistry>()
                .Where(r => createdRegistryIds.Contains(r.Id)).Select(r => r.Guid);

            await dbContext.GetTable<Data.Poco.VisualisationRegistryRole>()
                .Where(w => registryGuids.Contains(w.VisualisationRegistryGuid)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.VisualisationRegistryVersion>()
                .Where(w => createdRegistryIds.Contains(w.VisualisationRegistryId)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.VisualisationRegistry>()
                .Where(w => createdRegistryIds.Contains(w.Id)).DeleteAsync();

            foreach (var userName in createdUserNames)
            {
                await dbContext.GetTable<Data.Poco.UserInTenant>().Where(w => w.User == userName).DeleteAsync();
                await dbContext.GetTable<Data.Poco.UserRegistry>().Where(w => w.Name == userName).DeleteAsync();
            }

            await dbContext.GetTable<Data.Poco.RoleRegistryPermission>()
                .Where(w => createdRoleIds.Contains(w.RoleRegistryId ?? 0)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.RoleRegistry>().Where(w => createdRoleIds.Contains(w.Id)).DeleteAsync();
            await dbContext.GetTable<Data.Poco.TenantRegistry>().Where(w => createdTenantIds.Contains(w.Id))
                .DeleteAsync();
        }
    }
}
// ReSharper restore MemberCanBeMadeStatic.Local, MemberCanBeMadeStatic.Global
