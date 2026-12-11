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
using Jube.Data.Poco;
using Jube.Test.Audit.Platform.Support;
using MessagePack;
using Xunit;

namespace Jube.Test.Audit.Platform.Preservation
{
    [Trait("Category", "Unit")]
    public sealed class MasterModelPackageAuditTests
    {
        [Fact]
        public void AModelWrittenByMasterWithRetiredKeysReadsWithTheSurroundingPropertiesInPlace()
        {
            var slots = MasterShapedMessagePack.Defaults<EntityAnalysisModel>();
            slots[1] = "ZzTestMasterModel";
            slots[29] = (byte)1;
            slots[30] = (byte)1;
            slots[54] = new object?[] { new object?[] { 1, "suppression" } };
            slots[55] = new object?[] { new object?[] { 1, "rule suppression" } };
            slots[56] = 4242;

            var bytes = MasterShapedMessagePack.Array(slots);

            var read = MessagePackSerializer.Deserialize<EntityAnalysisModel>(bytes,
                MasterShapedMessagePack.ReadOptions);

            read.Name.Should().Be("ZzTestMasterModel");
            read.EnableCache.Should().Be(1);
            read.ImportId.Should().Be(4242);
        }
    }
}
