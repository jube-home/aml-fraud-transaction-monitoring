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
using Jube.Data.Seeding;
using Xunit;

// ReSharper disable once CheckNamespace
namespace Jube.Test.DataSeeding
{
    [Trait("Category", "Unit")]
    public sealed class SeedGuidTests
    {
        [Fact]
        public void TheSameTableAndKeyAlwaysGiveTheSameGuid()
        {
            SeedGuid.For("Table", "key").Should().Be(SeedGuid.For("Table", "key"));
        }

        [Fact]
        public void ADifferentTableOrKeyGivesADifferentGuid()
        {
            var baseline = SeedGuid.For("Table", "key");

            SeedGuid.For("Other", "key").Should().NotBe(baseline);
            SeedGuid.For("Table", "other").Should().NotBe(baseline);
            SeedGuid.For("Tablekey", string.Empty).Should().NotBe(SeedGuid.For("Table", "key"));
        }

        [Fact]
        public void TheGuidIsTheMd5OfTheSeedPrefixedTableAndKey()
        {
            SeedGuid.For("Table", "key").Should().Be(Guid.ParseExact("94f5954fe79be353bb34fe7abf2e7128", "N"));
        }

        [Fact]
        public void EmptyAndUnicodeInputsStillGiveAStableNonEmptyGuid()
        {
            SeedGuid.For(string.Empty, string.Empty).Should().NotBe(Guid.Empty);
            SeedGuid.For("Tablé", "ключ").Should().Be(SeedGuid.For("Tablé", "ключ"));
        }
    }
}
