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
using Jube.Data.Context;
using Jube.Data.Poco;
using Jube.Data.Repository.Models;
using Jube.Dto.Repository.ProcessDefinition;
using Jube.Process;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Abstractions.Interfaces;
using Jube.Process.Abstractions.Models;
using Jube.Process.Guard;
using Jube.Service.Exceptions.Repository.ProcessDefinition;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessDefinition;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessDefinitionServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private readonly List<DbContext> opened = [];
        private readonly List<int> roleIds = [];
        private readonly List<int> tenantIds = [];
        private readonly List<string> users = [];

        private DbContext Track(DbContext context)
        {
            opened.Add(context);

            return context;
        }

        public Task InitializeAsync()
        {
            return Task.CompletedTask;
        }

        public async Task DisposeAsync()
        {
            foreach (var context in opened)
            {
                await context.DisposeAsync();
            }

            await using var dbContext = fx.GetDbContext();

            if (tenantIds.Count > 0)
            {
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
        public async Task AnAcceptedDocumentBecomesADraftAndARefusedOneIsReportedAndNeverStoredAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var service = await ServiceAsync(author);

            var refused = await service.UploadAsync(Upload(ProcessDocuments.Process(
                "<bpmn:scriptTask id=\"t\" scriptFormat=\"groovy\"><bpmn:script>1</bpmn:script></bpmn:scriptTask>")));

            refused.Accepted.Should().BeFalse();
            refused.Version.Should().BeNull();
            refused.Findings.Select(f => f.Code).Should().Contain("ElementNotAllowed");
            (await service.ListAsync()).Should().BeEmpty("a refused document must leave nothing behind");

            var accepted = await service.UploadAsync(Upload(ProcessDocuments.Plain(id: "review")));

            accepted.Accepted.Should().BeTrue();
            accepted.Version!.VersionNumber.Should().Be(1);
            accepted.Version.Status.Should().Be((int)ProcessDefinitionVersionStatus.Draft);
            accepted.Version.DefinitionKey.Should().Be("review");
            accepted.Version.Topics.Should().Equal("jube.step.demo");
            accepted.Version.Content.Should().BeNull("the document is only sent when a single version is fetched");

            var again = async () => await service.UploadAsync(Upload(ProcessDocuments.Plain(id: "review")));
            await again.Should().ThrowAsync<ConflictException>().WithMessage("*identical to version 1*");

            var changed = await service.UploadAsync(Upload(ProcessDocuments.Plain("jube.step.other", "review")));
            changed.Version!.VersionNumber.Should().Be(2);

            var fetched = await service.GetVersionAsync(changed.Version.Id);
            fetched.Content.Should().Contain("jube.step.other");
        }

        [Fact]
        public async Task OnlyHoldersOfThePermissionsCanAuthorApproveOrReadAsync()
        {
            var tenant = await SeedTenantAsync();
            var nobody = await SeedUserAsync(tenant, 1);
            var author = await SeedUserAsync(tenant, 81, 1);
            var approver = await SeedUserAsync(tenant, 44);

            var none = await ServiceAsync(nobody);

            (await Record.ExceptionAsync(() => none.ListAsync())).Should().BeOfType<ForbiddenException>();
            (await Record.ExceptionAsync(() => none.UploadAsync(Upload(ProcessDocuments.Plain()))))
                .Should().BeOfType<ForbiddenException>();

            var authoring = await ServiceAsync(author);
            var uploaded = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;

            (await Record.ExceptionAsync(() => authoring.ApproveAsync(uploaded.Id)))
                .Should().BeOfType<ForbiddenException>("approving needs the approval permission, not the authoring one");

            var approving = await ServiceAsync(approver);

            (await approving.ListAsync()).Should().ContainSingle("an approver must be able to see what to approve");
            (await Record.ExceptionAsync(() => approving.UploadAsync(Upload(ProcessDocuments.Plain("jube.step.z")))))
                .Should().BeOfType<ForbiddenException>("an approver is not thereby an author");
        }

        [Fact]
        public async Task ADefinitionInOneTenantIsInvisibleToAnotherAsync()
        {
            var tenantA = await SeedTenantAsync();
            var tenantB = await SeedTenantAsync();
            var authorA = await SeedUserAsync(tenantA, 81);
            var authorB = await SeedUserAsync(tenantB, 81);

            var versionA = (await (await ServiceAsync(authorA)).UploadAsync(Upload(ProcessDocuments.Plain())))
                .Version!;

            var serviceB = await ServiceAsync(authorB);

            (await serviceB.ListAsync()).Should().BeEmpty();
            (await Record.ExceptionAsync(() => serviceB.GetVersionAsync(versionA.Id))).Should().BeOfType<NotFoundException>();
            (await Record.ExceptionAsync(() => serviceB.SubmitAsync(versionA.Id, Submit(authorB))))
                .Should().BeOfType<NotFoundException>();

            var sameKey = await serviceB.UploadAsync(Upload(ProcessDocuments.Plain()));
            sameKey.Accepted.Should().BeTrue("the same process id in another tenant is a different definition");
            sameKey.Version!.VersionNumber.Should().Be(1);
        }

        [Fact]
        public async Task SubmittingNeedsARealRunAsUserInTheSameTenantAndRealPermissionIdsAsync()
        {
            var tenant = await SeedTenantAsync();
            var otherTenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var outsider = await SeedUserAsync(otherTenant, 1);
            var service = await ServiceAsync(author);

            var version = (await service.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;

            (await Record.ExceptionAsync(() => service.SubmitAsync(version.Id, new ProcessDefinitionSubmitRequestDto())))
                .Should().BeOfType<ValidationException>().Which.Message.Should().Contain("run as");

            (await Record.ExceptionAsync(() => service.SubmitAsync(version.Id, Submit("nobody-by-this-name"))))
                .Should().BeOfType<ValidationException>();

            (await Record.ExceptionAsync(() => service.SubmitAsync(version.Id, Submit(outsider))))
                .Should().BeOfType<ValidationException>("a service account from another tenant is not acceptable");

            (await Record.ExceptionAsync(() => service.SubmitAsync(version.Id, new ProcessDefinitionSubmitRequestDto
            {
                RunAsUser = runAs,
                RequiredPermissions = [99999]
            }))).Should().BeOfType<ValidationException>().Which.Message.Should().Contain("99999");

            var submitted = await service.SubmitAsync(version.Id, new ProcessDefinitionSubmitRequestDto
            {
                RunAsUser = runAs,
                RequiredPermissions = [82, 82, 81]
            });

            submitted.Status.Should().Be((int)ProcessDefinitionVersionStatus.PendingApproval);
            submitted.RunAsUser.Should().Be(runAs);
            submitted.RequiredPermissions.Should().Equal(new List<int> { 81, 82 });
            submitted.SubmittedUser.Should().Be(author);

            (await Record.ExceptionAsync(() => service.SubmitAsync(version.Id, Submit(runAs))))
                .Should().BeOfType<ConflictException>("a version that is no longer a draft cannot be submitted again");
        }

        [Fact]
        public async Task ASubmitterCannotNameARunAsUserWhoHoldsPermissionsTheSubmitterLacksAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81);
            var powerful = await SeedUserAsync(tenant, 1, 85, 84);
            var modest = await SeedUserAsync(tenant, 81);
            var service = await ServiceAsync(author);

            var version = (await service.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;

            var refused = await Record.ExceptionAsync(() => service.SubmitAsync(version.Id, Submit(powerful)));

            refused.Should().BeOfType<ForbiddenException>();
            refused!.Message.Should().NotContain("85").And.NotContain(powerful);

            (await service.GetVersionAsync(version.Id)).Status.Should().Be((int)ProcessDefinitionVersionStatus.Draft);

            (await service.SubmitAsync(version.Id, Submit(modest))).Status
                .Should().Be((int)ProcessDefinitionVersionStatus.PendingApproval);
        }

        [Fact]
        public async Task ApprovalChecksTheSubmitterAgainAndStillNeedsADifferentApproverAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1, 44);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var version = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;

            await authoring.SubmitAsync(version.Id, Submit(runAs));

            await using (var dbContext = fx.GetDbContext())
            {
                var roleGuid = await dbContext.UserRegistry.Where(w => w.Name == runAs).Select(s => s.RoleRegistryGuid)
                    .FirstAsync();
                var roleId = await dbContext.RoleRegistry.Where(w => w.Guid == roleGuid).Select(s => s.Id).FirstAsync();

                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    PermissionSpecificationId = 85,
                    RoleRegistryId = roleId,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            (await Record.ExceptionAsync(() => approving.ApproveAsync(version.Id))).Should().BeOfType<ForbiddenException>();
            engine.Deployments.Should().BeEmpty();

            (await Record.ExceptionAsync(() => authoring.ApproveAsync(version.Id)))
                .Should().BeOfType<ConflictException>("the submitter still cannot approve their own version");
        }

        [Fact]
        public async Task AVersionInstalledByTheSystemLibraryIsExemptFromTheRunAsCheckAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1, 85);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);

            var version = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;

            await authoring.SubmitAsync(version.Id, Submit(author));

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.ProcessDefinitionVersion.Where(w => w.Id == version.Id)
                    .Set(s => s.RunAsUser, runAs)
                    .Set(s => s.SubmittedUser, Jube.Service.Process.Library.ProcessLibraryInstaller.Installer)
                    .Set(s => s.DecisionReason, Jube.Service.Process.Library.ProcessLibraryInstaller.InstalledReasonPrefix)
                    .UpdateAsync();
            }

            (await (await ServiceAsync(approver, engine: engine)).ApproveAsync(version.Id)).Status
                .Should().Be((int)ProcessDefinitionVersionStatus.Approved);
        }

        [Fact]
        public async Task ADecisionTableNeedsNoRunAsUserAndTheMakerCannotBeTheCheckerAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 44, 1);
            var checker = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);

            var version = (await authoring.UploadAsync(new ProcessDefinitionUploadRequestDto
            {
                Kind = 2,
                Name = "Risk",
                Content = ProcessDocuments.Dmn
            })).Version!;

            var submitted = await authoring.SubmitAsync(version.Id, new ProcessDefinitionSubmitRequestDto());
            submitted.RunAsUser.Should().BeNull();

            (await Record.ExceptionAsync(() => authoring.ApproveAsync(version.Id)))
                .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("person who uploaded");

            engine.Deployments.Should().BeEmpty("nothing reaches the engine before a second person approves");

            var approved = await (await ServiceAsync(checker, engine: engine)).ApproveAsync(version.Id);

            approved.Status.Should().Be((int)ProcessDefinitionVersionStatus.Approved);
            approved.DecidedUser.Should().Be(checker);
            engine.Deployments.Should().ContainSingle().Which.DefinitionKey.Should().Be("risk_band");
        }

        [Fact]
        public async Task ApprovalDeploysTheGuardedBytesRecordsTheDeploymentAndSupersedesTheOldVersionAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var first = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain(id: "flow")))).Version!;
            await authoring.SubmitAsync(first.Id, Submit(runAs));
            var firstApproved = await approving.ApproveAsync(first.Id);

            firstApproved.DeploymentId.Should().Be("dep-1");
            firstApproved.EngineDefinitionId.Should().Be("flow:1:fake");
            firstApproved.DeployedDate.Should().NotBeNull();

            var deployed = engine.Deployments.Single();
            deployed.TenantRegistryId.Should().Be(tenant);
            deployed.ContentHash.Should().Be(first.ContentHash);

            var second = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain("jube.step.next", "flow")))).Version!;
            await authoring.SubmitAsync(second.Id, Submit(runAs));
            await approving.ApproveAsync(second.Id);

            var versions = await approving.ListVersionsAsync(second.ProcessDefinitionId);

            versions.Single(v => v.VersionNumber == 1).Status.Should().Be((int)ProcessDefinitionVersionStatus.Superseded);
            versions.Single(v => v.VersionNumber == 2).Status.Should().Be((int)ProcessDefinitionVersionStatus.Approved);

            (await approving.ListAsync()).Single().ApprovedVersionNumber.Should().Be(2);
        }

        [Fact]
        public async Task AProcessWithNoPurposeStatementIsWarnedAtUploadAndRefusedAtApprovalUntilItHasOneAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var purposeless = ProcessDocuments.Process(
                    "<bpmn:startEvent id=\"s\"/><bpmn:endEvent id=\"e\" name=\"Done\"/>"
                    + "<bpmn:sequenceFlow id=\"f1\" sourceRef=\"s\" targetRef=\"e\"/>", "purposeless")
                .Replace("<bpmn:documentation>Purpose: A test process.</bpmn:documentation>", string.Empty);

            var uploaded = await authoring.UploadAsync(Upload(purposeless));

            uploaded.Accepted.Should().BeTrue();
            uploaded.Findings.Should().ContainSingle().Which.Code.Should().Be("ProcessNeedsPurpose");

            await authoring.SubmitAsync(uploaded.Version!.Id, Submit(runAs));

            var refused = await Record.ExceptionAsync(() => approving.ApproveAsync(uploaded.Version.Id));

            refused.Should().BeOfType<ValidationException>().Which.Message.Should().Contain("purpose");
            engine.Deployments.Should().BeEmpty();

            var stated = purposeless.Replace("isExecutable=\"true\" camunda:historyTimeToLive=\"7\">",
                "isExecutable=\"true\" camunda:historyTimeToLive=\"7\"><bpmn:documentation>Purpose: Ends at once.</bpmn:documentation>");

            var fixedUpload = await authoring.UploadAsync(Upload(stated));

            fixedUpload.Findings.Should().BeEmpty();

            await authoring.SubmitAsync(fixedUpload.Version!.Id, Submit(runAs));

            (await approving.ApproveAsync(fixedUpload.Version.Id)).Status
                .Should().Be((int)ProcessDefinitionVersionStatus.Approved);
        }

        [Fact]
        public async Task APersonStepThatSaysNothingIsWarnedAtUploadAndSubmitAndRefusedAtApprovalUntilItIsDocumentedAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var silent = ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/>"
                + "<bpmn:userTask id=\"u\" name=\"Check it\" camunda:candidateGroups=\"analysts\"/>"
                + "<bpmn:userTask id=\"v\" name=\"Then sign\" camunda:candidateGroups=\"analysts\">"
                + "<bpmn:documentation>  </bpmn:documentation></bpmn:userTask><bpmn:endEvent id=\"e\" name=\"Done\"/>", "silent");

            var uploaded = await authoring.UploadAsync(Upload(silent));

            uploaded.Accepted.Should().BeTrue("a warning does not stop the upload");
            uploaded.Version.Should().NotBeNull();
            uploaded.Findings.Should().HaveCount(2).And.OnlyContain(f => f.IsWarning
                                                                       && f.Code == "UserTaskNeedsInstruction");
            uploaded.Findings[0].Message.Should().Contain("'u'").And.Contain("Check it");
            uploaded.Findings[1].Message.Should().Contain("'v'").And.Contain("Then sign");

            var submitted = await authoring.SubmitAsync(uploaded.Version!.Id, Submit(runAs));

            submitted.Warnings.Should().HaveCount(2).And.OnlyContain(f => f.IsWarning);

            var refused = await Record.ExceptionAsync(() => approving.ApproveAsync(uploaded.Version.Id));

            refused.Should().BeOfType<ValidationException>().Which.Message.Should()
                .Contain("'u'").And.Contain("Check it").And.Contain("'v'").And.Contain("Then sign");

            engine.Deployments.Should().BeEmpty("a process with an uninstructed person step never reaches the engine");

            (await approving.GetVersionAsync(uploaded.Version.Id)).Status
                .Should().Be((int)ProcessDefinitionVersionStatus.PendingApproval);

            var documented = silent
                .Replace("camunda:candidateGroups=\"analysts\"/>", "camunda:candidateGroups=\"analysts\">"
                         + "<bpmn:documentation>Check the file and press Done.</bpmn:documentation></bpmn:userTask>")
                .Replace("<bpmn:documentation>  </bpmn:documentation>",
                    "<bpmn:documentation>Sign it off and press Done.</bpmn:documentation>");

            var fixedUpload = await authoring.UploadAsync(Upload(documented));

            fixedUpload.Findings.Should().BeEmpty();

            await authoring.SubmitAsync(fixedUpload.Version!.Id, Submit(runAs));

            (await approving.ApproveAsync(fixedUpload.Version.Id)).Status
                .Should().Be((int)ProcessDefinitionVersionStatus.Approved);

            engine.Deployments.Should().ContainSingle();
        }

        [Fact]
        public async Task AnEngineFailureLeavesTheVersionPendingSoApprovalCanBeRetriedAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine { Fail = true };

            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var version = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;
            await authoring.SubmitAsync(version.Id, Submit(runAs));

            (await Record.ExceptionAsync(() => approving.ApproveAsync(version.Id)))
                .Should().BeOfType<ProcessEngineUnavailableException>();

            (await approving.GetVersionAsync(version.Id)).Status.Should().Be(
                (int)ProcessDefinitionVersionStatus.PendingApproval);

            engine.Fail = false;

            (await approving.ApproveAsync(version.Id)).Status.Should().Be((int)ProcessDefinitionVersionStatus.Approved);
        }

        [Fact]
        public async Task ADocumentTheGuardNoLongerAcceptsCannotBeApprovedAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();

            var authoring = await ServiceAsync(author, engine: engine);

            var version = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;
            await authoring.SubmitAsync(version.Id, Submit(runAs));

            var stricter = await ServiceAsync(approver, new RefusesEverythingAtApprovalGuard(), engine);

            (await Record.ExceptionAsync(() => stricter.ApproveAsync(version.Id)))
                .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("no longer passes");

            engine.Deployments.Should().BeEmpty();
        }

        [Fact]
        public async Task ADefinitionThatCallsAnUnapprovedProcessOrDecisionCannotBeApprovedAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var parentXml = ProcessDocuments.Process(
                "<bpmn:startEvent id=\"s\"/><bpmn:callActivity id=\"c\" calledElement=\"child_flow\"/>"
                + "<bpmn:businessRuleTask id=\"b\" camunda:decisionRef=\"risk_band\"/>", "parent_flow");

            var parent = (await authoring.UploadAsync(Upload(parentXml))).Version!;
            await authoring.SubmitAsync(parent.Id, Submit(runAs));

            (await Record.ExceptionAsync(() => approving.ApproveAsync(parent.Id)))
                .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("child_flow");

            var child = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain(id: "child_flow")))).Version!;
            await authoring.SubmitAsync(child.Id, Submit(runAs));
            await approving.ApproveAsync(child.Id);

            (await Record.ExceptionAsync(() => approving.ApproveAsync(parent.Id)))
                .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("risk_band");

            var decision = (await authoring.UploadAsync(new ProcessDefinitionUploadRequestDto
            {
                Kind = 2,
                Name = "Risk",
                Content = ProcessDocuments.Dmn
            })).Version!;

            await authoring.SubmitAsync(decision.Id, new ProcessDefinitionSubmitRequestDto());
            await approving.ApproveAsync(decision.Id);

            (await approving.ApproveAsync(parent.Id)).Status.Should().Be((int)ProcessDefinitionVersionStatus.Approved);
        }

        [Fact]
        public async Task RejectionNeedsAReasonAndASubmitterCanRetractButNobodyElseCanAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var colleague = await SeedUserAsync(tenant, 81);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var authoring = await ServiceAsync(author);
            var approving = await ServiceAsync(approver);

            var version = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;
            await authoring.SubmitAsync(version.Id, Submit(runAs));

            (await Record.ExceptionAsync(() => (ServiceAsync(colleague).Result).RetractAsync(version.Id)))
                .Should().BeOfType<ForbiddenException>();

            (await Record.ExceptionAsync(() => approving.RejectAsync(version.Id, new ProcessDefinitionDecisionRequestDto())))
                .Should().BeOfType<ValidationException>();

            var rejected = await approving.RejectAsync(version.Id,
                new ProcessDefinitionDecisionRequestDto { Reason = "Calls the wrong agent." });

            rejected.Status.Should().Be((int)ProcessDefinitionVersionStatus.Rejected);
            rejected.DecisionReason.Should().Be("Calls the wrong agent.");

            var retry = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain()))).Version!;
            retry.VersionNumber.Should().Be(2, "a rejected document may be uploaded again as a new version");

            await authoring.SubmitAsync(retry.Id, Submit(runAs));

            (await authoring.RetractAsync(retry.Id)).Status.Should().Be((int)ProcessDefinitionVersionStatus.Draft);
        }

        [Fact]
        public async Task RetiringSuspendsTheProcessInTheEngineAndMarksItsApprovedVersionRetiredAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var runAs = await SeedUserAsync(tenant, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var version = (await authoring.UploadAsync(Upload(ProcessDocuments.Plain(id: "retire_me")))).Version!;
            await authoring.SubmitAsync(version.Id, Submit(runAs));
            await approving.ApproveAsync(version.Id);

            var retired = await approving.RetireAsync(version.ProcessDefinitionId);

            retired.ApprovedVersionNumber.Should().BeNull();
            retired.LatestStatus.Should().Be((int)ProcessDefinitionVersionStatus.Retired);
            engine.Suspended.Should().ContainSingle().Which.Should().Be($"jube-{tenant}/retire_me");

            (await Record.ExceptionAsync(() => approving.RetireAsync(version.ProcessDefinitionId)))
                .Should().BeOfType<ConflictException>("there is nothing left approved to retire");
        }

        [Fact]
        public async Task ADecisionTableCannotBeRetiredBecauseTheEngineCannotSuspendItAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var approver = await SeedUserAsync(tenant, 44);
            var engine = new FakeEngine();
            var authoring = await ServiceAsync(author, engine: engine);
            var approving = await ServiceAsync(approver, engine: engine);

            var version = (await authoring.UploadAsync(new ProcessDefinitionUploadRequestDto
            {
                Kind = 2,
                Name = "Risk",
                Content = ProcessDocuments.Dmn
            })).Version!;

            await authoring.SubmitAsync(version.Id, new ProcessDefinitionSubmitRequestDto());
            await approving.ApproveAsync(version.Id);

            (await Record.ExceptionAsync(() => approving.RetireAsync(version.ProcessDefinitionId)))
                .Should().BeOfType<ConflictException>().Which.Message.Should().Contain("decision table");
        }

        private static ProcessDefinitionUploadRequestDto Upload(string xml)
        {
            return new ProcessDefinitionUploadRequestDto { Kind = 1, Name = "Review", Content = xml };
        }

        private static ProcessDefinitionSubmitRequestDto Submit(string runAsUser)
        {
            return new ProcessDefinitionSubmitRequestDto { RunAsUser = runAsUser, RequiredPermissions = [] };
        }

        private async Task<(int Tenant, int VersionId)> ApprovedDmnAsync()
        {
            var tenant = await SeedTenantAsync();
            var author = await SeedUserAsync(tenant, 81, 1);
            var checker = await SeedUserAsync(tenant, 44);

            var version = (await (await ServiceAsync(author)).UploadAsync(new ProcessDefinitionUploadRequestDto
            {
                Kind = 2,
                Name = "Risk",
                Content = ProcessDocuments.Dmn
            })).Version!;

            await (await ServiceAsync(author)).SubmitAsync(version.Id, new ProcessDefinitionSubmitRequestDto());
            await (await ServiceAsync(checker)).ApproveAsync(version.Id);

            return (tenant, version.Id);
        }

        private async Task<ProcessDefinitionVersion> VersionAsync(int versionId)
        {
            await using var dbContext = fx.GetDbContext();

            return await dbContext.ProcessDefinitionVersion.FirstAsync(w => w.Id == versionId);
        }

        private async Task ReconcileAsync(FakeEngine engine, IProcessDefinitionGuard? guard = null)
        {
            await using var dbContext = fx.GetDbContext();

            await new Jube.Service.Process.ProcessCatalogueReconciler(dbContext, engine, new ProcessTenantMapper(),
                guard ?? new ProcessDefinitionGuard(), TestLog.NoOp).ReconcileOnceAsync();
        }

        [Fact]
        public async Task AnApprovedDefinitionMissingFromTheEngineIsRedeployedFromTheCatalogueAsync()
        {
            var (tenant, versionId) = await ApprovedDmnAsync();
            var before = await VersionAsync(versionId);
            var rebuilt = new FakeEngine();

            await ReconcileAsync(rebuilt);

            rebuilt.Deployments.Where(d => d.TenantRegistryId == tenant).Should().ContainSingle()
                .Which.DefinitionKey.Should().Be("risk_band");

            var after = await VersionAsync(versionId);

            after.StatusId.Should().Be((byte)ProcessDefinitionVersionStatus.Approved);
            after.DeploymentId.Should().NotBeNull();
            after.DeployedDate.Should().BeAfter(before.DeployedDate!.Value);
        }

        [Fact]
        public async Task AnApprovedDefinitionAlreadyInTheEngineIsLeftAloneAsync()
        {
            var (tenant, versionId) = await ApprovedDmnAsync();
            var version = await VersionAsync(versionId);
            var engine = new FakeEngine();

            engine.Listed.Add(new DeployedDefinition(version.EngineDefinitionId!, "risk_band", 1,
                $"jube-{tenant}", false, ProcessDefinitionKind.Dmn));

            await ReconcileAsync(engine);

            engine.Deployments.Where(d => d.TenantRegistryId == tenant).Should().BeEmpty();
        }

        [Fact]
        public async Task AnApprovedDefinitionThatNoLongerPassesTheGuardIsSuspendedAndNeverRunAgainAsync()
        {
            var (tenant, versionId) = await ApprovedDmnAsync();

            await using (var dbContext = fx.GetDbContext())
            {
                await dbContext.ProcessDefinitionVersion.Where(w => w.Id == versionId)
                    .Set(w => w.Content, ProcessDocuments.Process(
                        "<bpmn:scriptTask id=\"t\" scriptFormat=\"groovy\"><bpmn:script>1</bpmn:script></bpmn:scriptTask>"))
                    .UpdateAsync();
            }

            var engine = new FakeEngine();

            await ReconcileAsync(engine);

            var after = await VersionAsync(versionId);

            after.StatusId.Should().Be((byte)ProcessDefinitionVersionStatus.Suspended);
            after.DecisionReason.Should().Contain("deployment guard");
            engine.Suspended.Should().Contain($"jube-{tenant}/risk_band");
            engine.Deployments.Where(d => d.TenantRegistryId == tenant).Should().BeEmpty();

            await using var check = fx.GetDbContext();

            (await new Jube.Data.Repository.ProcessDefinitionVersionRepository(check, "t")
                .GetLatestApprovedAsync(after.ProcessDefinitionId)).Should().BeNull();
        }

        [Fact]
        public async Task AnEngineThatIsDownLeavesEveryApprovedDefinitionApprovedAsync()
        {
            var (_, versionId) = await ApprovedDmnAsync();

            await ReconcileAsync(new FakeEngine { Fail = true });

            (await VersionAsync(versionId)).StatusId.Should().Be((byte)ProcessDefinitionVersionStatus.Approved);
        }

        private async Task<ProcessDefinitionService> ServiceAsync(
            string userName, IProcessDefinitionGuard? guard = null, IProcessEngine? engine = null)
        {
            var dbContext = Track(fx.GetApplicationDbContext());

            return await ProcessDefinitionService.CreateAsync(dbContext, userName, TestLog.NoOp,
                new NullServiceChangeBus(), guard ?? new ProcessDefinitionGuard(), engine ?? new FakeEngine(),
                new ProcessTenantMapper());
        }

        private async Task<int> SeedTenantAsync()
        {
            await using var dbContext = fx.GetDbContext();

            var tenantId = await dbContext.InsertWithInt32IdentityAsync(new TenantRegistry
            {
                Name = $"{DatabaseFixture.Prefix}ProcessTenant{Guid.NewGuid():N}"[..48],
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

        private async Task<string> SeedUserAsync(int tenantId, params int[] permissions)
        {
            await using var dbContext = fx.GetDbContext();

            var suffix = Guid.NewGuid().ToString("N")[..10];
            var roleGuid = Guid.NewGuid();

            var roleId = await dbContext.InsertWithInt32IdentityAsync(new RoleRegistry
            {
                Guid = roleGuid,
                Name = $"{DatabaseFixture.Prefix}ProcessRole{suffix}",
                Active = 1,
                Locked = 0,
                Deleted = 0,
                TenantRegistryId = tenantId,
                Version = 1,
                CreatedDate = DateTime.UtcNow,
                CreatedUser = DatabaseFixture.Prefix
            });

            roleIds.Add(roleId);

            foreach (var permission in permissions)
            {
                await dbContext.InsertAsync(new RoleRegistryPermission
                {
                    Guid = Guid.NewGuid(),
                    PermissionSpecificationId = permission,
                    RoleRegistryId = roleId,
                    Active = 1,
                    Locked = 0,
                    Deleted = 0,
                    Version = 1,
                    CreatedDate = DateTime.UtcNow,
                    CreatedUser = DatabaseFixture.Prefix
                });
            }

            var userName = $"{DatabaseFixture.Prefix}ProcessUser{suffix}";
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

        private sealed class RefusesEverythingAtApprovalGuard : IProcessDefinitionGuard
        {
            public int Version => 99;

            public GuardResult Inspect(ProcessDefinitionSubmission submission)
            {
                return new GuardResult(null, [new GuardFinding("Stricter", "A later guard refuses it.")]);
            }
        }

        internal sealed class FakeEngine : IProcessEngine
        {
            private int deployments;

            public bool Fail { get; set; }
            public List<GuardedDefinition> Deployments { get; } = [];
            public List<string> Suspended { get; } = [];
            public List<DeployedDefinition> Listed { get; } = [];

            public Task<DeploymentResult> DeployAsync(GuardedDefinition definition, CancellationToken token = default)
            {
                if (Fail)
                {
                    throw new ProcessEngineUnavailableException("The engine is down.");
                }

                Deployments.Add(definition);
                var number = Interlocked.Increment(ref deployments);

                return Task.FromResult(new DeploymentResult($"dep-{number}",
                [
                    new DeployedDefinition($"{definition.DefinitionKey}:1:fake", definition.DefinitionKey, 1,
                        $"jube-{definition.TenantRegistryId}", false, definition.Kind)
                ]));
            }

            public Task SuspendDefinitionAsync(string tenantId, string key, CancellationToken token = default)
            {
                Suspended.Add(tenantId + "/" + key);

                return Task.CompletedTask;
            }

            public Task<EngineHealth> CheckHealthAsync(CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<DeployedDefinition>> ListDefinitionsAsync(
                string tenantId, string? key, CancellationToken token = default)
            {
                if (Fail)
                {
                    throw new ProcessEngineUnavailableException("The engine is down.");
                }

                return Task.FromResult<IReadOnlyList<DeployedDefinition>>(
                    [.. Listed.Where(d => d.TenantId == tenantId && (key is null || d.Key == key))]);
            }

            public Task<string> GetDefinitionXmlAsync(string definitionId, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<ProcessInstanceRef> StartAsync(StartProcessRequest request, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<bool> CorrelateMessageAsync(string tenantId, string messageName, string businessKey,
                IReadOnlyDictionary<string, ProcessVariable>? variables, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<ProcessInstanceSummary>> FindInstancesAsync(string tenantId, string? businessKey,
                string? definitionKey, int maxResults, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<ActivityHistoryItem>> GetActivityHistoryAsync(
                string processInstanceId, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<ProcessIncident>> GetIncidentsAsync(
                string processInstanceId, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyDictionary<string, ProcessVariable>> GetVariablesAsync(
                string processInstanceId, int maxResults, CancellationToken token = default)
            {
                return Task.FromResult<IReadOnlyDictionary<string, ProcessVariable>>(
                    new Dictionary<string, ProcessVariable>());
            }

            public Task<EngineLoad> GetLoadAsync(
                string tenantId, IReadOnlyCollection<string> topics, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task SetExternalTaskRetriesAsync(string externalTaskId, int retries, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<ProcessTask>> ListTasksAsync(string tenantId,
                IReadOnlyCollection<string> candidateGroups, string? businessKey, int maxResults,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<ProcessTask>> ListOpenTasksAsync(string tenantId, string businessKey,
                int maxResults, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<ProcessTask>> ListAssignedTasksAsync(string tenantId,
                IReadOnlyCollection<string> assignees, int maxResults, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task ClaimTaskAsync(string taskId, string userId, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task UnclaimTaskAsync(string taskId, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<int> EraseInstancesAsync(string tenantId, IReadOnlyCollection<string> processInstanceIds,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task CancelInstanceAsync(string processInstanceId, string reason, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task CompleteTaskAsync(string taskId, IReadOnlyDictionary<string, ProcessVariable>? variables,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<IReadOnlyDictionary<string, ProcessVariable>>> EvaluateDecisionAsync(
                string tenantId, string decisionKey, IReadOnlyDictionary<string, ProcessVariable> variables,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task<IReadOnlyList<DecisionEvaluation>> ListDecisionHistoryAsync(
                string? tenantId, string? decisionKey, DateTimeOffset? evaluatedAfter, int maxResults,
                CancellationToken token = default)
            {
                throw new NotSupportedException();
            }

            public Task DeleteDecisionHistoryAsync(string decisionInstanceId, CancellationToken token = default)
            {
                throw new NotSupportedException();
            }
        }
    }
}
