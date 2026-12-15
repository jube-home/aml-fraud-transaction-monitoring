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
using System.Reflection;
using System.Threading.Tasks;
using Jube.Data.Context;
using Jube.Data.Repository;
using Jube.Service.Reactivity;
using Jube.Service.Reactivity.Interfaces;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Data;
using log4net;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Jube.Test.Audit.Features.Support
{
    internal sealed class ModelServiceHarness(DatabaseFixture fx)
    {
        private static readonly IStringLocalizerFactory localizers =
            new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private readonly List<int> modelIds = [];
        private readonly HashSet<string> tables = [];
        private readonly HashSet<string> versioned = [];

        public async Task<ModelParent> CreateParentAsync(DbContext dbContext, string createdUser)
        {
            var saved = await new EntityAnalysisModelRepository(dbContext, createdUser).InsertAsync(
                new Data.Poco.EntityAnalysisModel
                {
                    Name = $"{DatabaseFixture.Prefix}Model{Guid.NewGuid():N}"[..40],
                    Guid = Guid.NewGuid(),
                    Active = 1,
                    Locked = 0,
                    Deleted = 0
                }).ConfigureAwait(false);

            modelIds.Add(saved.Id);

            return new ModelParent(saved.Id, saved.Guid);
        }

        public async Task<dynamic> BuildAsync(ModelServiceRow row, DbContext dbContext, string? userName,
            IServiceChangeBus? bus = null)
        {
            tables.Add(row.Table);

            if (row.Versioned)
            {
                versioned.Add(row.Table);
            }

            var create = row.ServiceType
                .GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(m => m.Name == "CreateAsync").OrderByDescending(m => m.GetParameters().Length).First();

            var arguments = create.GetParameters().Select(p => p.ParameterType switch
            {
                var t when t == typeof(DbContext) => (object?)dbContext,
                var t when t == typeof(string) => userName,
                var t when t == typeof(ILog) => TestLog.NoOp,
                var t when t == typeof(IStringLocalizerFactory) => localizers,
                var t when t == typeof(IServiceChangeBus) => bus ?? new NullServiceChangeBus(),
                var t when t == typeof(System.Threading.CancellationToken) => System.Threading.CancellationToken.None,
                _ => throw new InvalidOperationException($"Unexpected parameter {p.ParameterType} on {row.Label}")
            }).ToArray();

            return await (dynamic)create.Invoke(null, arguments)!;
        }

        public static async Task<dynamic> BuildHistoryAsync(ModelServiceRow row, DbContext dbContext, string? userName)
        {
            var type = row.ServiceType.Assembly.GetTypes().Single(t => t.Name == row.Table + "VersionHistoryService");
            var create = type.GetMethods(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Static)
                .Where(m => m.Name == "CreateAsync").OrderByDescending(m => m.GetParameters().Length).First();

            return await (dynamic)create.Invoke(null,
                [dbContext, userName, TestLog.NoOp, localizers, System.Threading.CancellationToken.None])!;
        }

        public static string UniqueName(string label)
        {
            return $"{DatabaseFixture.Prefix}{label}{Guid.NewGuid():N}{Guid.NewGuid():N}"[..40];
        }

        public static Task<int> VersionRowsAsync(DbContext dbContext, ModelServiceRow row, int id)
        {
            return dbContext.ExecuteAsync<int>(
                $"select count(*)::int from \"{row.Table}Version\" where \"{row.Table}Id\" = {id}");
        }

        public static Task<Guid> TableGuidAsync(DbContext dbContext, ModelServiceRow row, int id)
        {
            return dbContext.ExecuteAsync<Guid>($"select \"Guid\" from \"{row.Table}\" where \"Id\" = {id}");
        }

        public static Task<string> TableStringAsync(DbContext dbContext, ModelServiceRow row, int id, string column)
        {
            return dbContext.ExecuteAsync<string>(
                $"select \"{column}\"::text from \"{row.Table}\" where \"Id\" = {id}");
        }

        public static Task<int> ScalarAsync(DbContext dbContext, string sql)
        {
            return dbContext.ExecuteAsync<int>(sql);
        }

        public static Task<string> ScalarTextAsync(DbContext dbContext, string sql)
        {
            return dbContext.ExecuteAsync<string>(sql);
        }

        public async Task CleanupAsync()
        {
            if (modelIds.Count == 0)
            {
                return;
            }

            await using var dbContext = fx.GetDbContext();
            var ids = string.Join(",", modelIds);

            foreach (var table in tables)
            {
                var columns = dbContext.Query<string>(
                    $"select column_name from information_schema.columns where table_name = '{table}' " +
                    "and column_name in ('EntityAnalysisModelId', 'EntityAnalysisModelGuid')").ToList();

                var condition = columns.Contains("EntityAnalysisModelId")
                    ? $"\"EntityAnalysisModelId\" in ({ids})"
                    : $"\"EntityAnalysisModelGuid\" in (select \"Guid\" from \"EntityAnalysisModel\" where \"Id\" in ({ids}))";

                if (versioned.Contains(table))
                {
                    await dbContext.ExecuteAsync(
                        $"delete from \"{table}Version\" where \"{table}Id\" in (select \"Id\" from \"{table}\" where {condition})");
                }

                await dbContext.ExecuteAsync($"delete from \"{table}\" where {condition}");
            }

            await dbContext.GetTable<Data.Poco.EntityAnalysisModelVersion>()
                .Where(w => modelIds.Contains(w.EntityAnalysisModelId)).DeleteAsync();
            await dbContext.EntityAnalysisModel.Where(w => modelIds.Contains(w.Id)).DeleteAsync();
        }
    }
}