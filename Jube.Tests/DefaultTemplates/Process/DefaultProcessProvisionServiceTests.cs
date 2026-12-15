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
using Jube.Service.Agent.ServiceToolCatalogue;
using Jube.Service.Exceptions.Repository.DefaultProvision;
using Jube.Test.DefaultTemplates.Process.Support;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.DefaultTemplates.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class DefaultProcessProvisionServiceTests(DatabaseFixture fx) : IAsyncLifetime
    {
        private const int Area = 2;

        private DefaultProcessScenario scenario = null!;

        public async Task InitializeAsync()
        {
            scenario = await DefaultProcessScenario.CreateAsync(fx);
            await scenario.GrantAsync(scenario.A);
            await scenario.GrantAsync(scenario.B);
        }

        public async Task DisposeAsync()
        {
            await scenario.DisposeAsync();
        }

        [Fact]
        public async Task ProvisionCopiesEveryTemplateOnceAndASecondCallIsAConflictAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var result = await service.ProvisionAsync(Area);

            result.Copied.Should().Be(scenario.TemplateCount);
            result.AreaId.Should().Be(Area);
            (await scenario.LatchAsync(scenario.A.TenantId)).Should().NotBeNull();
            (await scenario.DefinitionsAsync(scenario.A.TenantId)).Count(c => c.DefaultTemplateGuid != null).Should()
                .Be(scenario.TemplateCount);

            var again = async () => await service.ProvisionAsync(Area);

            await again.Should().ThrowAsync<ConflictException>();
        }

        [Fact]
        public async Task ProvisioningOneTenantLeavesTheOtherUntouchedAsync()
        {
            await using var dbContext = fx.GetDbContext();

            await (await scenario.ServiceAsync(dbContext, scenario.A.User)).ProvisionAsync(Area);

            (await scenario.DefinitionsAsync(scenario.B.TenantId)).Count(c => c.DefaultTemplateGuid != null).Should()
                .Be(0);
            (await scenario.LatchAsync(scenario.B.TenantId)).Should().BeNull();
        }

        [Fact]
        public async Task ACallerWithoutPermissionNinetyFourIsForbiddenEvenWithTheProcessAuthoringPermissionAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var without = await scenario.ServiceAsync(dbContext, fx.Seed.UserWithoutPermission);

            var call = async () => await without.ProvisionAsync(Area);

            await call.Should().ThrowAsync<ForbiddenException>();

            await scenario.GrantAsync(scenario.A, 81);
            await scenario.ExecuteAsync(
                "DELETE FROM \"RoleRegistryPermission\" WHERE \"RoleRegistryId\" = @role AND \"PermissionSpecificationId\" = 94",
                ("role", scenario.A.RoleId));

            await using var authorContext = fx.GetDbContext();
            var author = await scenario.ServiceAsync(authorContext, scenario.A.User);

            var authorCall = async () => await author.ProvisionAsync(Area);

            await authorCall.Should().ThrowAsync<ForbiddenException>();
            (await scenario.LatchAsync(scenario.A.TenantId)).Should().BeNull();

            await scenario.GrantAsync(scenario.A);
            await using var holderContext = fx.GetDbContext();

            (await (await scenario.ServiceAsync(holderContext, scenario.A.User)).ProvisionAsync(Area)).Copied.Should()
                .Be(scenario.TemplateCount);
        }

        [Fact]
        public async Task StateCountsWhatIsPristineEditedAndRetiredAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var before = await service.StateAsync(Area);

            before.Provisioned.Should().BeFalse();
            before.TemplateCount.Should().Be(scenario.TemplateCount);
            before.MissingCount.Should().Be(scenario.TemplateCount);

            await service.ProvisionAsync(Area);

            var after = await service.StateAsync(Area);

            after.Provisioned.Should().BeTrue();
            after.PristineCount.Should().Be(scenario.TemplateCount);
            after.EditedCount.Should().Be(0);

            await scenario.ExecuteAsync("""
                                        UPDATE "ProcessDefinitionVersion" SET "StatusId" = 6
                                        WHERE "ProcessDefinitionId" = (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = 'request-information' AND "Deleted" = 0);
                                        INSERT INTO "ProcessDefinitionVersion" ("ProcessDefinitionId", "VersionNumber", "StatusId", "Content", "ContentHash", "GuardVersion",
                                            "SubmittedUser", "DecidedUser", "DecisionReason", "CreatedDate", "CreatedUser", "Deleted")
                                        SELECT d."Id", 2, 3, '<edited/>', 'edited', 1, 'priya', 'sam', 'Approved.', now() at time zone 'utc', 'priya', 0
                                        FROM "ProcessDefinition" d WHERE d."TenantRegistryId" = @tenant AND d."DefinitionKey" = 'request-information' AND d."Deleted" = 0;
                                        UPDATE "ProcessDefinitionVersion" SET "StatusId" = 5, "RetiredDate" = now() at time zone 'utc'
                                        WHERE "ProcessDefinitionId" = (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = 'triage-new-case' AND "Deleted" = 0)
                                        """, ("tenant", scenario.A.TenantId));

            var edited = await service.StateAsync(Area);

            edited.EditedCount.Should().Be(2);
            edited.PristineCount.Should().Be(scenario.TemplateCount - 2);
        }

        [Fact]
        public async Task ResetThroughTheServiceKeepsAnEditedProcessAndReportsItAsync()
        {
            await using var dbContext = fx.GetDbContext();
            var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

            var early = async () => await service.ResetAsync(Area);

            await early.Should().ThrowAsync<ConflictException>();

            await service.ProvisionAsync(Area);
            await scenario.ExecuteAsync("""
                                        UPDATE "ProcessDefinitionVersion" SET "StatusId" = 7, "DecidedUser" = 'priya', "DecisionReason" = 'Suspended.'
                                        WHERE "ProcessDefinitionId" = (SELECT "Id" FROM "ProcessDefinition" WHERE "TenantRegistryId" = @tenant AND "DefinitionKey" = 'request-information' AND "Deleted" = 0)
                                        """, ("tenant", scenario.A.TenantId));

            var result = await service.ResetAsync(Area);

            result.Kept.Should().Be(1);
            result.Replaced.Should().Be(0);
            (await scenario.LatchAsync(scenario.A.TenantId))!.Generation.Should().Be(1);
        }

        [Fact]
        public async Task AFailureInTheMiddleOfTheCopyWritesNothingTakesNoLatchAndLeaksNoDatabaseTextAsync()
        {
            var fixture = await scenario.InsertFixtureTemplateAsync("fail" + Guid.NewGuid().ToString("N")[..6]);

            await scenario.ExecuteAsync(
                "UPDATE \"DefaultProcessDefinition\" SET \"Description\" = 'zzfail' WHERE \"Key\" = @key",
                ("key", fixture.Key));
            await scenario.ExecuteAsync("""
                                        ALTER TABLE "ProcessDefinitionVersion" ADD CONSTRAINT zz_default_process_fail
                                            CHECK ("DecisionReason" IS NULL OR "DecisionReason" NOT LIKE '%zzfail%') NOT VALID
                                        """);

            try
            {
                await using var dbContext = fx.GetDbContext();
                var service = await scenario.ServiceAsync(dbContext, scenario.A.User);

                var call = async () => await service.ProvisionAsync(Area);

                var failure = await call.Should().ThrowAsync<FailedException>();

                failure.Which.Message.Should().NotContainAny("constraint", "relation", "ProcessDefinition", "SQLSTATE");
                (await scenario.LatchAsync(scenario.A.TenantId)).Should().BeNull();
                (await scenario.DefinitionsAsync(scenario.A.TenantId)).Should().BeEmpty();
            }
            finally
            {
                await scenario.ExecuteAsync(
                    "ALTER TABLE \"ProcessDefinitionVersion\" DROP CONSTRAINT IF EXISTS zz_default_process_fail");
            }
        }

        [Fact]
        public void
            TheProcessResetToolDescriptionStatesThatNothingAPersonChangedIsLostAndTheProcessToolsNameOnlyTheProcessPermissions()
        {
            var tools = ServiceToolCatalogue.All
                .Where(t => t.Name.StartsWith("DefaultProvisionProcess", StringComparison.Ordinal))
                .ToDictionary(t => t.Name);

            tools["DefaultProvisionProcessReset"].Description.Should().Contain("nothing a person changed is lost");
            tools["DefaultProvisionProcessState"].RequiredPermissions.Should().Equal(44, 81, 94);
            tools["DefaultProvisionProcessProvision"].RequiredPermissions.Should().Equal(94);
            tools["DefaultProvisionProcessReset"].RequiredPermissions.Should().Equal(94);
            tools["DefaultProvisionProcessReset"].Destructive.Should().BeTrue();
        }
    }
}