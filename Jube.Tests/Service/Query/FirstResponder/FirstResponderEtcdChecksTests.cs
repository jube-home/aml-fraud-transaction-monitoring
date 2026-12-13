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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Service.Query.FirstResponder.Sources;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Xunit;

namespace Jube.Test.Service.Query.FirstResponder
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class FirstResponderEtcdChecksTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private static readonly DateTime start = new(2019, 6, 1, 12, 0, 0);
        private readonly string full = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";
        private readonly string healthy = $"{DatabaseFixture.Prefix}{Guid.NewGuid():N}";

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.EtcdMemberStatus.Where(w => w.Name == full || w.Name == healthy).DeleteAsync();
        }

        [Fact]
        public async Task TheNoSpaceAlarmAndTheDatabaseSizeAreReadForEachMemberAsync()
        {
            await InsertStatusAsync(full, 0, 2147483648, null);
            await InsertStatusAsync(full, 10, 2147483648, "NOSPACE");
            await InsertStatusAsync(healthy, 0, 20971520, null);

            await using var dbContext = fx.GetDbContext();

            var source = new AggregateCheckSource("Etcd", Dto.Options.FirstResponderFamily.EtcdAndPatroni, "etcd",
                false, [.. EtcdAndPatroniChecks.Create().Bindings.Where(w => w.Aggregate.Table == "EtcdMemberStatus")],
                false);

            var observations = await source.ObserveAsync(dbContext,
                new FirstResponderWindow(start.AddMinutes(-1), start.AddMinutes(1)));

            Value("EtcdAndPatroni.EtcdNoSpaceAlarm", full).Should().Be(1);
            Value("EtcdAndPatroni.EtcdNoSpaceAlarm", healthy).Should().Be(0);
            Value("EtcdAndPatroni.EtcdDatabaseBytes", full).Should().Be(2147483648);
            Value("EtcdAndPatroni.EtcdDatabaseBytes", healthy).Should().Be(20971520);

            return;

            double Value(string key, string subject)
            {
                return observations.Single(s => s.CheckKey == key && s.Subject == subject).Value;
            }
        }

        private async Task InsertStatusAsync(string name, int second, long size, string? alarms)
        {
            await using var dbContext = fx.GetDbContext();

            await dbContext.InsertAsync(new Data.Poco.EtcdMemberStatus
            {
                CreatedDate = start.AddSeconds(second), Name = name, DbSizeBytes = size, Alarms = alarms
            });
        }
    }
}