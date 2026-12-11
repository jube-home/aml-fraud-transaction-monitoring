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
using Jube.Dto.Options;
using Xunit;

namespace Jube.Test.Audit.Workers.Archiver
{
    [Trait("Category", "Unit")]
    public sealed class ArchiverStageAuditTests
    {
        [Theory]
        [InlineData("BuildArchiveJson", 1)]
        [InlineData("CaseCreationDispatch", 2)]
        [InlineData("RdbmsArchiveWrite", 3)]
        [InlineData("BulkCopyArchiveBuffer", 4)]
        public void AStageNameParsesToTheNumberStoredWithItsCounters(string name, int expected)
        {
            ((int)Enum.Parse<ArchiverStage>(name)).Should().Be(expected);
        }

        [Fact]
        public void ThereAreExactlyFourStages()
        {
            Enum.GetValues<ArchiverStage>().Should().HaveCount(4);
        }
    }
}
