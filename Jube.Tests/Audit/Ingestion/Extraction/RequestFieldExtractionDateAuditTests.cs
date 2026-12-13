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
using Jube.Engine.EntityAnalysisModelInvoke.Extraction;
using Xunit;

namespace Jube.Test.Audit.Ingestion.Extraction
{
    [Trait("Category", "Unit")]
    public sealed class RequestFieldExtractionDateAuditTests
    {
        private static readonly DateTime utcNow = new(2030, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        [Theory]
        [InlineData("2024-06-15T12:00:00Z", "2024-06-15T12:00:00.0000000Z")]
        [InlineData("2024-06-15T12:00:00+02:00", "2024-06-15T10:00:00.0000000Z")]
        [InlineData("2024-06-15T12:00:00-05:30", "2024-06-15T17:30:00.0000000Z")]
        [InlineData("2024-06-15T12:00:00", "2024-06-15T12:00:00.0000000Z")]
        [InlineData("2024-06-15", "2024-06-15T00:00:00.0000000Z")]
        [InlineData("2024-06-15 12:00:00", "2024-06-15T12:00:00.0000000Z")]
        [InlineData("2024-06-15T12:00:00.1234567Z", "2024-06-15T12:00:00.1234567Z")]
        [InlineData("06/15/2024 12:00:00", "2024-06-15T12:00:00.0000000Z")]
        public void ADateIsReadInInvariantCultureAndReturnedAsUtcTakingAnOffsetlessValueAsUniversal(string value,
            string expected)
        {
            var parsed = RequestFieldExtraction.ParseDate(value, false, utcNow);

            parsed.Kind.Should().Be(DateTimeKind.Utc);
            parsed.ToString("O").Should().Be(expected);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("   ")]
        [InlineData("not a date")]
        [InlineData("2024-13-45")]
        [InlineData("1718452800")]
        [InlineData("15/06/2024")]
        public void AnUnreadableDateNeverThrowsAndFallsBackToTheClock(string value)
        {
            RequestFieldExtraction.ParseDate(value, false, utcNow).Should().Be(utcNow);
        }

        [Fact]
        public void AssumeLocalTreatsAnOffsetlessValueAsTheHostZoneAndLeavesAnExplicitOffsetAlone()
        {
            var hostZone = TimeZoneInfo.CreateCustomTimeZone("Host", TimeSpan.FromHours(1), "Host", "Host");

            RequestFieldExtraction.ParseDate("2024-06-15T12:00:00", true, utcNow, hostZone).Should()
                .Be(new DateTime(2024, 6, 15, 11, 0, 0, DateTimeKind.Utc));
            RequestFieldExtraction.ParseDate("2024-06-15T12:00:00Z", true, utcNow, hostZone).Should()
                .Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            RequestFieldExtraction.ParseDate("2024-06-15T12:00:00+02:00", true, utcNow, hostZone).Should()
                .Be(new DateTime(2024, 6, 15, 10, 0, 0, DateTimeKind.Utc));
            RequestFieldExtraction.ParseDate("2024-06-15T12:00:00", false, utcNow, hostZone).Should()
                .Be(new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Utc));
            RequestFieldExtraction.ParseDate("not a date", true, utcNow, hostZone).Should().Be(utcNow);
        }

        [Fact]
        public void AssumeLocalReadsTheZoneOfTheHostAsItWasBeforeTheProcessWasPinnedToUtc()
        {
            var expected = new DateTime(2024, 6, 15, 12, 0, 0, DateTimeKind.Unspecified);

            RequestFieldExtraction.ParseDate("2024-06-15T12:00:00", true, utcNow).Should()
                .Be(DateTime.SpecifyKind(
                    expected - Data.Context.UtcTimestampStorage.HostTimeZone.GetUtcOffset(expected),
                    DateTimeKind.Utc));
        }

        [Theory]
        [InlineData("7", true, "7", "2030-01-03T00:00:00.0000000Z")]
        [InlineData("abc", true, "abc", "2030-01-10T00:00:00.0000000Z")]
        [InlineData("2024-06-15T12:00:00Z", false, "7", "2024-06-15T12:00:00.0000000Z")]
        [InlineData("0", true, "0", "2030-01-10T00:00:00.0000000Z")]
        [InlineData("x", true, "-3", "2030-01-13T00:00:00.0000000Z")]
        public void ADefaultFallbackIsANumberOfDaysBackFromNowAndAPresentValueIgnoresTheDefault(string value,
            bool defaultFallback, string defaultValue, string expected)
        {
            var now = new DateTime(2030, 1, 10, 0, 0, 0, DateTimeKind.Utc);

            RequestFieldExtraction.ConvertDate(value, defaultFallback, defaultValue, false, now).ToString("O")
                .Should().Be(expected);
        }
    }
}