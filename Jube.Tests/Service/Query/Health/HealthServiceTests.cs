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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Dto.Query.Health;
using Jube.Resources;
using Jube.Service.Exceptions.Query.Health;
using Jube.Service.Query.Health;
using Jube.Service.Query.Health.Models;
using Jube.Service.Reactivity;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB.Async;
using Microsoft.Extensions.Localization;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Jube.Test.Service.Query.Health
{
    [Trait("Category", "Service")]
    [Collection("Database")]
    public sealed class HealthServiceTests(DatabaseFixture fx)
    {
        private static readonly ResourceManagerStringLocalizerFactory localizers =
            new(Options.Create(new LocalizationOptions()),
                NullLoggerFactory.Instance);

        private HealthGate Gate(HealthOptions? options = null)
        {
            return new HealthGate(options ?? HealthOptions.Default with { Cache = TimeSpan.Zero },
                fx.GetDbContext, TestLog.NoOp, CancellationToken.None,
                [new ProbeCheckSource("Service"), new ProbeCheckSource("Slow", delay: TimeSpan.FromSeconds(2))]);
        }

        [Fact]
        public async Task OnlyTheLandlordMayReadTheHealthThroughTheToolAsync()
        {
            using var gate = Gate();
            await using var dbContext = fx.GetDbContext();

            // ReSharper disable once AccessToDisposedClosure
            var anonymous = () => HealthService.CreateAsync(dbContext, null, TestLog.NoOp, localizers,
                // ReSharper disable once AccessToDisposedClosure
                new NullServiceChangeBus(), gate);

            await anonymous.Should().ThrowAsync<NotAuthenticatedException>();

            var tenantUser = await HealthService.CreateAsync(dbContext, fx.Seed.UserWithPermission, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), gate);

            await ((Func<Task>)(() => tenantUser.GetAsync(null))).Should().ThrowAsync<ForbiddenException>();

            var landlord = await HealthService.CreateAsync(dbContext, fx.Seed.LandlordUser, TestLog.NoOp,
                localizers, new NullServiceChangeBus(), gate);

            var result = await landlord.GetAsync(new HealthRequestDto { WindowMinutes = 2 });

            result.Breach.Should().BeTrue();
            result.Checks.Should().Contain(c => c.Check == "Service.Value" && c.Subject == "probe");
            (result.WindowToDate - result.WindowFromDate).Should().Be(TimeSpan.FromMinutes(2));

            HealthService.RequiresLandlord.Should().BeTrue();
            HealthService.RequiredPermissions.Should().BeEmpty();
        }

        [Fact]
        public async Task AnInvalidRequestIsRefusedBeforeAnythingIsReadAsync()
        {
            using var gate = Gate();
            var strings = localizers.Create(typeof(HealthResources));

            foreach (var request in new[]
                     {
                         new HealthRequestDto { WindowMinutes = 0 }, new HealthRequestDto { WindowMinutes = 61 },
                         new HealthRequestDto { Family = [99] }, new HealthRequestDto { Family = [1, 1] }
                     })
            {
                // ReSharper disable once AccessToDisposedClosure
                var act = () => HealthService.EvaluateAsync(gate, request, strings, true, CancellationToken.None);

                await act.Should().ThrowAsync<DtoValidationException>();
            }
        }

        [Fact]
        public async Task SubjectsAreWithheldWhenTheNodeDoesNotReportThemAndNothingIsKeptAsync()
        {
            using var gate = Gate();
            var strings = localizers.Create(typeof(HealthResources));

            await using var dbContext = fx.GetDbContext();
            var instancesBefore = await dbContext.FirstResponderInstance.CountAsync();

            var result = await HealthService.EvaluateAsync(gate, null, strings, false, CancellationToken.None);

            result.Checks.Should().NotBeEmpty().And.OnlyContain(c => c.Subject == null);
            (await dbContext.FirstResponderInstance.CountAsync()).Should().Be(instancesBefore);
        }

        [Fact]
        public async Task ABusyGateIsRefusedWithARetryAsync()
        {
            using var gate = Gate(HealthOptions.Default with
            {
                Cache = TimeSpan.Zero, MaxConcurrentRequests = 1, GateWait = TimeSpan.FromMilliseconds(100)
            });

            var strings = localizers.Create(typeof(HealthResources));
            var first = HealthService.EvaluateAsync(gate, null, strings, true, CancellationToken.None);

            await Task.Delay(100);

            // ReSharper disable once AccessToDisposedClosure
            var busy = () => HealthService.EvaluateAsync(gate, new HealthRequestDto { WindowMinutes = 9 }, strings,
                true, CancellationToken.None);

            (await busy.Should().ThrowAsync<BusyException>()).Which.RetryAfter.Should().Be(HealthGate.RetryAfter);
            (await first).Checks.Should().NotBeEmpty();
        }
    }
}