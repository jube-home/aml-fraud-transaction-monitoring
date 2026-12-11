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
using System.Collections.Generic;
using System.Text;
using FluentAssertions;
using Jube.Engine.InboundQueue;
using Jube.Test.InboundQueue;
using Xunit;

namespace Jube.Test.Audit.Ingestion.InboundQueue
{
    [Trait("Category", "Unit")]
    public sealed class AmqpInboundConsumerParseModelAuditTests
    {
        private static readonly Guid model = Guid.Parse("81abd51c-0013-41c1-a4c7-4a6270eb5aa4");

        [Fact]
        public void TheModelHeaderIsReadFromUtf8BytesAsMasterDidAndFromAStringAsWell()
        {
            var fromBytes = FakeBasicProperties.Create(new Dictionary<string, object>
            {
                ["EntityAnalysisModelGuid"] = Encoding.UTF8.GetBytes(model.ToString())
            });
            var fromString = FakeBasicProperties.Create(new Dictionary<string, object>
            {
                ["EntityAnalysisModelGuid"] = model.ToString()
            });

            AmqpInboundConsumer.ParseModel(fromBytes).Should().Be(model);
            AmqpInboundConsumer.ParseModel(fromString).Should().Be(model);
        }

        [Fact]
        public void AnythingElseGivesNoModelAndNeverThrows()
        {
            var notAGuid = FakeBasicProperties.Create(new Dictionary<string, object>
            {
                ["EntityAnalysisModelGuid"] = "not-a-guid"u8.ToArray()
            });
            var integer = FakeBasicProperties.Create(new Dictionary<string, object>
            {
                ["EntityAnalysisModelGuid"] = 5
            });
            var empty = FakeBasicProperties.Create(new Dictionary<string, object>());
            var wrongCase = FakeBasicProperties.Create(new Dictionary<string, object>
            {
                ["entityanalysismodelguid"] = model.ToString()
            });
            var noHeaders = FakeBasicProperties.Create(null!);

            AmqpInboundConsumer.ParseModel(notAGuid).Should().BeNull();
            AmqpInboundConsumer.ParseModel(integer).Should().BeNull();
            AmqpInboundConsumer.ParseModel(empty).Should().BeNull();
            AmqpInboundConsumer.ParseModel(wrongCase).Should().BeNull();
            AmqpInboundConsumer.ParseModel(noHeaders).Should().BeNull();
            AmqpInboundConsumer.ParseModel(null).Should().BeNull();
        }
    }
}
