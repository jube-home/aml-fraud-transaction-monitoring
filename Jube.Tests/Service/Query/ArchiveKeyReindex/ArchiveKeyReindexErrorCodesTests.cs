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
using FluentAssertions;
using Jube.Service.Query.ArchiveKeyReindex;
using Npgsql;
using Xunit;

namespace Jube.Test.Service.Query.ArchiveKeyReindex
{
    [Trait("Category", "Unit")]
    public sealed class ArchiveKeyReindexErrorCodesTests
    {
        [Fact]
        public void APostgresFailureIsReducedToItsSqlStateAndNeverItsText()
        {
            var failure = new PostgresException("duplicate key value violates unique constraint secret_table", "ERROR",
                "ERROR", ArchiveKeyReindexErrorCodes.UniqueViolation);

            var code = ArchiveKeyReindexErrorCodes.Of(new InvalidOperationException("outer", failure));

            code.Should().Be("23505");
            code.Should().NotContain("secret_table");
        }

        [Fact]
        public void ATimeoutAnywhereInTheChainIsReportedAsAQueryTimeout()
        {
            ArchiveKeyReindexErrorCodes.Of(new InvalidOperationException("outer", new TimeoutException()))
                .Should().Be(ArchiveKeyReindexErrorCodes.Timeout);
        }

        [Fact]
        public void AnythingElseIsReportedAsUnknown()
        {
            ArchiveKeyReindexErrorCodes.Of(new ArgumentException("with text")).Should()
                .Be(ArchiveKeyReindexErrorCodes.Unknown);
        }
    }
}