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
using Jube.Data.Poco;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Service.Query.PaymentHold;
using Newtonsoft.Json.Linq;
using Xunit;
using CaseRow = Jube.Data.Poco.Case;

namespace Jube.Test.Service.Query.PaymentHold
{
    [Trait("Category", "Unit")]
    public sealed class PaymentHoldHelperTests
    {
        private static ResponseHold Hold(ResponseHoldState state, int? requestId = null)
        {
            return new ResponseHold
            {
                StateId = (int)state,
                Decision = requestId == null ? null : new ResponseHoldDecision { RequestId = requestId }
            };
        }

        [Theory]
        [InlineData(ResponseHoldState.Held, null, false, false, HoldDecisionRequestStatus.AwaitingApproval)]
        [InlineData(ResponseHoldState.Held, null, true, false, HoldDecisionRequestStatus.Rejected)]
        [InlineData(ResponseHoldState.Held, null, false, true, HoldDecisionRequestStatus.ApprovedNotApplied)]
        [InlineData(ResponseHoldState.Released, 5, false, true, HoldDecisionRequestStatus.Applied)]
        [InlineData(ResponseHoldState.Refused, 5, false, true, HoldDecisionRequestStatus.Applied)]
        [InlineData(ResponseHoldState.Released, null, false, true, HoldDecisionRequestStatus.Overtaken)]
        [InlineData(ResponseHoldState.Released, 6, false, false, HoldDecisionRequestStatus.Overtaken)]
        public void TheStatusOfARequestIsReadFromTheHoldAndItsApprovals(ResponseHoldState state, int? decidedBy,
            bool rejected, bool approved, HoldDecisionRequestStatus expected)
        {
            HoldDecisionStatusResolver.Resolve(5, Hold(state, decidedBy), rejected, approved).Should().Be(expected);
        }

        [Fact]
        public void ARequestOnATransactionThatNoLongerCarriesAHoldIsOvertaken()
        {
            HoldDecisionStatusResolver.Resolve(5, null, false, true).Should().Be(HoldDecisionRequestStatus.Overtaken);
        }

        [Fact]
        public void TheHookThatNamesThePayloadValueIsChosenBeforeTheCatchAll()
        {
            var catchAll = new EntityAnalysisModelReleaseHook { Id = 1 };
            var cards = new EntityAnalysisModelReleaseHook { Id = 2, SourceField = "ChannelId", SourceValue = "cards" };
            var payload = PaymentHoldHooks.PayloadOf("""{"payload":{"ChannelId":"Cards","Empty":null}}""");

            PaymentHoldHooks.Select([catchAll, cards], payload).Should().BeSameAs(cards);
            PaymentHoldHooks.Select([cards, catchAll], new Dictionary<string, string?>()).Should().BeSameAs(catchAll);
            PaymentHoldHooks.Select([cards], new Dictionary<string, string?>()).Should().BeNull();
            payload["Payload.Empty"].Should().BeNull();
        }

        [Fact]
        public void WithNoCaseTheDefaultBodyNamesThePaymentHoldAndCarriesNoCaseMember()
        {
            var entry = Guid.NewGuid();
            var body = JObject.Parse(
                PaymentHoldHookBody.Default("release", entry, null, "Level 4", 4, " why ", "maker"));

            body["source"]!.ToString().Should().Be("paymentHold");
            body["entityAnalysisModelInstanceEntryGuid"]!.ToString().Should().Be(entry.ToString());
            body["reason"]!.ToString().Should().Be("why");
            body["user"]!.ToString().Should().Be("maker");
            body.ContainsKey("caseId").Should().BeFalse();
            body.ContainsKey("caseKey").Should().BeFalse();
            body.ContainsKey("caseKeyValue").Should().BeFalse();
        }

        [Fact]
        public void WithACaseTheDefaultBodyIsUnchanged()
        {
            var existingCase = new CaseRow { Id = 9, CaseKey = "AccountId", CaseKeyValue = "A1" };
            var body = JObject.Parse(PaymentHoldHookBody.Default("refuse", Guid.NewGuid(), existingCase, "R", 4,
                "why", "u"));

            body["source"]!.ToString().Should().Be("caseHold");
            body["caseId"]!.Value<int>().Should().Be(9);
            body["caseKeyValue"]!.ToString().Should().Be("A1");
        }
    }
}