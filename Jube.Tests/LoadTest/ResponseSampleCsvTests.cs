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
using Jube.LoadTest;
using Jube.LoadTest.Models;
using Xunit;

namespace Jube.Test.LoadTest
{
    [Trait("Category", "Unit")]
    public sealed class ResponseSampleCsvTests
    {
        [Fact]
        public void TheFiveOriginalColumnsKeepTheirPlaceAndTheNewOnesFollow()
        {
            ResponseSampleCsv.Header.Split(',').Should().Equal("Timestamp", "TxnId", "AccountId", "ResponseMs",
                "ImplicitAsyncTimedOut", "Outcome", "StatusCode", "ScheduleLagMs", "Endpoint", "Phase");
        }

        [Fact]
        public void ARowHasAUtcTimestampAndOneFieldPerColumn()
        {
            var sample = new ResponseSample(new DateTime(2026, 12, 24, 10, 30, 0, DateTimeKind.Utc), 12, 34, 5.26,
                false, "timeout", 0, 1.04, "invoke", "steady");

            var row = ResponseSampleCsv.Format(sample);

            row.Should().Be("2026-12-24T10:30:00.0000000Z,12,34,5.3,False,timeout,0,1.0,invoke,steady");
            row.Split(',').Length.Should().Be(ResponseSampleCsv.Header.Split(',').Length);
        }

        [Fact]
        public void AFieldWithACommaIsQuotedSoTheColumnsDoNotShift()
        {
            var sample = new ResponseSample(DateTime.UtcNow, 1, 1, 1, false, "ok", 200, 0, "a,b", "");

            ResponseSampleCsv.Format(sample).Should().EndWith(",\"a,b\",");
        }
    }
}