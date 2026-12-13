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
using Jube.Data.Repository;
using Jube.Data.Repository.Models;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Newtonsoft.Json;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessStepWorkerTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Topic = "jube.step.score";

        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            await using var dbContext = fx.GetDbContext();

            if (tenantIds.Count > 0)
            {
                await dbContext.ProcessStepLedger.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();

                var definitionIds = await dbContext.ProcessDefinition
                    .Where(w => tenantIds.Contains(w.TenantRegistryId)).Select(s => s.Id).ToListAsync();

                await dbContext.ProcessDefinitionVersion.Where(w => definitionIds.Contains(w.ProcessDefinitionId))
                    .DeleteAsync();

                await dbContext.ProcessDefinition.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            if (users.Count > 0)
            {
                await dbContext.UserInTenant.Where(w => users.Contains(w.User)).DeleteAsync();
                await dbContext.UserRegistry.Where(w => users.Contains(w.Name)).DeleteAsync();
            }

            if (roleIds.Count > 0)
            {
                await dbContext.RoleRegistryPermission.Where(w => roleIds.Contains(w.RoleRegistryId!.Value))
                    .DeleteAsync();

                await dbContext.RoleRegistry.Where(w => roleIds.Contains(w.Id)).DeleteAsync();
            }

            if (tenantIds.Count > 0)
            {
                await dbContext.TenantRegistry.Where(w => tenantIds.Contains(w.Id)).DeleteAsync();
            }
        }

        [Fact]
        public async Task OnlyApprovedTopicsAnExecutorHandlesAreFetchedAndOnlyForTheTenantsThatApprovedThemAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "a", [Topic, "jube.case.add-note"]);
            await SeedProcessAsync(other, "b", ["jube.step.other"]);
            await SeedProcessAsync(other, "draft", ["jube.step.draft"], false);
            var source = new FakeExternalTaskSource();

            await Worker(source, Executor((_, _) => Task.FromResult(StepOutcome.Completed()))).RunOnceAsync();

            var topics = source.Fetches.Should().ContainSingle().Which.Topics;
            var mapper = new ProcessTenantMapper();

            topics.Single(t => t.TopicName == Topic).TenantIds.Should().Equal(mapper.ToEngineTenantId(tenant));
            topics.Single(t => t.TopicName == "jube.step.other").TenantIds.Should()
                .Equal(mapper.ToEngineTenantId(other));
            topics.Select(t => t.TopicName).Should().NotContain(["jube.case.add-note", "jube.step.draft"],
                "no executor handles the first and the second was never approved");
            topics.Should().OnlyContain(t => t.Variables == null, "every variable is fetched when none are named");
        }

        [Fact]
        public async Task ACompletedStepRunsOnceRecordsItsOutcomeAndReturnsPrefixedVariablesAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource();
            var executor = Executor((context, _) => Task.FromResult(StepOutcome.Completed(
                new Dictionary<string, object?> { ["score"] = 7L, ["who"] = context.Identity.UserName })));

            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("t1", Topic, Engine(tenant), "Activity-1",
                FakeExternalTaskSource.Identities(null, runAs)));

            (await Worker(source, executor).RunOnceAsync()).Should().Be(1);

            executor.Runs.Should().Be(1);

            var completion = source.Completions.Should().ContainSingle().Which;

            completion.Variables!["Activity_1_score"].Raw.Should().Be("7");
            completion.Variables["Activity_1_who"].Raw.Should().Be(runAs);

            await using var dbContext = fx.GetDbContext();
            var row = await dbContext.ProcessStepLedger.SingleAsync(w => w.TenantRegistryId == tenant);

            row.StatusId.Should().Be((short)ProcessStepStatus.Completed);
            row.AcknowledgedDate.Should().NotBeNull();
            row.Attempts.Should().Be(1);
        }

        [Fact]
        public async Task ARedeliveredTaskReplaysTheStoredOutcomeAndNeverRepeatsTheSideEffectAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource { CompleteFailuresRemaining = 1 };
            var executor = Executor((_, _) => Task.FromResult(StepOutcome.Completed(
                new Dictionary<string, object?> { ["score"] = 1L })));
            var worker = Worker(source, executor);
            var task = FakeExternalTaskSource.NewTask("t1", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs));

            source.Pending.Enqueue(task);
            await worker.RunOnceAsync();

            source.Completions.Should().BeEmpty("the engine was down when the outcome was reported");

            await using var dbContext = fx.GetDbContext();

            (await dbContext.ProcessStepLedger.SingleAsync(w => w.TenantRegistryId == tenant))
                .AcknowledgedDate.Should().BeNull();

            source.Pending.Enqueue(task);
            await worker.RunOnceAsync();

            executor.Runs.Should().Be(1, "the lock expired and the engine redelivered, but the step had already run");
            source.Completions.Should().ContainSingle().Which.Variables!["A_score"].Raw.Should().Be("1");

            (await dbContext.ProcessStepLedger.SingleAsync(w => w.TenantRegistryId == tenant))
                .AcknowledgedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task AModelledErrorIsRaisedToTheDiagramAndReplayedOnRedeliveryAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource();
            var executor = Executor((_, _) => Task.FromResult(StepOutcome.BpmnError(ProcessErrorCodes.BudgetExhausted,
                "Out of budget.")));
            var worker = Worker(source, executor);
            var task = FakeExternalTaskSource.NewTask("t1", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs));

            source.Pending.Enqueue(task);
            await worker.RunOnceAsync();
            source.Pending.Enqueue(task);
            await worker.RunOnceAsync();

            executor.Runs.Should().Be(1);
            source.Errors.Should().HaveCount(2);
            source.Errors.Should().OnlyContain(e => e.Code == "budget_exhausted" && e.Message == "Out of budget.");
        }

        [Fact]
        public async Task AFailedStepIsRetriedByTheEngineWithADecrementedBudgetAndRunsAgainOnRedeliveryAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource();
            var attempts = 0;

            var executor = Executor((_, _) => ++attempts == 1
                ? throw new InvalidOperationException("secret detail that must not travel")
                : Task.FromResult(StepOutcome.Completed()));

            var worker = Worker(source, executor);
            var task = FakeExternalTaskSource.NewTask("t1", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs), 3);

            source.Pending.Enqueue(task);
            await worker.RunOnceAsync();

            var failure = source.Failures.Should().ContainSingle().Which;

            failure.Retries.Should().Be(2);
            failure.Message.Should().Be("The step failed.").And.NotContain("secret");

            source.Pending.Enqueue(task with { Retries = 2 });
            await worker.RunOnceAsync();

            executor.Runs.Should().Be(2, "a failed step has not happened, so it is run again");
            source.Completions.Should().ContainSingle();

            await using var dbContext = fx.GetDbContext();

            (await dbContext.ProcessStepLedger.SingleAsync(w => w.TenantRegistryId == tenant)).Attempts.Should().Be(2);
        }

        [Fact]
        public async Task ATaskFoundStillRunningHasAnUnknownOutcomeAndIsFailedForAPersonWithoutRunningItAgainAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource();
            var executor = Executor((_, _) => Task.FromResult(StepOutcome.Completed()));

            await using (var dbContext = fx.GetDbContext())
            {
                await new ProcessStepLedgerRepository(dbContext).TryBeginAsync(new ProcessStepLedger
                {
                    TenantRegistryId = tenant,
                    ExternalTaskId = "t1",
                    Topic = Topic,
                    ProcessInstanceId = "pi-t1",
                    DefinitionKey = "review"
                });
            }

            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("t1", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs), 3));

            await Worker(source, executor).RunOnceAsync();

            executor.Runs.Should().Be(0);
            source.Failures.Should().ContainSingle().Which.Retries.Should().Be(0, "an incident for a person to decide");

            await using var verify = fx.GetDbContext();
            var row = await verify.ProcessStepLedger.SingleAsync(w => w.TenantRegistryId == tenant);

            row.ErrorCode.Should().Be(ProcessErrorCodes.OutcomeUnknown);
            row.AcknowledgedDate.Should().NotBeNull();
        }

        [Fact]
        public async Task AStepRunsAsTheNamedIdentityAndIsRefusedWhenThatUserIsMissingOrInAnotherTenantAsync()
        {
            var tenant = await SeedTenantAsync();
            var other = await SeedTenantAsync();
            var stranger = await SeedUserAsync(other);
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource();
            var executor = Executor((_, _) => Task.FromResult(StepOutcome.Completed()), StepIdentityMode.Initiator);

            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("missing", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities("nobody-" + Guid.NewGuid().ToString("N")[..8], runAs)));
            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("foreign", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(stranger, runAs)));
            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("absent", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs)));

            await Worker(source, executor).RunOnceAsync();

            executor.Runs.Should().Be(0, "the initiator is who an agent step must act as, and none of them resolved");
            source.Errors.Should().HaveCount(3).And.OnlyContain(e => e.Code == ProcessErrorCodes.NotPermitted);
        }

        [Fact]
        public async Task ATaskFromAnUnrecognisedTenantOrWithNoExecutorFailsWithoutRetriesAsync()
        {
            var tenant = await SeedTenantAsync();
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource();
            var executor = Executor((_, _) => Task.FromResult(StepOutcome.Completed()));

            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("t1", Topic, "some-other-system", "A"));
            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("t2", "jube.notify.email", Engine(tenant), "A"));

            await Worker(source, executor).RunOnceAsync();

            executor.Runs.Should().Be(0);
            source.Failures.Should().HaveCount(2).And.OnlyContain(f => f.Retries == 0);
        }

        [Fact]
        public async Task NoMoreStepsRunAtOnceThanTheTenantCapAllowsAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var source = new FakeExternalTaskSource();
            var inFlight = 0;
            var peak = 0;

            var executor = Executor(async (_, _) =>
            {
                var now = Interlocked.Increment(ref inFlight);

                lock (source)
                {
                    peak = Math.Max(peak, now);
                }

                // ReSharper disable once MethodSupportsCancellation
                await Task.Delay(60);
                Interlocked.Decrement(ref inFlight);

                return StepOutcome.Completed();
            });

            for (var i = 0; i < 6; i++)
            {
                source.Pending.Enqueue(FakeExternalTaskSource.NewTask("t" + i, Topic, Engine(tenant), "A",
                    FakeExternalTaskSource.Identities(null, runAs)));
            }

            await Worker(source, executor, new ProcessWorkerOptions
            {
                BatchSize = 6,
                MaxConcurrency = 8,
                MaxConcurrencyPerTenant = 2
            }).RunOnceAsync();

            peak.Should().BeLessThanOrEqualTo(2);
            source.Completions.Should().HaveCount(6);
        }

        [Fact]
        public async Task AFailedLockExtensionIsTriedAgainSoALongStepKeepsItsLockAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var options = new ProcessWorkerOptions { LockDuration = TimeSpan.FromMilliseconds(400) };

            var source = new FakeExternalTaskSource { ExtendFailuresRemaining = 1 };
            var slow = Executor(async (_, _) =>
            {
                // ReSharper disable once MethodSupportsCancellation
                await Task.Delay(700);

                return StepOutcome.Completed();
            });

            source.Pending.Enqueue(FakeExternalTaskSource.NewTask("t1", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs)));
            await Worker(source, slow, options).RunOnceAsync();

            source.Extensions.Should().BeGreaterThan(1, "one failed extension must not end the extending for good");
            source.Completions.Should().ContainSingle();
        }

        [Fact]
        public async Task ALongStepKeepsItsLockAndALostLockStopsTheStepAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var options = new ProcessWorkerOptions { LockDuration = TimeSpan.FromMilliseconds(200) };

            var renewing = new FakeExternalTaskSource();
            var slow = Executor(async (_, _) =>
            {
                // ReSharper disable once MethodSupportsCancellation
                await Task.Delay(500);

                return StepOutcome.Completed();
            });

            renewing.Pending.Enqueue(FakeExternalTaskSource.NewTask("t1", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs)));
            await Worker(renewing, slow, options).RunOnceAsync();

            renewing.Extensions.Should().BeGreaterThan(0);
            renewing.Completions.Should().ContainSingle();

            var losing = new FakeExternalTaskSource { ExtendResult = ExternalTaskCompletion.LeaseLost };
            var cancelled = false;

            var watching = Executor(async (_, token) =>
            {
                try
                {
                    await Task.Delay(2000, token);
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;

                    throw;
                }

                return StepOutcome.Completed();
            });

            losing.Pending.Enqueue(FakeExternalTaskSource.NewTask("t2", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs), 3));
            await Worker(losing, watching, options).RunOnceAsync();

            cancelled.Should().BeTrue("another worker may now own the task, so this one must stop");
            losing.Failures.Should().ContainSingle().Which.Message.Should().Contain("lock");
        }

        [Fact]
        public async Task AStepStopsWhenTheEngineNoLongerHasTheTaskItWasRunningAsync()
        {
            var tenant = await SeedTenantAsync();
            var runAs = await SeedUserAsync(tenant);
            await SeedProcessAsync(tenant, "a", [Topic]);
            var options = new ProcessWorkerOptions { LockDuration = TimeSpan.FromMilliseconds(200) };

            var gone = new FakeExternalTaskSource { ExtendResult = ExternalTaskCompletion.AlreadyCompleted };
            var cancelled = false;

            var watching = Executor(async (_, token) =>
            {
                try
                {
                    await Task.Delay(2000, token);
                }
                catch (OperationCanceledException)
                {
                    cancelled = true;

                    throw;
                }

                return StepOutcome.Completed();
            });

            gone.Pending.Enqueue(FakeExternalTaskSource.NewTask("t3", Topic, Engine(tenant), "A",
                FakeExternalTaskSource.Identities(null, runAs), 3));
            await Worker(gone, watching, options).RunOnceAsync();

            cancelled.Should().BeTrue("the instance was cancelled, so the step must not run on to its end");
            gone.Completions.Should().BeEmpty();
        }

        private static string Engine(int tenant)
        {
            return new ProcessTenantMapper().ToEngineTenantId(tenant);
        }

        private static ScriptedStepExecutor Executor(
            Func<StepContext, CancellationToken, Task<StepOutcome>> body,
            StepIdentityMode mode = StepIdentityMode.RunAs)
        {
            return new ScriptedStepExecutor(body, mode);
        }

        private ProcessStepWorker Worker(
            FakeExternalTaskSource source, ScriptedStepExecutor executor, ProcessWorkerOptions? options = null)
        {
            var factory = fx.GetDbContext;

            return new ProcessStepWorker(factory, source, new ProcessTenantMapper(),
                new ProcessIdentityResolver(factory, TestLog.NoOp), [executor],
                options ?? new ProcessWorkerOptions(), TestLog.NoOp);
        }

        private async Task SeedProcessAsync(int tenant, string key, string[] topics, bool approved = true)
        {
            await using var dbContext = fx.GetDbContext();

            var definition = await new ProcessDefinitionRepository(dbContext, tenant, DatabaseFixture.Prefix)
                .InsertAsync(new ProcessDefinition
                {
                    DefinitionKey = key,
                    KindId = (byte)ProcessDefinitionKind.Bpmn,
                    Name = key
                });

            await new ProcessDefinitionVersionRepository(dbContext, DatabaseFixture.Prefix)
                .InsertAsync(new ProcessDefinitionVersion
                {
                    ProcessDefinitionId = definition.Id,
                    VersionNumber = 1,
                    StatusId = (byte)(approved
                        ? ProcessDefinitionVersionStatus.Approved
                        : ProcessDefinitionVersionStatus.Draft),
                    Content = "<x/>",
                    ContentHash = Guid.NewGuid().ToString("N"),
                    GuardVersion = 2,
                    TopicsJson = JsonConvert.SerializeObject(topics)
                });
        }

        private async Task<int> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ProcessWorker{Guid.NewGuid():N}"[..48],
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Landlord = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            tenantIds.Add(tenantId);

            return tenantId;
        }

        private async Task<string> SeedUserAsync(int tenantId)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid,
                Name = $"{DatabaseFixture.Prefix}WorkerRole{suffix}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantId,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            roleIds.Add(roleId);

            var userName = $"{DatabaseFixture.Prefix}WorkerUser{suffix}";
            users.Add(userName);

            await dbContext.InsertAsync(new UserRegistry
            {
                Guid = Guid.NewGuid(),
                RoleRegistryGuid = roleGuid,
                Name = userName,
                Email = $"{userName}@example.invalid",
                Password = "not-used-by-permission-checks",
                Active = 1,
                PasswordLocked = 0,
                Deleted = 0,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            await dbContext.InsertAsync(new UserInTenant { User = userName, TenantRegistryId = tenantId });

            return userName;
        }
    }
}