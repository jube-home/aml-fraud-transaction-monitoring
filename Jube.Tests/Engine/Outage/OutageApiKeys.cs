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

using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.ApiTokensCache;
using Jube.Test.Infrastructure.ModelScaffolding;
using Npgsql;

namespace Jube.Test.Engine.Outage
{
    public static class OutageApiKeys
    {
        public static async Task<string> IssueAsync(ModelScaffold scaffold)
        {
            var generated = ApiKeyHelper.Generate(scaffold.UserName, OutageInvokeScaffoldFixture.ApiHmacKey);

            await using var connection = new NpgsqlConnection(ModelScaffold.ConnectionString);
            await connection.OpenAsync();
            await using var command = new NpgsqlCommand(
                "UPDATE \"UserRegistryApiKey\" SET \"ApiKey\" = @hash, \"ApiKeyDisplay\" = @display " +
                "WHERE \"UserRegistryId\" = @user", connection);
            command.Parameters.AddWithValue("hash", generated.ApiKeyHash);
            command.Parameters.AddWithValue("display", generated.ApiKeyDisplay);
            command.Parameters.AddWithValue("user", scaffold.UserRegistryId);
            (await command.ExecuteNonQueryAsync()).Should().Be(1);

            return generated.ApiKey;
        }
    }
}