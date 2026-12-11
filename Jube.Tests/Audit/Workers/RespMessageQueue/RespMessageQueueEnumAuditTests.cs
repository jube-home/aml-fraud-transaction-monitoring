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
using System.Linq;
using FluentAssertions;
using Jube.Engine.Helpers.Models;
using Jube.RespMessageQueue.Models;
using Xunit;

namespace Jube.Test.Audit.Workers.RespMessageQueue
{
    [Trait("Category", "Unit")]
    public sealed class RespMessageQueueEnumAuditTests
    {
        [Theory]
        [InlineData(RespMessageQueueName.Archive, 1)]
        [InlineData(RespMessageQueueName.Case, 2)]
        [InlineData(RespMessageQueueName.ActivationWatcher, 3)]
        [InlineData(RespMessageQueueName.Notification, 4)]
        [InlineData(RespMessageQueueName.Webhook, 5)]
        [InlineData(RespMessageQueueName.Process, 6)]
        [InlineData(RespMessageQueueName.Tag, 7)]
        [InlineData(RespMessageQueueName.AsyncInvoke, 8)]
        [InlineData(RespMessageQueueName.Graph, 9)]
        [InlineData(RespMessageQueueName.HoldLeg, 10)]
        public void EveryQueueNameKeepsItsStoredIdentifier(RespMessageQueueName name, int id)
        {
            ((int)name).Should().Be(id);
        }

        [Fact]
        public void TheQueueNamesAreExactlyTheTenKnownMembers()
        {
            Enum.GetNames<RespMessageQueueName>().Should().BeEquivalentTo("Archive", "Case", "ActivationWatcher",
                "Notification", "Webhook", "Process", "Tag", "AsyncInvoke", "Graph", "HoldLeg");
        }

        [Theory]
        [InlineData(RespMessageQueueDeadLetterReason.IntegrityViolation, 1)]
        [InlineData(RespMessageQueueDeadLetterReason.DataRejected, 2)]
        [InlineData(RespMessageQueueDeadLetterReason.Undeserialisable, 3)]
        [InlineData(RespMessageQueueDeadLetterReason.SetAsideByOperator, 4)]
        [InlineData(RespMessageQueueDeadLetterReason.ModelRemoved, 5)]
        [InlineData(RespMessageQueueDeadLetterReason.ArchiveRowNotFound, 6)]
        [InlineData(RespMessageQueueDeadLetterReason.DestinationRejected, 7)]
        [InlineData(RespMessageQueueDeadLetterReason.ProcessingFailed, 8)]
        public void EveryDeadLetterReasonKeepsItsStoredIdentifier(RespMessageQueueDeadLetterReason reason, int id)
        {
            ((int)reason).Should().Be(id);
        }

        [Fact]
        public void TheDeadLetterReasonsAreExactlyTheEightKnownMembers()
        {
            Enum.GetValues<RespMessageQueueDeadLetterReason>().Select(r => r.ToString()).Should().BeEquivalentTo(
                "IntegrityViolation", "DataRejected", "Undeserialisable", "SetAsideByOperator", "ModelRemoved",
                "ArchiveRowNotFound", "DestinationRejected", "ProcessingFailed");
        }
    }
}
