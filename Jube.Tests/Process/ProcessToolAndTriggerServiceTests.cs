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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Options;
using Jube.Dto.Repository.ProcessTrigger;
using Jube.Service.Exceptions.Repository.Process;
using Jube.Service.Process.Tools;
using Jube.Service.Reactivity;
using Jube.Service.Repository.ProcessTool;
using Jube.Service.Repository.ProcessTrigger;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using Xunit;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessToolAndTriggerServiceTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private Task<ProcessToolService> ToolsAsync(string? user)
        {
            return ProcessToolService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus());
        }

        private Task<ProcessTriggerService> TriggersAsync(string? user)
        {
            return ProcessTriggerService.CreateAsync(Track(Fixture.GetApplicationDbContext()), user, TestLog.NoOp,
                localizers, new NullServiceChangeBus());
        }

        [Fact]
        public async Task TheCatalogueNeedsThePermissionToAuthorProcessesAndListsEveryOfferedToolAsync()
        {
            var world = await SeedAsync(false);
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81);

            var list = await (await ToolsAsync(author)).ListAsync();

            list.Select(t => t.Name).Should().BeEquivalentTo(ProcessToolRegistry.Default.Entries.Select(e => e.Name));
            list.Should().OnlyContain(t =>
                t.KindId == (int)ProcessToolAccess.Read || t.KindId == (int)ProcessToolAccess.Write);
            list.Should().Contain(t =>
                t.Name == "CaseNoteInsert" && t.KindId == (int)ProcessToolAccess.Write && t.Group == "Notes");
            list.Should().Contain(t => t.Name == "NotifyEmail" && t.Group == "Notifications");
            list.Select(t => t.Group).Distinct().Should().OnlyContain(g => ProcessToolGroups.Order.Contains(g));

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await ToolsAsync(world.NoPermission)).ListAsync());

            await Assert.ThrowsAsync<NotAuthenticatedException>(async () => await ToolsAsync(null));
        }

        [Fact]
        public async Task TriggersListTheHooksAndBindingsOfOneProcessAndNoOtherAsync()
        {
            var world = await SeedAsync();
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81, 85);

            var service = await TriggersAsync(author);

            var seeded = await service.ListAsync(ProcessKey);

            seeded.Should().Contain(t => t.KindId == (int)ProcessTriggerKind.Binding);
            (await service.ListAsync("another-process")).Should().BeEmpty();

            var added = await service.AddHookAsync(new ProcessTriggerRequestDto(ProcessKey, 3, world.WorkflowId, 1,
                null));

            added.DefinitionKey.Should().Be(ProcessKey);
            added.EventKind.Should().Be(3);
            added.Name.Should().Contain(ProcessKey);

            var listed = await service.ListAsync(ProcessKey);

            listed.Should().Contain(t => t.KindId == (int)ProcessTriggerKind.Hook && t.Id == added.Id &&
                                         t.EventKindId == 3
                                         && t.Summary.Contains("Starts a new instance"));
        }

        [Fact]
        public async Task AddingAHookGoesThroughTheHookServicesValidationAndPermissionAsync()
        {
            var world = await SeedAsync();
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81, 85);
            var (viewer, _) = await SeedUserAsync(world.Tenant, null, 81);

            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await (await TriggersAsync(author)).AddHookAsync(
                    new ProcessTriggerRequestDto(ProcessKey, 9999, world.WorkflowId, 1, null)));

            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await (await TriggersAsync(author)).AddHookAsync(
                    new ProcessTriggerRequestDto(ProcessKey, 3, world.WorkflowId, 2, null)));

            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await (await TriggersAsync(author)).AddHookAsync(
                    new ProcessTriggerRequestDto("no-such-process", 3, world.WorkflowId, 1, null)));

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await TriggersAsync(viewer)).AddHookAsync(
                    new ProcessTriggerRequestDto(ProcessKey, 3, world.WorkflowId, 1, null)));

            await Assert.ThrowsAsync<ForbiddenException>(async () =>
                await (await TriggersAsync(world.NoPermission)).ListAsync(ProcessKey));

            await Assert.ThrowsAsync<DtoValidationException>(async () =>
                await (await TriggersAsync(author)).ListAsync(string.Empty));
        }

        [Fact]
        public async Task AMessageHookNamesTheMessageAndReportsItInItsSummaryAsync()
        {
            var world = await SeedAsync();
            var (author, _) = await SeedUserAsync(world.Tenant, null, 81, 85);

            var service = await TriggersAsync(author);

            var added = await service.AddHookAsync(new ProcessTriggerRequestDto(ProcessKey, 4, world.WorkflowId, 2,
                "info-in"));

            added.MessageName.Should().Be("info-in");

            (await service.ListAsync(ProcessKey)).Should()
                .Contain(t => t.Id == added.Id && t.Summary.Contains("'info-in'"));
        }
    }
}