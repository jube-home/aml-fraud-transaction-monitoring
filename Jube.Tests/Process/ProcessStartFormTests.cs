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
using Jube.Dto.Repository.CaseWorkflowFormEntry;
using Jube.Dto.Repository.ProcessInstance;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Guard;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Service.Repository.ProcessInstance;
using Jube.Service.Repository.ProcessOffer;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;
using ForbiddenException = Jube.Service.Exceptions.Repository.Process.ForbiddenException;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessStartFormTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private const string StartingKey = "start-with-form";
        private const string PlainKey = "start-without-form";

        private readonly List<int> formIds = [];

        public override async Task DisposeAsync()
        {
            await using (var dbContext = Fixture.GetDbContext())
            {
                await dbContext.CaseWorkflowForm.Where(w => formIds.Contains(w.Id)).DeleteAsync();
            }

            await base.DisposeAsync();
        }

        [Fact]
        public async Task TheOfferedProcessCarriesItsStartFormWhenTheWorkflowOfTheCaseHasItAsync()
        {
            var world = await SeedAsync(bind: false);
            var form = await SeedFormAsync(world);

            await SeedProcessAsync(world.Tenant, StartingKey, [ProcessTopicCatalogue.DecisionApply],
                StartDocument(form.Guid));
            await SeedProcessAsync(world.Tenant, PlainKey, [ProcessTopicCatalogue.DecisionApply]);

            var offers = await OfferServiceAsync(world.Administrator);

            await offers.ReplaceAsync(4, world.WorkflowGuid, [StartingKey, PlainKey]);

            var offered = await offers.ForCaseAsync(world.CaseId);

            var starting = offered.Single(o => o.DefinitionKey == StartingKey);

            starting.StartFormGuid.Should().Be(form.Guid);
            starting.StartFormId.Should().Be(form.Id);
            starting.StartFormName.Should().Be("Start request");
            starting.StartFormVariables.Should().Be("to=to");

            var plain = offered.Single(o => o.DefinitionKey == PlainKey);

            plain.StartFormGuid.Should().BeNull();
            plain.StartFormId.Should().BeNull();
            plain.StartFormName.Should().BeNull();
            plain.StartFormVariables.Should().BeNull();
        }

        [Fact]
        public async Task AFormThatTheWorkflowOfTheCaseDoesNotOwnIsNamedButNotOfferedForSubmissionAsync()
        {
            var world = await SeedAsync(bind: false);

            await SeedProcessAsync(world.Tenant, StartingKey, [ProcessTopicCatalogue.DecisionApply],
                StartDocument(Guid.NewGuid()));

            var offers = await OfferServiceAsync(world.Administrator);

            await offers.ReplaceAsync(4, world.WorkflowGuid, [StartingKey]);

            var starting = (await offers.ForCaseAsync(world.CaseId)).Single();

            starting.StartFormGuid.Should().NotBeNull();
            starting.StartFormId.Should().BeNull();
        }

        [Fact]
        public async Task StartingWithAFormSubmitsItOnceAndHandsItsValuesToTheEngineAsync()
        {
            var world = await SeedAsync(bind: false);
            var form = await SeedFormAsync(world);

            await SeedProcessAsync(world.Tenant, StartingKey, [ProcessTopicCatalogue.DecisionApply],
                StartDocument(form.Guid));

            var instances = await InstanceServiceAsync(world.Administrator);
            var submissions = new List<CaseWorkflowFormEntryDto>();
            var requestId = Guid.NewGuid();

            var request = Request(world, form, requestId,
                new Dictionary<string, object?> { ["to"] = "ops@example.invalid" });

            var first = await instances.StartFromAsync(request, "ui", SubmitAsync);
            var again = await instances.StartFromAsync(request, "ui", SubmitAsync);

            first.AlreadyStarted.Should().BeFalse();
            again.AlreadyStarted.Should().BeTrue();
            again.InstanceId.Should().Be(first.InstanceId);
            submissions.Should().ContainSingle("a repeated request id must not file the form twice");

            var started = engine.Starts.Should().ContainSingle().Which;

            started.Variables["to"].Raw.Should().Be("ops@example.invalid");
            started.BusinessKey.Should().Be(world.CaseId.ToString());

            return;

            Task<CaseWorkflowFormEntryDto> SubmitAsync(CaseWorkflowFormEntryDto entry)
            {
                submissions.Add(entry);

                return Task.FromResult(new CaseWorkflowFormEntryDto { Id = 41 });
            }
        }

        [Fact]
        public async Task AFormValueTheFormRefusesStopsTheStartBeforeAnythingIsStartedAsync()
        {
            var world = await SeedAsync(bind: false);
            var form = await SeedFormAsync(world);

            await SeedProcessAsync(world.Tenant, StartingKey, [ProcessTopicCatalogue.DecisionApply],
                StartDocument(form.Guid));

            var instances = await InstanceServiceAsync(world.Administrator);

            var refused = await Record.ExceptionAsync(() => instances.StartFromAsync(
                Request(world, form, Guid.NewGuid(), new Dictionary<string, object?> { ["to"] = "x" }), "ui",
                _ => throw new InvalidOperationException("the form said no")));

            refused.Should().BeOfType<InvalidOperationException>();
            engine.Starts.Should().BeEmpty();

            await using var dbContext = Fixture.GetDbContext();

            (await dbContext.ProcessInstance.AnyAsync(w => w.TenantRegistryId == world.Tenant)).Should().BeFalse();
        }

        [Fact]
        public async Task ASubmissionForAnotherFormAnotherCaseOrAProcessWithoutAStartFormIsRefusedAsync()
        {
            var world = await SeedAsync(bind: false);
            var form = await SeedFormAsync(world);
            var other = await SeedFormAsync(world, "Another form");

            await SeedProcessAsync(world.Tenant, StartingKey, [ProcessTopicCatalogue.DecisionApply],
                StartDocument(form.Guid));
            await SeedProcessAsync(world.Tenant, PlainKey, [ProcessTopicCatalogue.DecisionApply]);

            var instances = await InstanceServiceAsync(world.Administrator);

            var wrongForm = Request(world, other, Guid.NewGuid(), []);

            (await Record.ExceptionAsync(() => instances.StartFromAsync(wrongForm, "ui", NeverAsync)))
                .Should().BeOfType<DtoValidationException>();

            var wrongCase = Request(world, form, Guid.NewGuid(), []);

            wrongCase.Entry!.CaseId = world.CaseId + 1;

            (await Record.ExceptionAsync(() => instances.StartFromAsync(wrongCase, "ui", NeverAsync)))
                .Should().BeOfType<DtoValidationException>();

            var noForm = Request(world, form, Guid.NewGuid(), []);

            noForm.DefinitionKey = PlainKey;

            (await Record.ExceptionAsync(() => instances.StartFromAsync(noForm, "ui", NeverAsync)))
                .Should().BeOfType<DtoValidationException>();

            (await Record.ExceptionAsync(() =>
                    instances.StartFromAsync(Request(world, form, Guid.NewGuid(), []), "ui", null)))
                .Should().BeOfType<DtoValidationException>();

            engine.Starts.Should().BeEmpty();

            return;

            Task<CaseWorkflowFormEntryDto> NeverAsync(CaseWorkflowFormEntryDto entry)
            {
                throw new InvalidOperationException("nothing may be submitted");
            }
        }

        [Fact]
        public async Task StartingWithoutAnEntryWorksAsBeforeEvenForAProcessThatNamesAStartFormAsync()
        {
            var world = await SeedAsync(bind: false);
            var form = await SeedFormAsync(world);

            await SeedProcessAsync(world.Tenant, StartingKey, [ProcessTopicCatalogue.DecisionApply],
                StartDocument(form.Guid));

            var instances = await InstanceServiceAsync(world.Administrator);

            (await instances.StartAsync(new ProcessInstanceStartRequestDto
            {
                DefinitionKey = StartingKey,
                BusinessKey = world.CaseId.ToString(),
                RequestId = Guid.NewGuid(),
                Variables = new Dictionary<string, string> { ["to"] = "api@example.invalid" }
            })).AlreadyStarted.Should().BeFalse();

            engine.Starts.Single().Variables["to"].Raw.Should().Be("api@example.invalid");
        }

        [Fact]
        public async Task TheCaseFormsOfTheTenantAreListedWithTheirWorkflowAndFieldsAndOtherTenantsAreNotAsync()
        {
            var world = await SeedAsync(bind: false);
            var stranger = await SeedAsync(bind: false);

            var form = await SeedFormAsync(world,
                html: "<input type=\"text\" name=\"to\"><input type=\"number\" name=\"amount\">");

            await SeedFormAsync(stranger, "Foreign form");

            var listed = await (await DefinitionServiceAsync(world.Administrator)).ListCaseFormsAsync();

            var mine = listed.Single(l => l.FormGuid == form.Guid);

            mine.Name.Should().Be("Start request");
            mine.WorkflowName.Should().Be(DatabaseFixture.Prefix + "DecWorkflow");
            mine.Fields.Should().Equal("to", "amount");
            listed.Should().NotContain(l => l.Name == "Foreign form");
        }

        [Fact]
        public async Task ListingCaseFormsNeedsAPermissionToAuthorOrApproveAndSurvivesAFormThatCannotBeReadAsync()
        {
            var world = await SeedAsync(bind: false);

            await SeedFormAsync(world, "Broken form", "<input name=\"1bad\">");

            var plain = await DefinitionServiceAsync(world.Requester);

            (await Record.ExceptionAsync(() => plain.ListCaseFormsAsync())).Should().BeOfType<ForbiddenException>();

            var listed = await (await DefinitionServiceAsync(world.Administrator)).ListCaseFormsAsync();

            listed.Single(l => l.Name == "Broken form").Fields.Should().BeEmpty();
        }

        private static string StartDocument(Guid form)
        {
            return ProcessDocuments.Process("<bpmn:extensionElements><camunda:properties>"
                                            + $"<camunda:property name=\"jube.startForm\" value=\"{form}\"/>"
                                            + "<camunda:property name=\"jube.startFormVariables\" value=\"to=to\"/>"
                                            + "</camunda:properties></bpmn:extensionElements><bpmn:startEvent id=\"s\"/>");
        }

        private static ProcessInstanceStartRequestDto Request(
            GovernedDecisionWorld world, (int Id, Guid Guid) form, Guid requestId, Dictionary<string, object?> payload)
        {
            return new ProcessInstanceStartRequestDto
            {
                DefinitionKey = StartingKey,
                BusinessKey = world.CaseId.ToString(),
                RequestId = requestId,
                Entry = new CaseWorkflowFormEntryDto
                {
                    CaseId = world.CaseId,
                    CaseWorkflowFormId = form.Id,
                    Payload = payload
                }
            };
        }

        private async Task<(int Id, Guid Guid)> SeedFormAsync(
            GovernedDecisionWorld world, string name = "Start request",
            string html = "<input type=\"text\" name=\"to\">")
        {
            await using var dbContext = Fixture.GetDbContext();

            var guid = Guid.NewGuid();

            var id = await dbContext.InsertWithInt32IdentityAsync(new CaseWorkflowForm
            {
                CaseWorkflowId = world.WorkflowId,
                Name = name,
                Active = 1,
                Locked = 0,
                Deleted = 0,
                Html = html,
                Guid = guid,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix,
                Version = 1
            });

            formIds.Add(id);

            return (id, guid);
        }

        private Task<ProcessOfferService> OfferServiceAsync(string user)
        {
            return ProcessOfferService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), Environment(), CancellationToken.None);
        }

        private Task<ProcessInstanceService> InstanceServiceAsync(string user)
        {
            return ProcessInstanceService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), engine, new ProcessTenantMapper(), Environment(),
                CancellationToken.None);
        }

        private Task<ProcessDefinitionService> DefinitionServiceAsync(string user)
        {
            return ProcessDefinitionService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), new ProcessDefinitionGuard(), engine,
                new ProcessTenantMapper());
        }

        private Jube.DynamicEnvironment.DynamicEnvironment Environment()
        {
            return TestDynamicEnvironment.Create(new Dictionary<string, string>
            {
                ["ConnectionString"] = Fixture.ConnectionString,
                [ProcessOfferService.AnyWhenNoneSetting] = "True"
            });
        }
    }
}