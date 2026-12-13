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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using LinqToDB;
using LinqToDB.Async;
using Npgsql;
using Xunit;

namespace Jube.Test.Infrastructure.ApplicationRole
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class RestrictedApplicationRoleTests(DatabaseFixture.DatabaseFixture fx)
    {
        private const string PermissionDenied = "42501";

        [FactIfRestrictedApplicationRole]
        public async Task TheApplicationConnectionRefusesAPhysicalDeleteOfProcessConfigurationAsync()
        {
            await using var dbContext = fx.GetApplicationDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var act = () => dbContext.ProcessOffer.Where(w => w.Id == -1).DeleteAsync();

            var thrown = (await act.Should().ThrowAsync<Exception>()).Which;

            Unwrap(thrown).SqlState.Should().Be(PermissionDenied);
        }

        [FactIfRestrictedApplicationRole]
        public async Task TheApplicationConnectionStillReadsAndUpdatesProcessConfigurationAsync()
        {
            await using var dbContext = fx.GetApplicationDbContext();

            var read = await dbContext.ProcessOffer.Where(w => w.Id == -1).ToListAsync();
            var updated = await dbContext.ProcessOffer.Where(w => w.Id == -1).Set(s => s.Deleted, (byte)0)
                .UpdateAsync();

            read.Should().BeEmpty();
            updated.Should().Be(0);
        }

        [FactIfRestrictedApplicationRole]
        public void TheFixtureSeparatesTheSeedingLoginFromTheApplicationLogin()
        {
            fx.RunsAsRestrictedApplicationRole.Should().BeTrue();
        }

        private static PostgresException Unwrap(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                if (current is PostgresException postgres)
                {
                    return postgres;
                }
            }

            throw new InvalidOperationException("The failure was not a Postgres error.");
        }
    }
}
