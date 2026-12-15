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
using Jube.Test.Infrastructure.ModelScaffolding;
using Jube.Test.Infrastructure.Transient;
using Npgsql;

namespace Jube.Test.Engine.Archiving
{
    public static class ArchiveQueueProbe
    {
        public static async Task<List<Guid>> InvokeAsync(ModelScaffoldFixture fixture, ModelScaffold scaffold,
            int count)
        {
            var guids = new List<Guid>();

            for (var i = 0; i < count; i++)
            {
                var token = Guid.NewGuid().ToString("N");
                var payload = Payloads.Example()
                    .With("TxnId", token)
                    .With("AccountId", $"account-{token}")
                    .With("CurrencyAmount", "100.5");

                var response = await fixture.Api.InvokeAsync(scaffold, payload);
                response.Status.Should().Be(200, response.Body);

                guids.Add(Guid.Parse(response.String("entityAnalysisModelInstanceEntryGuid")
                                     ?? response.String("EntityAnalysisModelInstanceEntryGuid")!));
            }

            return guids;
        }

        public static Task<long> ArchivedAsync(IEnumerable<Guid> guids)
        {
            return ScalarAsync(
                "SELECT count(*) FROM \"Archive\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)",
                guids.ToArray());
        }

        public static Task<long> CasesAsync(IEnumerable<Guid> guids)
        {
            return ScalarAsync(
                "SELECT count(*) FROM \"Case\" WHERE \"EntityAnalysisModelInstanceEntryGuid\" = ANY(@value)",
                guids.ToArray());
        }

        public static Task<long> DeadLettersAsync(Guid? modelGuid)
        {
            return ScalarAsync(
                "SELECT count(*) FROM \"RespMessageQueueDeadLetter\" WHERE \"EntityAnalysisModelGuid\" = @value",
                modelGuid.GetValueOrDefault());
        }

        public static async Task<long> ScalarAsync(string sql, object value)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);
            command.Parameters.AddWithValue("value", value);

            return Convert.ToInt64(await command.ExecuteScalarAsync());
        }

        public static async Task ExecuteAsync(string sql)
        {
            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await TransientStep.OpenAsync(connection);
            await using var command = new NpgsqlCommand(sql, connection);
            await command.ExecuteNonQueryAsync();
        }

        public static Task EventuallyAsync(Func<Task<bool>> condition, string because)
        {
            return TransientStep.UntilAsync(condition, because, TimeSpan.FromSeconds(120),
                TimeSpan.FromMilliseconds(200));
        }
    }
}