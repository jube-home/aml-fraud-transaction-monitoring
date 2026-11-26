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
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Data.Poco;
using Jube.Dto.Options;
using Jube.Dto.Repository.CaseDecisionRequest;
using Jube.Dto.Repository.ProcessBinding;
using Jube.Dto.Repository.ProcessHook;
using Jube.Process;
using Jube.Process.Abstractions;
using Jube.Process.Abstractions.Models;
using Jube.Service.Exceptions.Repository.Case;
using Jube.Service.Process;
using Jube.Service.Reactivity;
using Jube.Service.Repository.CaseDecisionRequest;
using Jube.Service.Repository.ProcessHook;
using Jube.Service.Repository.ProcessInstance;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Newtonsoft.Json.Linq;
using Xunit;
using ForbiddenException = Jube.Service.Exceptions.Repository.Process.ForbiddenException;
using DtoValidationException = Jube.Service.Exceptions.Repository.Process.DtoValidationException;
using ConflictException = Jube.Service.Exceptions.Repository.Process.ConflictException;

namespace Jube.Test.Process
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class ProcessHookDescriptionTests(DatabaseFixture fx) : GovernedDecisionTestBase(fx)
    {
        private static ProcessHookDto Hook(string? description) => new()
        {
            Name = $"describe{Guid.NewGuid():N}"[..20],
            Description = description,
            EventKind = (int)ProcessEventKind.CaseCreated,
            Mode = 1,
            DefinitionKey = ProcessKey
        };

        private Task<ProcessHookService> HooksAsync(string administrator)
        {
            return ProcessHookService.CreateAsync(Track(Fixture.GetApplicationDbContext()), administrator,
                TestLog.NoOp, localizers, new NullServiceChangeBus());
        }

        [Fact]
        public async Task DescriptionRoundTripsThroughSaveGetListAndUpdateAsync()
        {
            var world = await SeedAsync(bind: false);
            var hooks = await HooksAsync(world.Administrator);

            var saved = await hooks.SaveAsync(Hook("Starts the review process for every new case."));

            saved.Description.Should().Be("Starts the review process for every new case.");
            (await hooks.GetAsync(saved.Id)).Description.Should().Be("Starts the review process for every new case.");
            (await hooks.ListAsync()).Single(w => w.Id == saved.Id).Description.Should()
                .Be("Starts the review process for every new case.");

            saved.Description = "Second description.";
            (await hooks.SaveAsync(saved)).Description.Should().Be("Second description.");

            await using var dbContext = Fixture.GetDbContext();
            (await dbContext.ProcessHook.Where(w => w.Id == saved.Id).Select(s => s.Description).SingleAsync())
                .Should().Be("Second description.");
        }

        [Fact]
        public async Task ADescriptionOfFiveHundredAndOneCharactersIsRefusedAsync()
        {
            var world = await SeedAsync(bind: false);
            var hooks = await HooksAsync(world.Administrator);

            (await hooks.SaveAsync(Hook(new string('d', 500)))).Description!.Length.Should().Be(500);

            (await Record.ExceptionAsync(() => hooks.SaveAsync(Hook(new string('d', 501)))))
                .Should().BeOfType<DtoValidationException>().Which.Message.Should().Contain("500 characters or fewer");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        public async Task AnEmptyOrNullDescriptionIsAcceptedAsync(string? description)
        {
            var world = await SeedAsync(bind: false);
            var hooks = await HooksAsync(world.Administrator);

            (await hooks.SaveAsync(Hook(description))).Description.Should().BeNull();
        }
    }
}
