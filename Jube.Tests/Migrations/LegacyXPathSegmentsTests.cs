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
using Jube.Migrations.Branches.VueVapor.Helpers.ExtractionSources;
using Xunit;

namespace Jube.Test.Migrations
{
    [Trait("Category", "Unit")]
    public sealed class LegacyXPathSegmentsTests
    {
        [Theory]
        [InlineData("payload.AccountId", "payload|AccountId")]
        [InlineData("$.payload.AccountId", "payload|AccountId")]
        [InlineData("$AccountId", "AccountId")]
        [InlineData("  AccountId ", "AccountId")]
        [InlineData("payload['Account Id']", "payload|Account Id")]
        [InlineData("$['payload'][\"AccountId\"]", "payload|AccountId")]
        [InlineData("payload['It\\'s']", "payload|It's")]
        [InlineData("tag[?(@ == 'Fraud')]", "tag|Fraud")]
        [InlineData("svirfd.IP.routing.origins[0].asn", "svirfd|IP|routing|origins|[0]|asn")]
        public void EveryFormSplitsIntoItsSegments(string xPath, string expected)
        {
            string.Join('|', LegacyXPathSegments.Of(xPath)).Should().Be(expected);
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("$")]
        [InlineData("payload[")]
        [InlineData("payload[Name]")]
        [InlineData("payload['Name")]
        public void AMalformedPathHasNoSegments(string? xPath)
        {
            LegacyXPathSegments.Of(xPath).Should().BeEmpty();
        }
    }
}
