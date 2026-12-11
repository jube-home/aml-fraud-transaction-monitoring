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

using Jube.Engine.Helpers;
using FluentAssertions;
using Xunit;

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class NotificationDestinationValidityAuditTests
    {
        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData(" ", false)]
        [InlineData("a@b.co", true)]
        [InlineData("a@b.co,c@d.co", true)]
        [InlineData("not an address", false)]
        [InlineData("a@", false)]
        public void AnEmailDestinationIsValidOnlyWhenItParsesAsOneOrMoreAddresses(string destination, bool expected)
        {
            NotificationDestinationValidity.IsEmailAddress(destination).Should().Be(expected);
        }

        [Theory]
        [InlineData(null, false)]
        [InlineData("", false)]
        [InlineData("+44 (0)20-7946.0958", true)]
        [InlineData("+", false)]
        [InlineData("12a", false)]
        [InlineData("١٢٣", false)]
        public void APhoneDestinationNeedsAsciiDigitsAndOnlyPhonePunctuation(string destination, bool expected)
        {
            NotificationDestinationValidity.IsPhoneNumber(destination).Should().Be(expected);
        }
    }
}
