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
using Jube.Data.Security;
using Xunit;

namespace Jube.Test.Audit.Platform.Security
{
    [Trait("Category", "Unit")]
    public sealed class TokenValidityAuditTests
    {
        private const long CutOff = 1_700_000_000_000;

        [Theory]
        [InlineData("1700000000000", false)]
        [InlineData("1699999999999", true)]
        [InlineData("1700000000001", false)]
        public void ATokenIssuedStrictlyBeforeTheCutOffIsRevokedAndEqualIsNot(string issuedMilliseconds,
            bool expected)
        {
            TokenValidity.IsRevoked((CutOff, false), issuedMilliseconds, null).Should().Be(expected);
        }

        [Fact]
        public void WithNoCutOffAnUnblockedUserIsNeverRevokedWhateverTheClaim()
        {
            TokenValidity.IsRevoked((null, false), "1", null).Should().BeFalse();
            TokenValidity.IsRevoked((null, false), "abc", null).Should().BeFalse();
        }

        [Fact]
        public void ABlockedUserIsRevokedEvenWithNoCutOff()
        {
            TokenValidity.IsRevoked((null, true), "1700000000001", null).Should().BeTrue();
        }

        [Fact]
        public void AnUnparsableClaimFallsBackToTheIssuedAtTime()
        {
            var before = new DateTime(2023, 11, 14, 22, 13, 19, DateTimeKind.Utc);
            var after = new DateTime(2023, 11, 14, 22, 13, 21, DateTimeKind.Utc);

            TokenValidity.IsRevoked((CutOff, false), "abc", before).Should().BeTrue();
            TokenValidity.IsRevoked((CutOff, false), "abc", after).Should().BeFalse();
        }

        [Fact]
        public void AnUnparsableClaimWithNoIssuedAtTimeCountsAsIssuedAtTheEpochAndIsRevoked()
        {
            TokenValidity.IsRevoked((CutOff, false), "abc", null).Should().BeTrue();
        }
    }
}
