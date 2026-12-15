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
using Jube.Service.EnvironmentSettingRefresh;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;
using Xunit;

namespace Jube.Test.App.Code
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class EnvironmentSettingCarryForwardTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string KeyA = "WaitFirstResponder";
        private const string KeyB = "WaitSanctionEntryImportJobs";
        private readonly string databaseB = "zz_hold_b_" + Guid.NewGuid().ToString("N");
        private readonly string instance = "ZzTestCarry" + Guid.NewGuid().ToString("N");
        private string connectionB = string.Empty;

        public async Task InitializeAsync()
        {
            var builder = new NpgsqlConnectionStringBuilder(fx.ConnectionString)
                { Database = "postgres", Pooling = false };

            await using (var admin = new NpgsqlConnection(builder.ConnectionString))
            {
                await TransientStep.OpenAsync(admin);
                await using var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseB}\"", admin);
                await create.ExecuteNonQueryAsync();
            }

            builder.Database = databaseB;
            connectionB = builder.ConnectionString;

            await using var connection = new NpgsqlConnection(connectionB);
            await TransientStep.OpenAsync(connection);

            await using var ddl = new NpgsqlCommand("""
                                                    CREATE TABLE "EnvironmentSetting" ("Id" serial PRIMARY KEY, "Guid" uuid NOT NULL, "Instance" varchar(255) NOT NULL,
                                                        "Key" varchar(100) NOT NULL, "Value" varchar(4000), "SourceId" smallint NOT NULL, "OverrideValue" varchar(4000),
                                                        "ReportedDate" timestamp NOT NULL, "Version" int NOT NULL DEFAULT 0, "CreatedDate" timestamp NOT NULL,
                                                        "CreatedUser" varchar(450) NOT NULL, "UpdatedDate" timestamp, "UpdatedUser" varchar(450));
                                                    CREATE UNIQUE INDEX "UX_B_Instance_Key" ON "EnvironmentSetting" ("Instance", "Key");
                                                    CREATE TABLE "EnvironmentSettingVersion" ("Id" serial PRIMARY KEY, "EnvironmentSettingId" int NOT NULL,
                                                        "Instance" varchar(255) NOT NULL, "Key" varchar(100) NOT NULL, "OverrideValue" varchar(4000),
                                                        "Version" int NOT NULL, "ActionId" smallint NOT NULL, "AllInstances" smallint NOT NULL DEFAULT 0,
                                                        "CreatedDate" timestamp NOT NULL, "CreatedUser" varchar(450) NOT NULL);
                                                    CREATE UNIQUE INDEX "UX_BV_Instance_Key_Version" ON "EnvironmentSettingVersion" ("Instance", "Key", "Version");
                                                    """, connection);
            await ddl.ExecuteNonQueryAsync();
        }

        public async Task DisposeAsync()
        {
            NpgsqlConnection.ClearAllPools();

            var builder = new NpgsqlConnectionStringBuilder(fx.ConnectionString)
                { Database = "postgres", Pooling = false };

            await using (var admin = new NpgsqlConnection(builder.ConnectionString))
            {
                await TransientStep.OpenAsync(admin);
                await using var drop =
                    new NpgsqlCommand($"DROP DATABASE IF EXISTS \"{databaseB}\" WITH (FORCE)", admin);
                await drop.ExecuteNonQueryAsync();
            }

            await using var dbContext = fx.GetDbContext();

            await dbContext.EnvironmentSettingVersion.Where(w => w.Instance == instance).DeleteAsync();
            await dbContext.EnvironmentSetting.Where(w => w.Instance == instance).DeleteAsync();
        }

        private DbContext ContextB()
        {
            return DataConnectionDbContext.GetResilientDbContextDataConnection(connectionB, TestLog.NoOp);
        }

        private static List<EnvironmentSetting> Reported()
        {
            return
            [
                new EnvironmentSetting { Key = KeyA, Value = "2000", SourceId = 1 },
                new EnvironmentSetting { Key = KeyB, Value = "2000", SourceId = 1 },
                new EnvironmentSetting { Key = "ConnectionString", Value = "x", SourceId = 2 }
            ];
        }

        [Fact]
        public async Task AnInstancePointedAtACopyCarriesItsWholeOverrideSetForwardAtTheVersionsFromTheOriginalAsync()
        {
            await using (var a = fx.GetDbContext())
            await using (var b = ContextB())
            {
                await new EnvironmentSettingRepository(b).UpsertReportAsync(instance, Reported(), []);

                var repositoryA = new EnvironmentSettingRepository(a);
                await repositoryA.UpsertReportAsync(instance, Reported(), []);
                await repositoryA.SetOverrideAsync(instance, KeyA, "7", false, null, "someone");
                await repositoryA.SetOverrideAsync(instance, KeyB, "8", false, null, "someone");
                await repositoryA.SetOverrideAsync(instance, KeyB, null, false, null, "someone");
                await repositoryA.SetOverrideAsync(instance, "ConnectionString", connectionB, false, null, "someone");
            }

            var environment = TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = fx.ConnectionString
            });

            var service = new DynamicEnvironmentRefreshService(environment, TestLog.NoOp, null!);

            await service.RefreshOnceAsync(instance);

            environment.AppSettings("ConnectionString").Should().Be(connectionB);
            environment.AppSettings(KeyA).Should().Be("7");
            environment.AppSettings(KeyB).Should().Be("2000");

            await using var verify = ContextB();

            var rows = await verify.EnvironmentSetting.Where(w => w.Instance == instance).ToListAsync();

            rows.Single(r => r.Key == KeyA).Should()
                .Match<EnvironmentSetting>(r => r.OverrideValue == "7" && r.Version == 1);
            rows.Single(r => r.Key == "ConnectionString").Should()
                .Match<EnvironmentSetting>(r => r.OverrideValue == connectionB && r.Version == 1);

            var cleared = rows.Single(r => r.Key == KeyB);
            cleared.OverrideValue.Should().BeNull();
            cleared.Version.Should().Be(2);

            var history = await verify.EnvironmentSettingVersion.Where(w => w.Instance == instance && w.Key == KeyB)
                .ToListAsync();

            history.Should().ContainSingle().Which.Should().Match<EnvironmentSettingVersion>(h =>
                h.Version == 2 && h.ActionId == 2 && h.OverrideValue == null && h.CreatedUser == "Administrator");
        }

        [Fact]
        public async Task ARowAtAnEqualOrHigherVersionIsNeverOverwrittenByTheCarriedSetAsync()
        {
            await using var b = ContextB();
            var repository = new EnvironmentSettingRepository(b);

            await repository.UpsertReportAsync(instance, Reported(), []);
            await repository.SetOverrideAsync(instance, KeyA, "x", false, null, "someone");
            await repository.SetOverrideAsync(instance, KeyA, "y", false, null, "someone");
            await repository.SetOverrideAsync(instance, KeyB, "z", false, null, "someone");

            await repository.UpsertReportAsync(instance, Reported(),
            [
                new EnvironmentSetting { Key = KeyA, OverrideValue = "old", Version = 1 },
                new EnvironmentSetting { Key = KeyB, OverrideValue = "other", Version = 1 }
            ]);

            var rows = await b.EnvironmentSetting.Where(w => w.Instance == instance).ToListAsync();

            rows.Single(r => r.Key == KeyA).Should()
                .Match<EnvironmentSetting>(r => r.OverrideValue == "y" && r.Version == 2);
            rows.Single(r => r.Key == KeyB).Should()
                .Match<EnvironmentSetting>(r => r.OverrideValue == "z" && r.Version == 1);
        }

        [Fact]
        public void NoKeyIsNamedInTheRefreshExceptTheConnectionAndTheIntervalItNeeds()
        {
            var root = Security.PenTest.PenTestPaths.RepositoryRoot;
            var allowed = new[] { "ConnectionString", "EnvironmentSettingRefreshSeconds" };

            foreach (var file in new[]
                     {
                         "Jube.Service/EnvironmentSettingRefresh/DynamicEnvironmentRefreshService.cs",
                         "Jube.Data/Repository/EnvironmentSettingRepository.cs"
                     })
            {
                var text = System.IO.File.ReadAllText(System.IO.Path.Combine(root, file));

                var named = Jube.DynamicEnvironment.DynamicEnvironment.RegisteredKeys
                    .Where(k => text.Contains($"\"{k}\"", StringComparison.Ordinal)).Except(allowed).ToList();

                named.Should().BeEmpty($"{file} must treat every key the same");
            }

            System.IO.File
                .ReadAllText(System.IO.Path.Combine(root, "Jube.Data/Repository/EnvironmentSettingRepository.cs"))
                .Should().NotContain("\"ConnectionString\"");
        }
    }
}