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
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.TenantRegistry;
using Jube.Process;
using Jube.Process.Abstractions.Models;
using Jube.Service.Process;
using Jube.Service.Process.Models;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessTaskEmailTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string Content =
            "<bpmn:process xmlns:bpmn=\"http://www.omg.org/spec/BPMN/20100524/MODEL\" "
            + "xmlns:camunda=\"http://camunda.org/schema/1.0/bpmn\" id=\"p\">"
            + "<bpmn:userTask id=\"review\"><bpmn:documentation>Check the payment &amp; call the customer.</bpmn:documentation>"
            + "<bpmn:extensionElements><camunda:properties>"
            + "<camunda:property name=\"jube.due\" value=\"PT2H\"/></camunda:properties>"
            + "</bpmn:extensionElements></bpmn:userTask></bpmn:process>";

        private readonly List<(string To, string Subject, string Body)> sent = [];

        private bool failing;

        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessTaskEmail.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
                await dbContext.UserNotification.Where(w => tenantIds.Contains(w.TenantRegistryId)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        private bool Send(string to, string subject, string body)
        {
            if (failing)
            {
                return false;
            }

            sent.Add((to, subject, body));

            return true;
        }

        private async Task<GovernedDecisionWorld> StartAsync(string? address = "approver@example.invalid")
        {
            var world = await SeedAsync();

            await using var dbContext = Fixture.GetDbContext();

            await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Set(s => s.Content, Content).UpdateAsync();

            var version = await dbContext.ProcessDefinitionVersion
                // ReSharper disable once AccessToDisposedClosure
                .Where(w => dbContext.ProcessDefinition.Any(d => d.Id == w.ProcessDefinitionId
                                                                 && d.TenantRegistryId == world.Tenant))
                .Select(s => s.Id).FirstAsync();

            await dbContext.InsertWithInt64IdentityAsync(new ProcessInstance
            {
                Guid = Guid.NewGuid(),
                TenantRegistryId = world.Tenant,
                DefinitionKey = ProcessKey,
                DefinitionVersionId = version,
                BusinessKey = world.CaseId.ToString(),
                DedupKey = $"email:{Guid.NewGuid():N}",
                EngineInstanceId = "engine-1",
                StartedUser = world.Requester,
                CreatedDate = DateTime.UtcNow.AddHours(-5),
                StateId = 1
            });

            await dbContext.UserRegistry.Where(w => w.Name == world.Approver).Set(s => s.Email, address).UpdateAsync();

            return world;
        }

        private async Task<string> RoleOfAsync(string user)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await (from u in dbContext.UserRegistry
                join r in dbContext.RoleRegistry on u.RoleRegistryGuid equals r.Guid
                where u.Name == user
                select r.Name).FirstAsync();
        }

        private async Task AddTaskAsync(GovernedDecisionWorld world, string? assignee, DateTimeOffset created,
            string id = "t1")
        {
            engine.Tasks.Add((new ProcessTask(id, "Review the request", assignee, "review", "engine-1",
                    new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null, created),
                await RoleOfAsync(world.Approver)));
        }

        private async Task SweepAsync(bool enabled = true, string? baseUrl = null, string language = "en")
        {
            await using var dbContext = Fixture.GetDbContext();

            await new ProcessTaskNotifier(dbContext, engine, new ProcessTenantMapper(), TestLog.NoOp, null, null,
                new ProcessTaskEmailOptions(enabled, baseUrl, Send, language)).SweepOnceAsync();
        }

        private async Task SetTenantAsync(GovernedDecisionWorld world, TenantRegistryProcessTaskEmailMode mode,
            TenantRegistryProcessTaskEmailLanguage language)
        {
            await using var dbContext = Fixture.GetDbContext();

            await dbContext.TenantRegistry.Where(w => w.Id == world.Tenant)
                .Set(s => s.ProcessTaskEmailModeId, (byte?)mode)
                .Set(s => s.ProcessTaskEmailLanguageId, (byte?)language).UpdateAsync();
        }

        private async Task<List<ProcessTaskEmail>> RowsAsync(GovernedDecisionWorld world)
        {
            await using var dbContext = Fixture.GetDbContext();

            return await dbContext.ProcessTaskEmail.Where(w => w.TenantRegistryId == world.Tenant).ToListAsync();
        }

        [Fact]
        public async Task NothingIsEmailedWhileTheSettingIsOffAndNoRecordIsKeptAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync(false);

            sent.Should().BeEmpty();
            (await RowsAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task ANewTaskEmailsEveryoneInTheRoleWithTheInstructionTheCaseAndTheDueTimeAsync()
        {
            var world = await StartAsync();
            var created = DateTimeOffset.UtcNow.AddMinutes(-5);

            await AddTaskAsync(world, null, created);
            await SweepAsync(baseUrl: "https://jube.example.invalid/");

            var email = sent.Should().ContainSingle().Which;

            email.To.Should().Be("approver@example.invalid");
            email.Subject.Should().Contain("you must now do this").And.Contain("Review the request");
            email.Body.Should().Contain("You must now do this").And.Contain("Review the request")
                .And.Contain("Check the payment &amp; call the customer.")
                .And.Contain($"case {world.CaseId}")
                .And.Contain(created.UtcDateTime.AddHours(2).ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))
                .And.Contain($"https://jube.example.invalid/cases/{world.CaseId}");

            var rows = await RowsAsync(world);

            rows.Should().ContainSingle().Which.KindId.Should().Be((short)ProcessTaskEmailKind.Created);
            rows[0].StatusId.Should().Be((short)ProcessTaskEmailStatus.Sent);
            rows[0].RecipientUser.Should().Be(world.Approver);
        }

        [Fact]
        public async Task WithoutABaseAddressTheEmailAsksThePersonToSignInAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            sent.Single().Body.Should().Contain("Sign in to Jube").And.NotContain("http");
        }

        [Fact]
        public async Task APersonWithNoEmailAddressIsSkippedAndNothingIsRecordedForThemAsync()
        {
            var world = await StartAsync(null);

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            sent.Should().BeEmpty();
            (await RowsAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task ASweepAfterARestartNeverSendsTheSameEmailAgainAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();
            await SweepAsync();
            await SweepAsync();

            sent.Should().ContainSingle();
            (await RowsAsync(world)).Should().ContainSingle();
        }

        [Fact]
        public async Task ATaskThatBecomesOverdueIsEmailedOnceMoreAndNeverAgainAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            engine.Tasks[0] = (engine.Tasks[0].Task with { Created = DateTimeOffset.UtcNow.AddHours(-3) },
                engine.Tasks[0].Group);

            await SweepAsync();
            await SweepAsync();

            sent.Should().HaveCount(2);
            sent[1].Subject.Should().Contain("overdue");
            sent[1].Body.Should().Contain("overdue and you must do it now");

            (await RowsAsync(world)).Select(r => r.KindId).Should().BeEquivalentTo(
                [(short)ProcessTaskEmailKind.Created, (short)ProcessTaskEmailKind.Overdue]);
        }

        [Fact]
        public async Task ATaskAlreadyOldWhenEmailWasSwitchedOnIsNotAnnouncedAsNewButIsStillChasedWhenOverdueAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddHours(-30));
            await SweepAsync();

            sent.Should().ContainSingle().Which.Subject.Should().Contain("overdue");
            (await RowsAsync(world)).Should().ContainSingle().Which.KindId.Should()
                .Be((short)ProcessTaskEmailKind.Overdue);
        }

        [Fact]
        public async Task ATaskHeldByOnePersonIsEmailedToThatPersonAloneAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, world.Approver, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            sent.Should().ContainSingle().Which.To.Should().Be("approver@example.invalid");
        }

        [Fact]
        public async Task AMailServerThatRefusesIsRecordedAsFailedAndIsNotRetriedOnEverySweepAsync()
        {
            var world = await StartAsync();

            failing = true;

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            failing = false;

            await SweepAsync();

            sent.Should().BeEmpty();
            (await RowsAsync(world)).Should().ContainSingle().Which.StatusId.Should()
                .Be((short)ProcessTaskEmailStatus.Failed);
        }

        [Fact]
        public async Task TheEmailTextIsEscapedSoATaskNameCannotInjectMarkupAsync()
        {
            var world = await StartAsync();

            engine.Tasks.Add((new ProcessTask("t9", "<b>Hi</b>", null, "review", "engine-1",
                    new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null,
                    DateTimeOffset.UtcNow.AddMinutes(-5)),
                await RoleOfAsync(world.Approver)));

            await SweepAsync();

            sent.Single().Body.Should().Contain("&lt;b&gt;Hi&lt;/b&gt;").And.NotContain("<b>Hi</b>");
        }

        [Fact]
        public async Task ATaskGivenDirectlyToAPersonWithNoRoleOfferedItIsEmailedToThatPersonAloneAsync()
        {
            var world = await StartAsync();

            engine.Tasks.Add((new ProcessTask("t-direct", "Call the customer", world.Approver, "review", "engine-1",
                    new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null,
                    DateTimeOffset.UtcNow.AddMinutes(-5)),
                string.Empty));

            await SweepAsync();
            await SweepAsync();

            var email = sent.Should().ContainSingle().Which;

            email.To.Should().Be("approver@example.invalid");
            email.Subject.Should().Contain("Call the customer");
            (await RowsAsync(world)).Should().ContainSingle().Which.EngineTaskId.Should().Be("t-direct");
        }

        [Fact]
        public async Task ATaskGivenDirectlyToSomeoneOutsideTheTenantsRolesIsNotEmailedAsync()
        {
            var world = await StartAsync();

            engine.Tasks.Add((new ProcessTask("t-stranger", "Call the customer", "nobody-in-this-tenant", "review",
                "engine-1", new ProcessTenantMapper().ToEngineTenantId(world.Tenant), null,
                DateTimeOffset.UtcNow.AddMinutes(-5)), string.Empty));

            await SweepAsync();

            sent.Should().BeEmpty();
        }

        [Fact]
        public async Task ATaskBothOfferedToTheRoleAndHeldByAPersonIsStillEmailedOnlyOnceAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, world.Approver, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            sent.Should().ContainSingle();
            (await RowsAsync(world)).Should().ContainSingle();
        }

        [Fact]
        public async Task ATenantThatSwitchesEmailOnIsEmailedWhateverTheInstallationSaysAsync()
        {
            var world = await StartAsync();

            await SetTenantAsync(world, TenantRegistryProcessTaskEmailMode.On,
                TenantRegistryProcessTaskEmailLanguage.UseInstallationDefault);
            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync(false);

            sent.Should().ContainSingle();
        }

        [Fact]
        public async Task ATenantThatSwitchesEmailOffIsNeverEmailedWhateverTheInstallationSaysAsync()
        {
            var world = await StartAsync();

            await SetTenantAsync(world, TenantRegistryProcessTaskEmailMode.Off,
                TenantRegistryProcessTaskEmailLanguage.UseInstallationDefault);
            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            sent.Should().BeEmpty();
            (await RowsAsync(world)).Should().BeEmpty();
        }

        [Fact]
        public async Task ATenantThatHasNotChosenFollowsTheInstallationSettingAsync()
        {
            var world = await StartAsync();

            await SetTenantAsync(world, TenantRegistryProcessTaskEmailMode.UseInstallationDefault,
                TenantRegistryProcessTaskEmailLanguage.UseInstallationDefault);
            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            sent.Should().ContainSingle();
        }

        [Fact]
        public async Task TheEmailIsWrittenInTheLanguageTheTenantChoseAsync()
        {
            var world = await StartAsync();

            await SetTenantAsync(world, TenantRegistryProcessTaskEmailMode.UseInstallationDefault,
                TenantRegistryProcessTaskEmailLanguage.French);
            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync(language: "pl");

            var email = sent.Should().ContainSingle().Which;

            email.Subject.Should().StartWith("Jube : vous devez maintenant faire ceci");
            email.Body.Should().Contain("Vous devez maintenant faire ceci").And.Contain("Review the request");
        }

        [Fact]
        public async Task ATenantWithNoLanguageUsesTheInstallationLanguageAndAnUnknownOneFallsBackToEnglishAsync()
        {
            var world = await StartAsync();

            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync(language: "sv");

            sent.Should().ContainSingle().Which.Subject.Should().StartWith("Jube: du måste göra detta nu");

            sent.Clear();

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessTaskEmail.Where(w => w.TenantRegistryId == world.Tenant).DeleteAsync();
            }

            await SweepAsync(language: "xx");

            sent.Should().ContainSingle().Which.Subject.Should().StartWith("Jube: you must now do this");
        }

        [Fact]
        public async Task ArabicAndUrduEmailsAreLaidOutRightToLeftAndOtherLanguagesAreNotAsync()
        {
            var world = await StartAsync();

            await SetTenantAsync(world, TenantRegistryProcessTaskEmailMode.UseInstallationDefault,
                TenantRegistryProcessTaskEmailLanguage.Arabic);
            await AddTaskAsync(world, null, DateTimeOffset.UtcNow.AddMinutes(-5));
            await SweepAsync();

            sent.Single().Body.Should().StartWith("<div dir=\"rtl\">");

            sent.Clear();

            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.ProcessTaskEmail.Where(w => w.TenantRegistryId == world.Tenant).DeleteAsync();
            }

            await SetTenantAsync(world, TenantRegistryProcessTaskEmailMode.UseInstallationDefault,
                TenantRegistryProcessTaskEmailLanguage.Polish);
            await SweepAsync();

            sent.Single().Body.Should().NotContain("dir=");
        }
    }
}