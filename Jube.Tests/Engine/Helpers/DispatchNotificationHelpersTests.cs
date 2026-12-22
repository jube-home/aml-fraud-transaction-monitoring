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
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.Helpers;
using Jube.Test.Engine.Helpers.Models;
using Jube.Test.Infrastructure;
using Jube.TaskCancellation;
using Xunit;

namespace Jube.Test.Engine.Helpers
{
    [Trait("Category", "Unit")]
    [Collection("DispatchNotificationHelpers")]
    public sealed class DispatchNotificationHelpersTests : IDisposable
    {
        private readonly HttpClient original = DispatchNotificationHelpers.HttpClient;

        public void Dispose()
        {
            DispatchNotificationHelpers.HttpClient = original;
        }

        private static Context NewContext()
        {
            var context = new Context
            {
                Services =
                {
                    Log = new TestLog(),
                    DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ClickatellAPIKey"] = "key"
                    }),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider())
                }
            };

            return context;
        }

        private static Notification Sms()
        {
            return new Notification
            {
                NotificationTypeId = 2,
                NotificationDestination = "+441234567890",
                NotificationSubject = "s",
                NotificationBody = "b"
            };
        }

        [Fact]
        public async Task AMessageThatTimesOutIsReportedAsFailedAndDoesNotEndTheRelayAsync()
        {
            DispatchNotificationHelpers.HttpClient = new HttpClient(new DispatchNotificationHelpersThrowingHandler(
                new TaskCanceledException("The request was canceled due to the configured HttpClient.Timeout.")));
            var failures = new List<Exception>();

            var act = () => DispatchNotificationHelpers.DispatchNotificationAsync(NewContext(), Sms(), failures.Add,
                token: CancellationToken.None);

            await act.Should().NotThrowAsync();
            failures.Should().ContainSingle().Which.Should().BeOfType<TaskCanceledException>();
        }

        [Fact]
        public async Task AStopRequestedWhileAMessageIsInFlightStillEndsTheRelayAsync()
        {
            DispatchNotificationHelpers.HttpClient = new HttpClient(new DispatchNotificationHelpersThrowingHandler(
                new TaskCanceledException()));
            using var stop = new CancellationTokenSource();
            await stop.CancelAsync();
            var failures = new List<Exception>();

            var act = () => DispatchNotificationHelpers.DispatchNotificationAsync(NewContext(), Sms(),
                // ReSharper disable once AccessToDisposedClosure
                failures.Add, token: stop.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            failures.Should().BeEmpty();
        }
    }
}