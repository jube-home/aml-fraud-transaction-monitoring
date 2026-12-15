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
using FluentAssertions;
using Jube.Engine.Helpers;
using Jube.Engine.Helpers.Exceptions;
using Jube.Engine.Helpers.Models;
using MessagePack;
using Npgsql;
using Xunit;

namespace Jube.Test.Audit.Workers.Helpers
{
    [Trait("Category", "Unit")]
    public sealed class RespMessageQueueFailureAuditTests
    {
        private static PostgresException Postgres(string state)
        {
            return new PostgresException("m", "ERROR", "ERROR", state);
        }

        [Theory]
        [InlineData(399, false)]
        [InlineData(400, true)]
        [InlineData(404, true)]
        [InlineData(407, true)]
        [InlineData(408, false)]
        [InlineData(409, true)]
        [InlineData(428, true)]
        [InlineData(429, false)]
        [InlineData(430, true)]
        [InlineData(499, true)]
        [InlineData(500, false)]
        [InlineData(503, false)]
        [InlineData(null, false)]
        public void OnlyAClientErrorOtherThanTimeoutOrTooManyRequestsIsAPermanentHttpStatus(int? status, bool expected)
        {
            RespMessageQueueFailure.IsPermanentHttpStatus(status).Should().Be(expected);
        }

        [Fact]
        public void AGoneStatusTwoLevelsDeepIsADestinationRejectionAndOneWithNoStatusIsNot()
        {
            var wrapped = new InvalidOperationException("outer",
                new InvalidOperationException("middle", new HttpRequestException("x", null, HttpStatusCode.Gone)));

            RespMessageQueueFailure.Reason(wrapped).Should().Be(RespMessageQueueDeadLetterReason.DestinationRejected);
            RespMessageQueueFailure.Reason(new HttpRequestException("x")).Should().BeNull();
        }

        [Theory]
        [InlineData("23505", RespMessageQueueDeadLetterReason.IntegrityViolation)]
        [InlineData("23502", RespMessageQueueDeadLetterReason.IntegrityViolation)]
        [InlineData("23503", RespMessageQueueDeadLetterReason.IntegrityViolation)]
        [InlineData("23514", RespMessageQueueDeadLetterReason.IntegrityViolation)]
        [InlineData("23P01", RespMessageQueueDeadLetterReason.IntegrityViolation)]
        [InlineData("22001", RespMessageQueueDeadLetterReason.DataRejected)]
        [InlineData("22003", RespMessageQueueDeadLetterReason.DataRejected)]
        [InlineData("22007", RespMessageQueueDeadLetterReason.DataRejected)]
        [InlineData("22008", RespMessageQueueDeadLetterReason.DataRejected)]
        [InlineData("22021", RespMessageQueueDeadLetterReason.DataRejected)]
        [InlineData("22P02", RespMessageQueueDeadLetterReason.DataRejected)]
        [InlineData("22P05", RespMessageQueueDeadLetterReason.DataRejected)]
        public void APostgresStateMapsToItsDeadLetterReason(string state, RespMessageQueueDeadLetterReason expected)
        {
            RespMessageQueueFailure.Reason(Postgres(state)).Should().Be(expected);
            RespMessageQueueFailure.IsPermanent(Postgres(state)).Should().BeTrue();
        }

        [Theory]
        [InlineData("40001")]
        [InlineData("57014")]
        [InlineData("08006")]
        public void ATransientPostgresStateIsNotPermanent(string state)
        {
            RespMessageQueueFailure.Reason(Postgres(state)).Should().BeNull();
            RespMessageQueueFailure.IsPermanent(Postgres(state)).Should().BeFalse();
        }

        [Fact]
        public void AnExplicitPermanentExceptionKeepsItsReasonEvenWhenItWrapsAPostgresError()
        {
            var exception = new RespMessageQueuePermanentException(RespMessageQueueDeadLetterReason.ModelRemoved,
                "gone",
                Postgres("23505"));

            RespMessageQueueFailure.Reason(exception).Should().Be(RespMessageQueueDeadLetterReason.ModelRemoved);
            RespMessageQueueFailure.SqlState(exception).Should().Be("23505");
        }

        [Fact]
        public void AMessagePackFailureIsUndeserialisableAndAPlainTimeoutIsTransient()
        {
            RespMessageQueueFailure.Reason(new MessagePackSerializationException("bad"))
                .Should().Be(RespMessageQueueDeadLetterReason.Undeserialisable);
            RespMessageQueueFailure.Reason(new TimeoutException()).Should().BeNull();
            RespMessageQueueFailure.SqlState(null).Should().BeNull();
        }
    }
}