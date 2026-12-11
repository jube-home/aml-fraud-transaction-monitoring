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

using FluentAssertions;
using Jube.ResilientNpgsqlConnection;
using Npgsql;
using Xunit;

namespace Jube.Test.ResilientNpgsql
{
    [Trait("Category", "Unit")]
    public sealed class ShortTimeoutConnectionStringTests
    {
        [Fact]
        public void TheInvokeReadHasShortTimeouts()
        {
            var builder = new NpgsqlConnectionStringBuilder(ShortTimeoutConnectionString.From(
                "Host=localhost;Database=postgres;Username=postgres;Password=unused;Timeout=15;Command Timeout=300"));

            builder.Timeout.Should().Be(ShortTimeoutConnectionString.Seconds);
            builder.CommandTimeout.Should().Be(ShortTimeoutConnectionString.Seconds);
            builder.Host.Should().Be("localhost");
        }
    }
}
