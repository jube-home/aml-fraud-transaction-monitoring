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
using FluentAssertions;
using Jube.Case;
using Jube.Data.Poco;
using Jube.Service.Query.PaymentHold;
using Xunit;

namespace Jube.Test.Service.Query.PaymentHold
{
    [Trait("Category", "Unit")]
    public sealed class HoldNotificationTests
    {
        private static readonly Dictionary<string, string?> values = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Payload.Email"] = "payer@example.com",
            ["Payload.Many"] = "payer@example.com,other@example.com",
            ["Payload.Phone"] = "+44 7700 900123",
            ["Payload.Name"] = "<b>Sam</b>",
            ["Hold.Name"] = "Level 4",
            ["Decision.Action"] = "release",
            ["Decision.Reason"] = "internal suspicion",
            ["Decision.User"] = "analyst"
        };

        private static EntityAnalysisModelReleaseHook Hook(string destination = "[@Payload.Email@]",
            byte enabled = 1, byte type = 1)
        {
            return new EntityAnalysisModelReleaseHook
            {
                EnableNotification = enabled,
                NotificationTypeId = type,
                NotificationDestination = destination,
                ReleaseNotificationSubject = "Sent\r\nBcc: x@example.com",
                ReleaseNotificationBody =
                    "Dear [@Payload.Name@] [@Decision.Action@] [@Decision.Reason@][@Decision.User@]"
            };
        }

        [Fact]
        public void AReleaseMessageIsComposedWithEncodedTokensAndWithoutTheReasonOrTheUser()
        {
            var message = HoldNotificationComposer.Compose(Hook(), true, values)!;

            message.Destination.Should().Be("payer@example.com");
            message.Subject.Should().NotContain("\n");
            message.Body.Should().Contain("&lt;b&gt;Sam&lt;/b&gt;").And.Contain("release")
                .And.NotContain("internal suspicion").And.NotContain("analyst");
        }

        [Fact]
        public void NothingIsComposedWhenTheNotificationIsOffOrTheActionHasNoBody()
        {
            HoldNotificationComposer.Compose(Hook(enabled: 0), true, values).Should().BeNull();
            HoldNotificationComposer.Compose(Hook(), false, values).Should().BeNull();
        }

        [Fact]
        public void ARefusalSendsTheRefusalBody()
        {
            var hook = Hook(type: 2, destination: "[@Payload.Phone@]");
            hook.RefuseNotificationBody = "Not sent: [@Hold.Name@]";

            var message = HoldNotificationComposer.Compose(hook, false, values)!;

            message.Destination.Should().Be("+44 7700 900123");
            message.Body.Should().Be("Not sent: Level 4");
        }

        [Theory]
        [InlineData("[@Payload.Many@]")]
        [InlineData("[@Payload.Missing@]")]
        [InlineData("[@Decision.Reason@]")]
        [InlineData("[@Payload.Name@]@example.com")]
        public void APayloadValueCannotAddOrAlterRecipients(string destination)
        {
            HoldNotificationComposer.Compose(Hook(destination), true, values)!.Destination.Should().BeNull();
        }

        [Theory]
        [InlineData("ops@example.com,[@Payload.Email@]", false, true)]
        [InlineData("+44 7700 900123", true, true)]
        [InlineData("+44 7700 900123,[@Payload.Phone@]", true, false)]
        [InlineData("", false, false)]
        [InlineData("not an address", false, false)]
        [InlineData("[@Hold.Name@]", false, false)]
        public void OnlyAddressesAndWholePayloadTokensAreAValidDestination(string destination, bool sms, bool valid)
        {
            HoldNotificationDestination.IsValidTemplate(destination, sms).Should().Be(valid);
        }
    }
}