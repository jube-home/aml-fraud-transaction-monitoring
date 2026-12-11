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
using System.Threading.Tasks;
using FluentAssertions;
using FluentAssertions.Execution;
using Jube.Dto.Options;
using Jube.Engine.EntityAnalysisModelInvoke.Context.Extensions.ActivationRules;
using Jube.Engine.EntityAnalysisModelManager.EntityAnalysisModel.Models.Models;
using Jube.Test.Audit.Pipeline.Support;
using Xunit;

namespace Jube.Test.Audit.Pipeline.ActivationRules
{
    [Trait("Category", "Unit")]
    public sealed class ResponseElevationRangeBoundaryAuditTests
    {
        private static EntityAnalysisModelResponseElevationRange[] Ranges()
        {
            return
            [
                new EntityAnalysisModelResponseElevationRange
                {
                    Id = 1, Guid = Guid.NewGuid(), Name = "A", Minimum = 1, Maximum = 4
                },
                new EntityAnalysisModelResponseElevationRange
                {
                    Id = 2, Guid = Guid.NewGuid(), Name = "B", Minimum = 5, Maximum = 9, Hold = true,
                    HoldPeriodHours = 24
                }
            ];
        }

        [Theory]
        [InlineData(4, "A", false)]
        [InlineData(5, "B", true)]
        [InlineData(9, "B", true)]
        [InlineData(5.9, "B", true)]
        public async Task BothEndsOfARangeAreInclusiveAndAFractionIsTruncatedNotRoundedAsync(double elevation,
            string rangeName, bool held)
        {
            var context = AuditElevationRangeContext.Create(elevation, Ranges());
            var before = DateTime.UtcNow;

            await context.ApplyResponseElevationRangeAsync();

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            using var scope = new AssertionScope();
            payload.ResponseElevation.Name.Should().Be(rangeName);

            if (!held)
            {
                payload.Hold.Should().BeNull();
                payload.ResponseElevationOutcomeId.Should().Be((int)ResponseElevationOutcome.None);

                return;
            }

            payload.Hold.Should().NotBeNull();
            payload.Hold!.StateId.Should().Be((int)ResponseHoldState.Held);
            payload.Hold.RangeMinimum.Should().Be(5);
            payload.Hold.RangeMaximum.Should().Be(9);
            payload.Hold.Elevation.Should().Be((int)elevation);
            payload.Hold.DueDate.Should().BeCloseTo(before.AddHours(24), TimeSpan.FromMinutes(1));
            payload.ResponseElevationOutcomeId.Should().Be((int)ResponseElevationOutcome.Hold);
        }

        [Fact]
        public async Task AnElevationAboveEveryRangeNamesNothingAndHoldsNothingAsync()
        {
            var context = AuditElevationRangeContext.Create(10, Ranges());

            await context.ApplyResponseElevationRangeAsync();

            var payload = context.EntityAnalysisModelInstanceEntryPayload;
            using var scope = new AssertionScope();
            payload.ResponseElevation.Name.Should().BeNullOrEmpty();
            payload.Hold.Should().BeNull();
            payload.ResponseElevationOutcomeId.Should().Be((int)ResponseElevationOutcome.None);
        }
    }
}
