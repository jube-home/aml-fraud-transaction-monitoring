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
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Context;
using Jube.Process;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Process.Library;
using Jube.Service.Process.Tools;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Jube.Test.Process;
using LinqToDB;
using LinqToDB.Data;
using Xunit;

namespace Jube.Test.Migrations
{
    [Collection("Database")]
    [Trait("Category", "Service")]
    public sealed class ProcessScenarioSeedTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const string Workflow = "Detailed Account Financial Transactions Cases";

        private DbContext? context;

        private DbContext Db => context!;

        public Task InitializeAsync()
        {
            context = fx.GetDbContext();

            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            if (context != null)
            {
                await context.DisposeAsync();
            }
        }

        private async Task<int?> PrepareAsync()
        {
            var tenant = await Db.ExecuteAsync<int?>("""
                                                     select m."TenantRegistryId" from "EntityAnalysisModel" m
                                                     where m."Guid" = '90c425fd-101a-420b-91d1-cb7a24a969cc'::uuid and coalesce(m."Deleted", 0) = 0
                                                     """);

            if (tenant is null)
            {
                return null;
            }

            await new ProcessLibraryInstaller(Db, new ProcessDefinitionGuard(tools: ProcessToolRegistry.Default),
                    TestLog.NoOp)
                .InstallTenantAsync(tenant.Value);

            await new ProcessDemonstrationSeeder(Db).SeedAsync();

            return tenant;
        }

        private Task<int> CountAsync(string sql, params DataParameter[] parameters)
        {
            return Db.ExecuteAsync<int>(sql, parameters);
        }

        [Fact]
        public async Task ADemonstrationInstanceTheEngineRefusedToStartIsStartedOnTheNextPassAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            await Db.ExecuteAsync("""
                                  delete from "ProcessInstance" where "BusinessKey" in
                                      (select c."Id"::text from "Case" c where c."CaseKeyValue" in ('PRC-CLOSE-3', 'PRC-CLOSE-4'))
                                    and "DefinitionKey" in ('request-information', 'escalate-on-breach')
                                  """);

            var down = new RecordingProcessEngine { StartFailure = new ProcessEngineUnavailableException("down") };

            var refused = async () => await new ProcessDemonstrationStarter(Db, down, new ProcessTenantMapper(),
                TestLog.NoOp).StartAsync();

            await refused.Should().ThrowAsync<ProcessEngineUnavailableException>();

            var engine = new RecordingProcessEngine();

            await new ProcessDemonstrationStarter(Db, engine, new ProcessTenantMapper(), TestLog.NoOp).StartAsync();

            engine.Starts.Select(r => r.DefinitionKey).Should().Contain(
                [ProcessLibrary.RequestInformationKey, ProcessLibrary.EscalateOnBreachKey],
                "an instance the engine never confirmed is kept and retried, and a pending one must not stop the next pass");

            var again = new RecordingProcessEngine();

            await new ProcessDemonstrationStarter(Db, again, new ProcessTenantMapper(), TestLog.NoOp).StartAsync();

            again.Starts.Should().BeEmpty("a confirmed instance is never started twice");
        }

        [Fact]
        public async Task TheDemonstrationStartersCostNothingAndAddNothingWhenTheEngineCannotBeReachedAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            await Db.ExecuteAsync("""
                                  delete from "ProcessInstance" where "BusinessKey" in
                                      (select c."Id"::text from "Case" c where c."CaseKeyValue" in ('PRC-CLOSE-3', 'PRC-CLOSE-4'))
                                    and "DefinitionKey" in ('request-information', 'escalate-on-breach')
                                  """);

            const string everything = """
                                      select (select count(*) from "ProcessInstance") + (select count(*) from "EntityAnalysisModelRequestXpath")
                                      """;

            var before = await CountAsync(everything);

            foreach (var health in new[]
                     {
                         new EngineHealth(false, false, null, "The engine could not be reached."),
                         new EngineHealth(true, false, null, "The engine refused the service credentials.")
                     })
            {
                var engine = new RecordingProcessEngine { Health = health };

                (await new ProcessDemonstrationStarter(Db, engine, new ProcessTenantMapper(), TestLog.NoOp)
                        .StartAsync())
                    .Should().Be(0);
                (await new ApprovalProcessDemonstrationStarter(Db, engine, new ProcessTenantMapper(), TestLog.NoOp)
                    .StartAsync()).Should().BeFalse();

                engine.Starts.Should().BeEmpty();
            }

            (await CountAsync(everything)).Should().Be(before,
                "a boot-time starter that cannot reach the engine must leave no instance and no field behind, or every boot adds more");

            var reachable = new RecordingProcessEngine();

            await new ProcessDemonstrationStarter(Db, reachable, new ProcessTenantMapper(), TestLog.NoOp).StartAsync();

            reachable.Starts.Should()
                .NotBeEmpty(
                    "the same starts are made once the engine can be reached, so the test above was not vacuous");
        }

        [Fact]
        public async Task EveryScenarioCaseIsSeededOnceAndSeedingAgainAddsNothingAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            var keys = ProcessScenarioCatalogue.Cases.Select(c => c.Key).ToArray();

            (await CasesAsync()).Should().Be(keys.Length);

            const string everything = """
                                      select (select count(*) from "Case") + (select count(*) from "Archive") + (select count(*) from "ArchiveKey")
                                           + (select count(*) from "CaseEvent") + (select count(*) from "CaseStatusTransition")
                                           + (select count(*) from "ProcessOffer") + (select count(*) from "ProcessBinding")
                                           + (select count(*) from "CaseWorkflowForm") + (select count(*) from "CaseWorkflowFormRole")
                                      """;

            var before = await CountAsync(everything);

            await new ProcessDemonstrationSeeder(Db).SeedAsync();
            await new ProcessScenarioSeeder(Db).SeedAsync();

            (await CountAsync(everything)).Should().Be(before);
            (await CasesAsync()).Should().Be(keys.Length);

            return;

            async Task<int> CasesAsync()
            {
                return await CountAsync("""
                                        select count(*)::int from "Case" c join "CaseWorkflow" w on w."Guid" = c."CaseWorkflowGuid"
                                        where w."Name" = @workflow and c."CaseKeyValue" = any(@keys)
                                        """, new DataParameter("workflow", Workflow), new DataParameter("keys", keys));
            }
        }

        [Fact]
        public async Task EverySeededCaseIsOpenAndInTheStatusItIsMeantToBeInAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            foreach (var seeded in ProcessScenarioCatalogue.Cases)
            {
                (await CountAsync("""
                                  select count(*)::int from "Case" c
                                  join "CaseWorkflowStatus" s on s."Guid" = c."CaseWorkflowStatusGuid"
                                  where c."CaseKeyValue" = @key and c."ClosedStatusId" = 0 and c."ClosedDate" is null and c."Locked" = 0
                                    and s."Name" = @status
                                  """, new DataParameter("key", seeded.Key),
                        new DataParameter("status", seeded.Status)))
                    .Should().Be(1, seeded.Key);
            }
        }

        [Fact]
        public async Task TheHeldPaymentsAreHeldInTheArchiveAndCarryAPaymentHoldDiaryAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            foreach (var key in new[] { "PRC-HOLD-1", "PRC-HOLD-2" })
            {
                (await CountAsync("""
                                  select count(*)::int from "Case" c join "Archive" a on a."EntityAnalysisModelInstanceEntryGuid" = c."EntityAnalysisModelInstanceEntryGuid"
                                  where c."CaseKeyValue" = @key and (a."Json"->'hold'->>'stateId')::int = 1
                                    and c."Diary" = 1 and c."DiaryTypeId" = 4 and c."DiaryDate" = c."CreatedDate" + interval '9 hours'
                                  """, new DataParameter("key", key))).Should().Be(1, key);
            }

            (await CountAsync("""
                              select count(*)::int from "Archive" a join "Case" c on c."EntityAnalysisModelInstanceEntryGuid" = a."EntityAnalysisModelInstanceEntryGuid"
                              where c."CaseKeyValue" like 'PRC-%' and a."Json" ? 'hold'
                              """)).Should().Be(2);
        }

        [Fact]
        public async Task OnlyTheSuspiciousActivityReportCaseCarriesARegulatoryDeadlineDiaryAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            (await CountAsync("""
                              select count(*)::int from "Case" c
                              where c."CaseKeyValue" = 'PRC-SAR-1' and c."Diary" = 1 and c."DiaryTypeId" = 3 and c."DiaryDate" > now() at time zone 'utc'
                              """)).Should().Be(1);

            (await CountAsync("""
                              select count(*)::int from "Case" c
                              where c."CaseKeyValue" like 'PRC-%' and c."CaseKeyValue" <> 'PRC-SAR-1' and c."DiaryTypeId" = 3
                              """)).Should().Be(0);
        }

        [Fact]
        public async Task TheDefaultOffersTheBindingsAndTheIntakeFormAreSeededAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            var offered = ProcessScenarioCatalogue.LibraryKeys
                .Where(k => k is not ProcessScenarioLibrary.ModelChangeControlKey
                    and not ProcessScenarioLibrary.PaymentHoldKey
                    and not ProcessScenarioLibrary.LanguageModelSummaryKey)
                .ToArray();

            (await CountAsync("""
                              select count(distinct o."DefinitionKey")::int from "ProcessOffer" o join "CaseWorkflow" w on w."Guid" = o."EntityGuid" and o."EntityKindId" = 4
                              where w."Name" = @workflow and o."DefinitionKey" = any(@keys)
                              """, new DataParameter("workflow", Workflow), new DataParameter("keys", offered)))
                .Should().Be(offered.Length);

            (await CountAsync("""
                              select count(*)::int from "ProcessBinding" b join "CaseWorkflow" w on w."Guid" = b."EntityGuid" and b."EntityKindId" = 4
                              where w."Name" = @workflow and b."DecisionKindId" in (4, 5)
                                and ((b."DefinitionKey" = 'payment-hold-decision' and not b."Enabled" and b."RequiredApprovers" = 2) or b."UpdatedUser" is not null)
                              """, new DataParameter("workflow", Workflow))).Should().Be(2);

            (await CountAsync("""
                              select count(*)::int from "ProcessBinding" b join "CaseWorkflow" w on w."Guid" = b."EntityGuid" and b."EntityKindId" = 4
                              where w."Name" = @workflow and b."DecisionKindId" = 3 and (b."Enabled" or b."UpdatedUser" is not null)
                              """, new DataParameter("workflow", Workflow))).Should().Be(1);

            (await CountAsync("""
                              select count(*)::int from "ProcessBinding" b join "CaseWorkflowStatus" s on s."Guid" = b."EntityGuid" and b."EntityKindId" = 3
                              where s."Name" = 'Fraudulent' and b."DecisionKindId" = 2 and b."DefinitionKey" = 'decision-two-reviews' and b."RequiredApprovers" = 2
                              """)).Should().BeGreaterThan(0);

            (await CountAsync(
                "select count(*)::int from \"CaseWorkflowForm\" where \"Guid\" = @guid::uuid and \"Active\" = 1",
                new DataParameter("guid", ProcessScenarioLibrary.IntakeFormGuid))).Should().Be(1);

            (await CountAsync(
                "select count(*)::int from \"CaseWorkflowFormRole\" where \"CaseWorkflowFormGuid\" = @guid::uuid",
                new DataParameter("guid", ProcessScenarioLibrary.IntakeFormGuid))).Should().BeGreaterThan(0);
        }

        [Fact]
        public async Task TheSupervisorAndAnalystRolesCanReachTheDemonstrationWorkflowItsStatusesAndTheIntakeFormAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            foreach (var role in new[] { "Process Supervisor", "Process Analyst" })
            {
                (await CountAsync("""
                                  select count(*)::int from "CaseWorkflowRole" cr
                                  join "CaseWorkflow" w on w."Guid" = cr."CaseWorkflowGuid"
                                  join "RoleRegistry" r on r."Guid" = cr."RoleRegistryGuid"
                                  where w."Name" = @workflow and r."Name" = @role and coalesce(cr."Deleted", 0) = 0
                                  """, new DataParameter("workflow", Workflow), new DataParameter("role", role)))
                    .Should().Be(1, role);

                (await CountAsync("""
                                  select count(*)::int from "CaseWorkflowStatus" s
                                  join "CaseWorkflow" w on w."Id" = s."CaseWorkflowId"
                                  where w."Name" = @workflow and coalesce(s."Deleted", 0) = 0
                                    and s."Name" in ('First Line Review', 'Supervisor Review', 'Restricted', 'Fraudulent', 'Reported')
                                    and exists (select 1 from "CaseWorkflowStatusRole" sr join "RoleRegistry" r on r."Guid" = sr."RoleRegistryGuid"
                                                where sr."CaseWorkflowStatusGuid" = s."Guid" and r."Name" = @role and coalesce(sr."Deleted", 0) = 0)
                                  """, new DataParameter("workflow", Workflow), new DataParameter("role", role)))
                    .Should().Be(5, role);

                (await CountAsync("""
                                  select count(*)::int from "CaseWorkflowFormRole" fr join "RoleRegistry" r on r."Guid" = fr."RoleRegistryGuid"
                                  where fr."CaseWorkflowFormGuid" = @guid::uuid and r."Name" = @role
                                  """, new DataParameter("guid", ProcessScenarioLibrary.IntakeFormGuid),
                    new DataParameter("role", role))).Should().Be(1, role);
            }
        }

        [Fact]
        public async Task ABindingAPersonHasEditedIsNeverSwitchedBackOnByTheSeedAsync()
        {
            (await PrepareAsync()).Should().NotBeNull(
                "the seed anchors resolve the example model's tenant on every database; none was found, so the seed was not applied");

            const string reopen = """
                                  from "ProcessBinding" b join "CaseWorkflow" w on w."Guid" = b."EntityGuid" and b."EntityKindId" = 4
                                  where w."Name" = 'Detailed Account Financial Transactions Cases' and b."DecisionKindId" = 3
                                  """;

            var original = await Db.ExecuteAsync<bool>("select b.\"Enabled\" " + reopen);
            var originalUser = await Db.ExecuteAsync<string?>("select b.\"UpdatedUser\" " + reopen);
            var originalDate = await Db.ExecuteAsync<DateTime?>("select b.\"UpdatedDate\" " + reopen);

            await Db.ExecuteAsync(
                "update \"ProcessBinding\" set \"Enabled\" = false, \"UpdatedUser\" = 'Someone' where \"Id\" in (select b.\"Id\" " +
                reopen + ")");

            try
            {
                await new ProcessDemonstrationSeeder(Db).SeedAsync();

                (await Db.ExecuteAsync<bool>("select b.\"Enabled\" " + reopen)).Should().BeFalse();
            }
            finally
            {
                await Db.ExecuteAsync(
                    "update \"ProcessBinding\" set \"Enabled\" = @enabled, \"UpdatedUser\" = @user, \"UpdatedDate\" = @date where \"Id\" in (select b.\"Id\" " +
                    reopen + ")",
                    new DataParameter("enabled", original), new DataParameter("user", originalUser, DataType.NVarChar),
                    new DataParameter("date", originalDate, DataType.DateTime2));
            }
        }

        [Fact]
        public void TheIntakeFormIsATemplateWhoseFieldsAreTheOnesTheProcessMapsToVariables()
        {
            Jube.Service.Charts.Datasource.Template.DatasourceTemplate
                .CompileForm(ProcessScenarioLibrary.IntakeFormHtml).Fields
                .Select(f => f.Name).Should().Equal("contacted", "urgency", "summary");

            ProcessScenarioLibrary.Definitions.Single(d => d.Key == ProcessScenarioLibrary.IntakeFormKey).Xml
                .Should().Contain("contacted=contacted|urgency=urgency")
                .And.Contain("jube-case-form:" + ProcessScenarioLibrary.IntakeFormGuid);
        }
    }
}