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
using Jube.Data.Observability.NpgsqlEventCounterBridge;
using Xunit;

namespace Jube.Test.Engine.Observability
{
    [Trait("Category", "Unit")]
    public sealed class NpgsqlEventCounterBridgeNameTests
    {
        private const string Pool =
            "Host=db.internal;Port=5432;Database=postgres;Search Path=jube,public;Username=postgres;Pooling=True;" +
            "Minimum Pool Size=0;Maximum Pool Size=100;Options=\"-c default_transaction_read_only=on -c statement_timeout=30000\"";

        [Theory]
        [InlineData("busy-connections", "jube.postgres.client.busy_connections")]
        [InlineData("idle-connections", "jube.postgres.client.idle_connections")]
        public void APoolGaugeNamedAfterItsConnectionStringIsRecordedWithoutIt(string gauge, string expected)
        {
            var name = NpgsqlEventCounterBridge.MetricNameFor(gauge + "-" + Pool);

            name.Should().Be(expected);
            name.Length.Should().BeLessThanOrEqualTo(255);
        }

        [Fact]
        public void ACounterWithoutAPoolKeepsItsName()
        {
            NpgsqlEventCounterBridge.MetricNameFor("bytes-read-per-second")
                .Should().Be("jube.postgres.client.bytes_read_per_second");
        }
    }
}
