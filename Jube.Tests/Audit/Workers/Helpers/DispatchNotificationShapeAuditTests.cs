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
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Engine.BackgroundTasks.Context;
using Jube.Engine.EntityAnalysisModelInvoke.Models;
using Jube.Engine.Helpers;
using Jube.TaskCancellation;
using Jube.Test.Audit.Workers.Support;
using Jube.Test.Infrastructure;
using Xunit;

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Unit")]
    [Collection("DispatchNotificationHelpers")]
    public sealed class DispatchNotificationShapeAuditTests : IDisposable
    {
        private readonly HttpClient original = DispatchNotificationHelpers.HttpClient;

        public void Dispose()
        {
            DispatchNotificationHelpers.HttpClient = original;
        }

        private static Context NewContext(TestLog log)
        {
            var context = new Context
            {
                Services =
                {
                    Log = log,
                    DynamicEnvironment = TestDynamicEnvironment.Create(new Dictionary<string, string>
                    {
                        ["ClickatellAPIKey"] = "k1"
                    }),
                    TaskCoordinator = new TaskCoordinator(new CancellationTokenProvider())
                }
            };

            return context;
        }

        private static Notification Sms(int typeId = 2, string body = "Alert: £5 & more")
        {
            return new Notification
            {
                NotificationTypeId = typeId,
                NotificationDestination = "+44 7700 900123",
                NotificationBody = body,
                EntityAnalysisModelInstanceEntryGuid = null
            };
        }

        [Fact]
        public async Task ASmsIsSentAsOneClickatellGetWithTheDestinationStrippedAndTheBodyEncodedAsync()
        {
            var handler = new WorkersRecordingHttpHandler(HttpStatusCode.OK);
            DispatchNotificationHelpers.HttpClient = new HttpClient(handler);
            var failures = new List<Exception>();

            await DispatchNotificationHelpers.DispatchNotificationAsync(NewContext(new TestLog()), Sms(), failures.Add,
                token: CancellationToken.None);

            var request = handler.Requests.Should().ContainSingle().Subject;
            request.Method.Should().Be(HttpMethod.Get);
            request.RequestUri!.AbsoluteUri.Should().Be(
                "https://platform.clickatell.com/messages/http/send?apiKey=k1&to=447700900123&content=" +
                "Alert%3a+%C2%A35+%26+more");
            failures.Should().BeEmpty();
        }

        [Theory]
        [InlineData(0)]
        [InlineData(2)]
        [InlineData(3)]
        [InlineData(99)]
        public async Task EveryNotificationTypeOtherThanEmailGoesToClickatellAsync(int typeId)
        {
            var handler = new WorkersRecordingHttpHandler(HttpStatusCode.OK);
            DispatchNotificationHelpers.HttpClient = new HttpClient(handler);

            await DispatchNotificationHelpers.DispatchNotificationAsync(NewContext(new TestLog()), Sms(typeId),
                token: CancellationToken.None);

            handler.Requests.Should().ContainSingle().Which.RequestUri!.Host.Should()
                .Be("platform.clickatell.com");
        }

        [Fact]
        public async Task AClickatellServerErrorIsLoggedAndSwallowedAsync()
        {
            var handler = new WorkersRecordingHttpHandler(HttpStatusCode.InternalServerError);
            DispatchNotificationHelpers.HttpClient = new HttpClient(handler);
            var log = new TestLog();

            var act = () => DispatchNotificationHelpers.DispatchNotificationAsync(NewContext(log), Sms(),
                token: CancellationToken.None);

            await act.Should().NotThrowAsync();
            log.Entries.Where(e => e.Level == "ERROR").Should().ContainSingle().Which.Message.Should()
                .Contain("Failed to send Clickatell message to 447700900123");
        }

        [Fact]
        public async Task AClickatellTransportFailureIsLoggedAndSwallowedAsync()
        {
            var handler = new WorkersRecordingHttpHandler(HttpStatusCode.OK, new HttpRequestException("down"));
            DispatchNotificationHelpers.HttpClient = new HttpClient(handler);
            var log = new TestLog();

            var act = () => DispatchNotificationHelpers.DispatchNotificationAsync(NewContext(log), Sms(),
                token: CancellationToken.None);

            await act.Should().NotThrowAsync();
            log.Entries.Where(e => e.Level == "ERROR").Should().ContainSingle().Which.Message.Should()
                .Contain("Failed to send Clickatell message to 447700900123");
        }

        [Fact]
        public async Task ACancellationWhileSendingPropagatesAndIsNotLoggedAsAnErrorAsync()
        {
            var handler = new WorkersRecordingHttpHandler(HttpStatusCode.OK, new OperationCanceledException());
            DispatchNotificationHelpers.HttpClient = new HttpClient(handler);
            var log = new TestLog();
            using var stop = new CancellationTokenSource();
            await stop.CancelAsync();

            // ReSharper disable once AccessToDisposedClosure
            var act = () =>
                DispatchNotificationHelpers.DispatchNotificationAsync(NewContext(log), Sms(), token: stop.Token);

            await act.Should().ThrowAsync<OperationCanceledException>();
            log.Entries.Where(e => e.Level == "ERROR").Should().BeEmpty();
        }
    }
}