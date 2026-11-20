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
using Jube.Data.Repository.Models;
using Jube.Service.AskJoobyConversation;
using Jube.Test.Infrastructure.DatabaseFixture;
using LinqToDB;
using LinqToDB.Async;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    [Collection("Database")]
    public sealed class TurnCostEmbeddingFeeTests(DatabaseFixture fx)
    {
        [Fact]
        public async Task EveryMomentOfTheWeekHasAnEmbeddingRateSoATurnThatSearchedDocumentationStillHasATotalCostAsync()
        {
            await using var db = fx.GetDbContext();

            var fees = (await db.AskJoobyEndpointFee.ToListAsync())
                .GroupBy(g => g.EndpointKindId)
                .ToDictionary(g => g.Key, g => (IReadOnlyList<AskJoobyEndpointFee>)g.ToList());

            fees.Should().ContainKey((byte)AskJoobyEndpointKind.Embedding);

            var monday = new DateTime(2026, 11, 16, 3, 0, 0);

            for (var day = 0; day < 7; day++)
            {
                foreach (var hour in new[] { 0, 5, 12, 23 })
                {
                    var calls = new List<AskJoobyEmbeddingCall>
                    {
                        new() { InputTokens = 1_000_000, CreatedDate = monday.AddDays(day).AddHours(hour - 3) }
                    };

                    AskJoobyConversationService.PriceEmbeddingCalls(calls, fees).Should().NotBeNull(
                        $"day {day} hour {hour} must be priced");
                }
            }
        }
    }
}
