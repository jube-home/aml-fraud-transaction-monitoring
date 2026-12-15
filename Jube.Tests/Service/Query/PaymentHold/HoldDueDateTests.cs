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
using System.Linq;
using FluentAssertions;
using Jube.Data.Helpers;
using Jube.Data.Query.GetFirstResponderOverdueHoldObservationsQuery;
using Jube.Dto.EntityAnalysisModelResponseElevationRange;
using Jube.Dto.Hold;
using Jube.Dto.Options;
using Jube.Service.EntityAnalysisModelResponseElevationRange;
using Jube.Service.Query.FirstResponder.Sources;
using Newtonsoft.Json.Linq;
using Xunit;

namespace Jube.Test.Service.Query.PaymentHold
{
    [Trait("Category", "Unit")]
    public sealed class HoldDueDateTests
    {
        private static readonly DateTime stamped = new(2026, 1, 1, 10, 0, 0, DateTimeKind.Utc);

        [Theory]
        [InlineData(null)]
        [InlineData(0)]
        [InlineData(-1)]
        [InlineData(8761)]
        public void NoDueDateIsStampedWithoutAPeriodInRange(int? hours)
        {
            HoldDueDate.From(stamped, hours).Should().BeNull();
        }

        [Fact]
        public void TheDueDateIsTheStampPlusThePeriodAndSurvivesTheArchiveJson()
        {
            var due = HoldDueDate.From(stamped, 96);
            var hold = new ResponseHold { StateId = (int)ResponseHoldState.Held, DueDate = due };

            due.Should().Be(stamped.AddDays(4));

            var json = ResponseHoldJson.Write("{}", hold);

            JObject.Parse(json)["hold"]!["dueDate"].Should().NotBeNull();
            ResponseHoldJson.Read(json).DueDate.Should().Be(due);
        }

        [Theory]
        [InlineData(ResponseHoldState.Held, -1, true)]
        [InlineData(ResponseHoldState.Held, 1, false)]
        [InlineData(ResponseHoldState.Released, -1, false)]
        [InlineData(ResponseHoldState.Declined, -1, false)]
        public void OnlyAHeldPaymentPastItsDueDateIsOverdue(ResponseHoldState state, int hours, bool overdue)
        {
            var hold = new ResponseHold { StateId = (int)state, DueDate = stamped.AddHours(hours) };

            HoldDueDate.IsOverdue(hold, stamped).Should().Be(overdue);
        }

        [Fact]
        public void TheHoldPeriodIsKeptOnlyOnARangeThatHolds()
        {
            var dto = new EntityAnalysisModelResponseElevationRangeDto
                { Hold = true, HoldPeriodInterval = "d", HoldPeriodValue = 4 };

            EntityAnalysisModelResponseElevationRangeMapper.ToPoco(dto).HoldPeriodHours.Should().Be(96);

            dto.Hold = false;

            EntityAnalysisModelResponseElevationRangeMapper.ToPoco(dto).HoldPeriodHours.Should().BeNull();
        }

        [Fact]
        public void TheFirstResponderReportsEachModelWithOverduePayments()
        {
            var model = Guid.NewGuid();

            var observation = PaymentHoldCheckSource.Observe(
            [
                new GetFirstResponderOverdueHoldObservationsQueryDto
                    { EntityAnalysisModelGuid = model, Overdue = 3 }
            ]).Single();

            observation.CheckKey.Should().Be(PaymentHoldCheckSource.Overdue);
            observation.Subject.Should().Be(model.ToString());
            observation.Value.Should().Be(3);
        }
    }
}