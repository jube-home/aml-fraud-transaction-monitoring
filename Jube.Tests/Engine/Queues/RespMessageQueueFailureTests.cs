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
using System.Net;
using System.Net.Http;
using System.Net.Mail;
using FluentAssertions;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Models;
using Xunit;

namespace Jube.Test.Engine.Queues
{
    [Trait("Category", "Unit")]
    public sealed class RespMessageQueueFailureTests
    {
        [Theory]
        [InlineData(SmtpStatusCode.MailboxUnavailable)]
        [InlineData(SmtpStatusCode.UserNotLocalTryAlternatePath)]
        [InlineData(SmtpStatusCode.ExceededStorageAllocation)]
        [InlineData(SmtpStatusCode.MailboxNameNotAllowed)]
        [InlineData(SmtpStatusCode.TransactionFailed)]
        public void APermanentSmtpRejectionIsADestinationRejection(SmtpStatusCode status)
        {
            var failure = new SmtpException(status);

            RespMessageQueueFailure.Reason(failure).Should().Be(RespMessageQueueDeadLetterReason.DestinationRejected);
            RespMessageQueueFailure.Reason(new InvalidOperationException("sending", failure)).Should()
                .Be(RespMessageQueueDeadLetterReason.DestinationRejected);
        }

        [Theory]
        [InlineData(SmtpStatusCode.MailboxBusy)]
        [InlineData(SmtpStatusCode.ServiceNotAvailable)]
        [InlineData(SmtpStatusCode.InsufficientStorage)]
        [InlineData(SmtpStatusCode.LocalErrorInProcessing)]
        [InlineData(SmtpStatusCode.GeneralFailure)]
        public void ATemporarySmtpFailureIsRetried(SmtpStatusCode status)
        {
            RespMessageQueueFailure.Reason(new SmtpException(status)).Should().BeNull();
        }

        [Theory]
        [InlineData(HttpStatusCode.BadRequest)]
        [InlineData(HttpStatusCode.Unauthorized)]
        [InlineData(HttpStatusCode.Forbidden)]
        [InlineData(HttpStatusCode.NotFound)]
        public void APermanentSmsGatewayRejectionIsADestinationRejection(HttpStatusCode status)
        {
            var failure = new HttpRequestException("rejected", null, status);

            RespMessageQueueFailure.Reason(failure).Should().Be(RespMessageQueueDeadLetterReason.DestinationRejected);
        }

        [Theory]
        [InlineData(HttpStatusCode.RequestTimeout)]
        [InlineData(HttpStatusCode.TooManyRequests)]
        [InlineData(HttpStatusCode.InternalServerError)]
        [InlineData(HttpStatusCode.ServiceUnavailable)]
        public void ATemporarySmsGatewayFailureIsRetried(HttpStatusCode status)
        {
            RespMessageQueueFailure.Reason(new HttpRequestException("failed", null, status)).Should().BeNull();
        }

        [Fact]
        public void AnSmsGatewayThatCannotBeReachedIsRetried()
        {
            RespMessageQueueFailure.Reason(new HttpRequestException("unreachable")).Should().BeNull();
        }
    }
}
