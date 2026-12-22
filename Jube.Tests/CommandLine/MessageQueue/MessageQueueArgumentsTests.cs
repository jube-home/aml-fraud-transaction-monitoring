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

namespace Jube.Test.CommandLine.MessageQueue
{
    using System;
    using FluentAssertions;
    using Jube.CLI.MessageQueue;
    using Jube.CLI.MessageQueue.Exceptions;
    using Jube.Engine.Helpers.Models;
    using Jube.RespMessageQueue.Models;
    using Xunit;

    [Trait("Category", "Unit")]
    public sealed class MessageQueueArgumentsTests
    {
        private const string Model = "0b9a3c6e-8d0e-4f57-9a3f-1c1f2f3a4b5c";

        [Fact]
        public void AReplayIsReadWithItsDatesAsUtc()
        {
            var options = MessageQueueArguments.Parse([
                "message-queue-replay", "--tenant", "3", "--model", Model, "--queue", "archive", "--reason",
                "DataRejected", "--from", "2026-12-01T00:00:00Z", "--to", "2026-12-02T02:00:00+02:00"
            ]);

            options.SetAside.Should().BeFalse();
            options.TenantRegistryId.Should().Be(3);
            options.EntityAnalysisModelGuid.Should().Be(Guid.Parse(Model));
            options.Queue.Should().Be(RespMessageQueueName.Archive);
            options.Reason.Should().Be(RespMessageQueueDeadLetterReason.DataRejected);
            options.From.Should().Be(new DateTime(2026, 12, 1));
            options.To.Should().Be(new DateTime(2026, 12, 2));
        }

        [Fact]
        public void TheTagQueueTakesNoModel()
        {
            var options = MessageQueueArguments.Parse(
                ["message-queue-set-aside", "--tenant", "3", "--queue", "Tag", "--messages", "5"]);

            options.SetAside.Should().BeTrue();
            options.EntityAnalysisModelGuid.Should().BeNull();
            options.Messages.Should().Be(5);
        }

        [Theory]
        [InlineData("message-queue-replay --model " + Model + " --queue Archive --from 2026-01-01 --to 2026-01-02")]
        [InlineData("message-queue-replay --tenant 1 --queue Archive --from 2026-01-01 --to 2026-01-02")]
        [InlineData("message-queue-replay --tenant 1 --model " + Model + " --from 2026-01-01 --to 2026-01-02")]
        [InlineData("message-queue-replay --tenant 1 --model " + Model + " --queue Archive --from 2026-01-01")]
        [InlineData(
            "message-queue-replay --tenant 1 --model " + Model + " --queue 99 --from 2026-01-01 --to 2026-01-02")]
        [InlineData("message-queue-replay --tenant 1 --model " + Model +
                    " --queue Tag --from 2026-01-01 --to 2026-01-02")]
        [InlineData("message-queue-set-aside --tenant 1 --model " + Model + " --queue Archive --messages 0")]
        [InlineData("message-queue-set-aside --tenant 1 --model " + Model + " --queue Archive --messages")]
        public void AnIncompleteOrWrongCommandIsRefused(string command)
        {
            var parse = () => MessageQueueArguments.Parse(command.Split(' '));

            parse.Should().Throw<MessageQueueArgumentException>();
        }
    }
}