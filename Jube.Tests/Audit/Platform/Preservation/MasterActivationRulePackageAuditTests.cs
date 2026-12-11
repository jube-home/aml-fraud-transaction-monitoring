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
    public sealed class MasterActivationRulePackageAuditTests
    {
        private static EntityAnalysisModelActivationRule Read(double elevation)
        {
            var slots = MasterShapedMessagePack.Defaults<EntityAnalysisModelActivationRule>();
            slots[6] = elevation;

            var bytes = MasterShapedMessagePack.Array(slots);

            return MessagePackSerializer.Deserialize<EntityAnalysisModelActivationRule>(bytes,
                MasterShapedMessagePack.ReadOptions);
        }

        [Theory]
        [InlineData(2.0)]
        [InlineData(2.5)]
        public void AnActivationRuleWrittenByMasterWithAFloatingPointElevationIsRefusedWholeAndNeverPartlyRead(
            double elevation)
        {
            var act = () => Read(elevation);

            act.Should().Throw<MessagePackSerializationException>();
        }

        [Fact]
        public void AnActivationRuleWrittenWithAnIntegerElevationReadsBack()
        {
            var slots = MasterShapedMessagePack.Defaults<EntityAnalysisModelActivationRule>();
            slots[6] = 2;

            var rule = MessagePackSerializer.Deserialize<EntityAnalysisModelActivationRule>(
                MasterShapedMessagePack.Array(slots), MasterShapedMessagePack.ReadOptions);

            rule.ResponseElevation.Should().Be(2);
        }
    }
}
