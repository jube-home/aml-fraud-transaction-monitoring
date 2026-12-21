/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Unit")]
    public sealed class NotifyStepExecutorTests
    {
        [Theory]
        [InlineData("jube.notify.email", true)]
        [InlineData("jube.notify.sms", true)]
        [InlineData("jube.notify.http", true)]
        [InlineData("jube.notify.fax", false)]
        [InlineData("jube.case.add-note", false)]
        public void OnlyTheThreeChannelsAreHandled(string topic, bool handled)
        {
            Executor().Handles(topic).Should().Be(handled);
            Executor().IdentityMode.Should().Be(StepIdentityMode.RunAs);
        }

        [Theory]
        [InlineData("jube.notify.email", "not an address", "hello")]
        [InlineData("jube.notify.email", "a@example.com, nonsense", "hello")]
        [InlineData("jube.notify.email", "a@example.com", "")]
        [InlineData("jube.notify.email", null, "hello")]
        [InlineData("jube.notify.sms", "call me", "hello")]
        [InlineData("jube.notify.sms", "+441234567890", "")]
        public async Task AnInvalidDestinationOrAnEmptyMessageIsRefusedBeforeAnythingIsSentAsync(
            string topic, string? to, string body)
        {
            var variables = new Dictionary<string, ProcessVariable> { ["body"] = ProcessVariable.Text(body) };

            if (to is not null)
            {
                variables["to"] = ProcessVariable.Text(to);
            }

            var outcome = await Executor().ExecuteAsync(Context(topic, variables), CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
        }

        [Theory]
        [InlineData(null, "post")]
        [InlineData("https://example.com/hook", "put")]
        public async Task AnHttpStepNeedsAUrlAndAGetOrPostMethodAsync(string? url, string method)
        {
            var variables = new Dictionary<string, ProcessVariable> { ["method"] = ProcessVariable.Text(method) };

            if (url is not null)
            {
                variables["url"] = ProcessVariable.Text(url);
            }

            var outcome = await Executor().ExecuteAsync(Context("jube.notify.http", variables), CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
        }

        [Fact]
        public async Task AnOverlongBodyIsRefusedAsync()
        {
            var outcome = await Executor().ExecuteAsync(Context("jube.notify.email",
                new Dictionary<string, ProcessVariable>
                {
                    ["to"] = ProcessVariable.Text("a@example.com"),
                    ["body"] = ProcessVariable.Json("\"" +
                                                    new string('x', NotifyStepExecutor.MaximumBodyCharacters + 1) +
                                                    "\"")
                }), CancellationToken.None);

            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
        }

        [Theory]
        [InlineData("http://127.0.0.1:9/hook")]
        [InlineData("http://169.254.169.254/latest/meta-data/")]
        [InlineData("http://localhost/hook")]
        public async Task ACallToALoopbackOrMetadataAddressIsBlockedByTheOutboundPolicyAsync(string url)
        {
            var outcome = await Executor().ExecuteAsync(Context("jube.notify.http",
                new Dictionary<string, ProcessVariable>
                {
                    ["url"] = ProcessVariable.Text(url),
                    ["method"] = ProcessVariable.Text("get")
                }), CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.GuardBlocked,
                "the same guarded endpoint the case dispatch uses refuses private destinations");
        }

        private static NotifyStepExecutor Executor()
        {
            return new NotifyStepExecutor(TestDynamicEnvironment.Create(), TestLog.NoOp);
        }

        private static StepContext Context(string topic, IReadOnlyDictionary<string, ProcessVariable> variables)
        {
            var task = new ExternalTask("t", topic, "w", "A", "ai", "ex", "pi", "review", "bk", "jube-1", null, null,
                variables);

            return new StepContext(1, task, new ProcessIdentity("svc", 1, _ => true), "someone", "svc");
        }
    }
}