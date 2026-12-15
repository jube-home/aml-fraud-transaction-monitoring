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
using System.Threading.Tasks;
using Jube.Data.Security;
using Jube.Test.Infrastructure.SeedStateDatabase;
using Xunit;

namespace Jube.Test.Audit.Platform.Support
{
    public sealed class MasterUpgradeFixture : IAsyncLifetime
    {
        public const string UserName = "ZzTestUpgradeUser";
        public const string Password = "ZzTestPassword1!";
        public const string HashKey = "ZzTestKey";
        public const string ApiKeyHash = "zztestupgradeapikeyhash0123456789abcdef0123456789abcdef01234567";
        public const string ArchiveJson = "{\"amount\":12.34,\"AccountId\":\"ZzTestAcc\"}";
        public const string CaseFileHex = "000102030405060708090a0b0c0d0e0f";
        public const string CaseNoteText = "ZzTest note text";

        private SeedStateDatabase? database;

        public SeedStateDatabase Database =>
            database ?? throw new InvalidOperationException("The fixture's database was not created.");

        public string PasswordHash { get; private set; } = string.Empty;

        public int TenantId { get; private set; }

        public int ModelId { get; private set; }

        public long ArchiveId { get; private set; }

        public Guid ArchiveGuid { get; } = Guid.NewGuid();

        public Guid ActiveModelGuid { get; } = Guid.NewGuid();

        public Guid InactiveModelGuid { get; } = Guid.NewGuid();

        public Guid AnalyticsInstanceGuid { get; } = Guid.NewGuid();

        public int CaseId { get; private set; }

        public async Task InitializeAsync()
        {
            database = await SeedStateDatabase.CreateAsync(SeedState.Named("intact"));
            PasswordHash = HashPassword.Argon2(Password, HashKey);

            await InsertMasterRowsAsync();
            await Database.MigrateAsync();
        }

        public async Task DisposeAsync()
        {
            if (database is not null)
            {
                await database.DisposeAsync();
            }
        }

        private async Task InsertMasterRowsAsync()
        {
            TenantId = await Database.ScalarAsync<int>("select min(\"Id\") from \"TenantRegistry\"");

            ModelId = await Database.ScalarAsync<int>($"""
                                                       insert into "EntityAnalysisModel" ("Name","TenantRegistryId","Active","Deleted","Version","Guid","CreatedDate","CreatedUser")
                                                       values ('ZzTestUpgradeModel', {TenantId}, 1, 0, 3, '{Guid.NewGuid()}', now(), 'ZzTest') returning "Id"
                                                       """);

            await Database.ExecuteAsync($"""
                                         insert into "EntityAnalysisModel" ("Name","TenantRegistryId","Active","Deleted","Version","Guid","CreatedDate","CreatedUser","EntryXPath","ReferenceDateXPath")
                                         values ('ZzTestActiveModel', {TenantId}, 1, 0, 1, '{ActiveModelGuid}', now(), 'ZzTest', '$.a', '$.d'),
                                                ('ZzTestInactiveModel', {TenantId}, 0, 0, 1, '{InactiveModelGuid}', now(), 'ZzTest', '$.b', '$.e');
                                         insert into "RedisMetric" ("CreatedDate","Instance","ConnectedClients","TotalKeys") values (now(), 'ZzTestInstance', 7, 123);
                                         insert into "RedisCallCounter" ("Call","Count","Instance","CreatedDate") values ('ZzTestGet', 42, 'ZzTestInstance', now());
                                         insert into "AdvancedAnalyticsInstance" ("Guid","TenantRegistryId","Name","CreatedDate") values ('{AnalyticsInstanceGuid}', {TenantId}, 'ZzTestAnalytics', now());
                                         """);

            foreach (var (name, elevation) in new[]
                     {
                         ("Elev20", "2.0"), ("Elev24", "2.4"), ("Elev25", "2.5"), ("Elev35", "3.5"),
                         ("ElevNull", "null")
                     })
            {
                await Database.ExecuteAsync($"""
                                             insert into "EntityAnalysisModelActivationRule"
                                             ("EntityAnalysisModelId","Name","ResponseElevation","EnableResponseElevation","Active","Deleted","Version","Guid","CreatedDate","CreatedUser")
                                             values ({ModelId}, 'ZzTest{name}', {elevation}, 1, 1, 0, 1, '{Guid.NewGuid()}', now(), 'ZzTest')
                                             """);
            }

            ArchiveId = await Database.ScalarAsync<long>($"""
                                                          insert into "Archive" ("Json","EntityAnalysisModelInstanceEntryGuid","EntryKeyValue","ResponseElevation","EntityAnalysisModelId","ActivationRuleCount","CreatedDate","ReferenceDate","Version")
                                                          values ('{ArchiveJson}'::jsonb, '{ArchiveGuid}', 'ZzTestAcc', 2.5, {ModelId}, 3, '2026-01-02 03:04:05', '2026-01-02 03:04:05', 1) returning "Id"
                                                          """);

            await Database.ExecuteAsync($"""
                                         insert into "ArchiveKey" ("ProcessingTypeId","Key","KeyValueString","EntityAnalysisModelInstanceEntryGuid","Version")
                                         values (1, 'AccountId', 'ZzTestAcc', '{ArchiveGuid}', 1), (1, 'amount', null, '{ArchiveGuid}', 1)
                                         """);

            CaseId = await Database.ScalarAsync<int>($"""
                                                      insert into "Case" ("EntityAnalysisModelInstanceEntryGuid","CreatedDate","CaseKey","CaseKeyValue","ClosedStatusId","Json")
                                                      values ('{ArchiveGuid}', now(), 'AccountId', 'ZzTestAcc', 1, '{ArchiveJson}'::jsonb) returning "Id"
                                                      """);

            await Database.ExecuteAsync($"""
                                         insert into "CaseEvent" ("CaseEventTypeId","CreatedUser","CreatedDate","CaseKey","CaseKeyValue","CaseId")
                                         values (1, 'ZzTest', now(), 'AccountId', 'ZzTestAcc', {CaseId}), (2, 'ZzTest', now(), 'AccountId', 'ZzTestAcc', {CaseId});
                                         insert into "CaseNote" ("Note","CreatedDate","CaseKey","CreatedUser","CaseKeyValue","CaseId")
                                         values ('{CaseNoteText}', now(), 'AccountId', 'ZzTest', 'ZzTestAcc', {CaseId});
                                         insert into "CaseFile" ("CaseId","CaseKey","CaseKeyValue","Name","ContentType","Extension","Size","Object","CreatedDate","CreatedUser","Deleted")
                                         values ({CaseId}, 'AccountId', 'ZzTestAcc', 'ZzTestFile', 'application/octet-stream', '.bin', 16, decode('{CaseFileHex}', 'hex'), now(), 'ZzTest', 0);
                                         """);

            await Database.ExecuteAsync($"""
                                         insert into "EntityApproval" ("TenantRegistryId","EntityApprovalKindId","EntityId","EntityVersion","StateId","Note","CreatedDate","CreatedUser","Guid")
                                         values ({TenantId}, 1, {ModelId}, 1, 1, null, now(), 'ZzTestA', '{Guid.NewGuid()}'),
                                                ({TenantId}, 1, {ModelId}, 2, 2, 'no', now(), 'ZzTestB', '{Guid.NewGuid()}');
                                         """);

            var roleGuid = Guid.NewGuid();

            var roleId = await Database.ScalarAsync<int>($"""
                                                          insert into "RoleRegistry" ("Name","TenantRegistryId","Active","Deleted","Version","Guid","CreatedDate","CreatedUser")
                                                          values ('ZzTestUpgradeRole', {TenantId}, 1, 0, 1, '{roleGuid}', now(), 'ZzTest') returning "Id"
                                                          """);

            await Database.ExecuteAsync($"""
                                         insert into "RoleRegistryPermission" ("RoleRegistryId","PermissionSpecificationId","Active","Deleted","Version","Guid","CreatedDate","CreatedUser")
                                         values ({roleId}, 1, 1, 0, 1, '{Guid.NewGuid()}', now(), 'ZzTest'),
                                                ({roleId}, 2, 1, 0, 1, '{Guid.NewGuid()}', now(), 'ZzTest');
                                         """);

            var userId = await Database.ScalarAsync<int>($"""
                                                          insert into "UserRegistry" ("Name","Email","Password","PasswordLocked","Active","Deleted","Version","Guid","RoleRegistryGuid","CreatedDate","CreatedUser")
                                                          values ('{UserName}', 'zztest@example.invalid', '{PasswordHash}', 0, 1, 0, 1, '{Guid.NewGuid()}', '{roleGuid}', now(), 'ZzTest') returning "Id"
                                                          """);

            await Database.ExecuteAsync($"""
                                         insert into "UserInTenant" ("User","TenantRegistryId") values ('{UserName}', {TenantId});
                                         insert into "UserRegistryApiKey" ("Guid","UserRegistryId","Name","ApiKeyVersionId","ApiKey","ApiKeyDisplay","CreatedDate","CreatedUser","Deleted")
                                         values ('{Guid.NewGuid()}', {userId}, 'ZzTestKey', 1, '{ApiKeyHash}', 'ZzTest', now(), 'ZzTest', 0);
                                         """);
        }
    }
}