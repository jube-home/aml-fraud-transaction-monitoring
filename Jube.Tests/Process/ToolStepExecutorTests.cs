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

using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Agent.PageAgentToolBinder;
using Jube.Service.Process;
using Jube.Service.Process.Tools;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ToolStepExecutorTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        public override async Task DisposeAsync()
        {
            ProcessServiceRegistry.Clear();

            await base.DisposeAsync();
        }

        private ToolStepExecutor Executor(params IStepExecutor[] natives)
        {
            return new ToolStepExecutor(() => fx.GetDbContext(),
                new ServiceAgentServiceProvider(TestLog.NoOp,
                    new ResourceManagerStringLocalizerFactory(Options.Create(new LocalizationOptions()),
                        NullLoggerFactory.Instance),
                    new NullServiceChangeBus(), null, new Jube.DynamicEnvironment.DynamicEnvironment()),
                Environment.GetEnvironmentVariable("JubeTestConnectionString"), TestLog.NoOp, natives);
        }

        private async Task<int> TenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var id = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ToolStep{Guid.NewGuid():N}"[..40],
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(id);

            return id;
        }

        private static StepContext Context(string topic, int tenant, string user, Func<int, bool>? holds = null,
            IReadOnlyDictionary<string, ProcessVariable>? variables = null)
        {
            var task = new ExternalTask("t", topic, "w", "Act", "ai", "ex", "pi", "review", "bk",
                new ProcessTenantMapper().ToEngineTenantId(tenant), null, null,
                variables ?? new Dictionary<string, ProcessVariable>());

            return new StepContext(tenant, task, new ProcessIdentity(user, tenant, holds ?? (_ => true)), null, user);
        }

        [Fact]
        public void OnlyKnownToolTopicsAreHandledAndANativeKeepsItsIdentityMode()
        {
            var decision = new Stub("jube.decision.apply", StepIdentityMode.Initiator);
            var executor = Executor(decision);

            executor.Handles("jube.tool.ProcessHookList").Should().BeTrue();
            executor.Handles("jube.tool.NoSuchTool").Should().BeFalse();
            executor.Handles("jube.tool.UserRegistryDelete").Should().BeFalse();
            executor.Handles("jube.case.add-note").Should().BeFalse();
            executor.Handles("jube.tool.").Should().BeFalse();

            executor.IdentityMode.Should().Be(StepIdentityMode.RunAs);
            executor.IdentityModeFor("jube.tool.ProcessHookList").Should().Be(StepIdentityMode.RunAs);
            executor.IdentityModeFor("jube.tool.DecisionApply").Should().Be(StepIdentityMode.Initiator);
            executor.IdentityModeFor("jube.tool.NotifyEmail").Should().Be(StepIdentityMode.RunAs);
        }

        [Fact]
        public async Task AReadToolRunsAsTheRunAsUserAndItsResultReturnsAsJsonAsync()
        {
            var tenant = await TenantAsync();
            var (user, _) = await SeedUserAsync(tenant, null, 85);

            var outcome = await Executor().ExecuteAsync(Context("jube.tool.ProcessHookList", tenant, user),
                CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            outcome.Variables["ok"].Should().Be(true);
            outcome.Variables["result"].Should().BeAssignableTo<JArray>();
            ToolStepExecutor.DefaultResultVariable("Act").Should().Be("Act_result");
        }

        [Fact]
        public async Task ARunAsUserWhoLacksThePermissionIsRefusedBeforeTheToolRunsAsAnAgentWouldBeAsync()
        {
            var tenant = await TenantAsync();
            var (user, _) = await SeedUserAsync(tenant, null, 1);

            var byIdentity = await Executor().ExecuteAsync(
                Context("jube.tool.ProcessHookList", tenant, user, _ => false), CancellationToken.None);

            byIdentity.Kind.Should().Be(StepOutcomeKind.BpmnError);
            byIdentity.Code.Should().Be(ProcessErrorCodes.NotPermitted);

            var byService = await Executor().ExecuteAsync(Context("jube.tool.ProcessHookList", tenant, user),
                CancellationToken.None);

            byService.Code.Should().Be(ProcessErrorCodes.NotPermitted, "the service refuses even where the identity check is bypassed");
        }

        [Fact]
        public async Task AToolThatIsNotOnOfferIsAModelledRefusalNotACrashAsync()
        {
            var tenant = await TenantAsync();
            var (user, _) = await SeedUserAsync(tenant, null, 85);

            var outcome = await Executor().ExecuteAsync(Context("jube.tool.UserRegistryDelete", tenant, user),
                CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
        }

        [Fact]
        public async Task AValueOfTheWrongTypeIsAModelledRefusalThatDoesNotEchoTheValueAsync()
        {
            var tenant = await TenantAsync();
            var (user, _) = await SeedUserAsync(tenant, null, 85);

            var outcome = await Executor().ExecuteAsync(Context("jube.tool.CaseChecklistCheck", tenant, user, null,
                new Dictionary<string, ProcessVariable> { ["caseId"] = ProcessVariable.Text("not-a-number") }),
                CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.BpmnError);
            outcome.Code.Should().Be(ProcessErrorCodes.StepRefused);
            outcome.Message.Should().Contain("'caseId'").And.NotContain("not-a-number");
        }

        [Fact]
        public async Task ANotificationToolDelegatesToTheExistingExecutorUnderItsOwnTopicAsync()
        {
            var email = new Stub("jube.notify.email", StepIdentityMode.RunAs);
            var tenant = await TenantAsync();
            var (user, _) = await SeedUserAsync(tenant, null, 85);

            var outcome = await Executor(email).ExecuteAsync(Context("jube.tool.NotifyEmail", tenant, user, null,
                new Dictionary<string, ProcessVariable> { ["to"] = ProcessVariable.Text("a@example.invalid") }),
                CancellationToken.None);

            outcome.Kind.Should().Be(StepOutcomeKind.Completed);
            email.Seen.Should().ContainSingle().Which.Task.TopicName.Should().Be("jube.notify.email");
            email.Seen[0].Task.Variables.Should().ContainKey("to");
        }

        [Fact]
        public async Task AMessageToAnotherProcessNeedsTheStartPermissionAndNamesTheMessageAsync()
        {
            var engine = new RecordingProcessEngine();

            ProcessServiceRegistry.Register(engine, new ProcessTenantMapper(), new ProcessDefinitionGuard());

            var tenant = await TenantAsync();
            var (user, _) = await SeedUserAsync(tenant, null, 82);

            var variables = new Dictionary<string, ProcessVariable>
            {
                ["messageName"] = ProcessVariable.Text("information-received"),
                ["businessKey"] = ProcessVariable.Text("case-9")
            };

            var denied = await Executor().ExecuteAsync(
                Context("jube.tool.ProcessMessageCorrelate", tenant, user, _ => false, variables),
                CancellationToken.None);

            denied.Code.Should().Be(ProcessErrorCodes.NotPermitted);
            engine.Correlations.Should().BeEmpty();

            var sent = await Executor().ExecuteAsync(
                Context("jube.tool.ProcessMessageCorrelate", tenant, user, p => p == 82, variables),
                CancellationToken.None);

            sent.Kind.Should().Be(StepOutcomeKind.Completed);
            sent.Variables["received"].Should().Be(true);
            engine.Correlations.Should().ContainSingle().Which.Should().Be(("information-received", "case-9"));

            var nameless = await Executor().ExecuteAsync(
                Context("jube.tool.ProcessMessageCorrelate", tenant, user, p => p == 82), CancellationToken.None);

            nameless.Code.Should().Be(ProcessErrorCodes.StepRefused);
        }

        private sealed class Stub(string topic, StepIdentityMode mode) : IStepExecutor
        {
            public List<StepContext> Seen { get; } = [];

            public StepIdentityMode IdentityMode => mode;

            public bool Handles(string candidate)
            {
                return candidate == topic;
            }

            public Task<StepOutcome> ExecuteAsync(StepContext context, CancellationToken token)
            {
                Seen.Add(context);

                return Task.FromResult(StepOutcome.Completed(new Dictionary<string, object?> { ["sent"] = true }));
            }
        }
    }
}
