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

using System.Text;
using FluentAssertions;
using Jube.Migrations.Upgrade;
using Xunit;

namespace Jube.Test.Migrations.Upgrade
{
    [Trait("Category", "Unit")]
    public sealed class MigrationAdvisoryLockTests
    {
        [Fact]
        public void TheLockKeyIsFixedAndSpellsJubeMigr()
        {
            MigrationAdvisoryLock.Key.Should().Be(0x4A7562654D696772);
            MigrationAdvisoryLock.Key.Should().BePositive();

            var bytes = new byte[8];

            for (var i = 0; i < 8; i++)
            {
                bytes[i] = (byte)(MigrationAdvisoryLock.Key >> (8 * (7 - i)));
            }

            Encoding.ASCII.GetString(bytes).Should().Be("JubeMigr");
        }
    }
}
