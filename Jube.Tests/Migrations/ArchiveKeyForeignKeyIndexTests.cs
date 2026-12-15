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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Infrastructure.Transient;
using Npgsql;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ArchiveKeyForeignKeyIndexTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task TheArchiveForeignKeyHasAPlainIndexLeadingWithTheGuidBecausePartialIndexesCannotAnswerItAsync()
        {
            await using var connection = new NpgsqlConnection(fx.ConnectionString);
            await TransientStep.OpenAsync(connection);

            await using var command = new NpgsqlCommand("""
                                                        select count(*)
                                                        from pg_index i
                                                        where i.indrelid = '"ArchiveKey"'::regclass
                                                          and i.indisvalid
                                                          and i.indpred is null
                                                          and (i.indkey::int2[])[0] = (select a.attnum from pg_attribute a
                                                                                       where a.attrelid = i.indrelid
                                                                                         and a.attname = 'EntityAnalysisModelInstanceEntryGuid')
                                                        """, connection);

            var usable = (long)(await command.ExecuteScalarAsync())!;

            usable.Should().BeGreaterThan(0);
        }
    }
}