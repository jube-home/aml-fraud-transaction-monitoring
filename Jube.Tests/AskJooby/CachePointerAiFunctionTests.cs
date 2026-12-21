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
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Service.Agent.AdvancedAnalyticsTools;
using Jube.Service.Agent.AdvancedAnalyticsTools.ModelEvaluation.Interfaces;
using Microsoft.Extensions.AI;
using Xunit;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class CachePointerAiFunctionTests
    {
        private static CachePointerAiFunction Build()
        {
            return new CachePointerAiFunction(AIFunctionFactory.Create(
                (double[][] inputs, int[] labels, string[] variableNames) =>
                    $"{inputs.Length} {labels.Sum()} {variableNames.Length}", "Evaluate"), new Reader());
        }

        [Fact]
        public async Task APointerStandsInForTheRowsAsync()
        {
            var result = await Build().InvokeAsync(new AIFunctionArguments
            {
                ["cachePointer"] = Guid.NewGuid().ToString(),
                ["variableNames"] = new[] { "amount" }
            });

            result!.ToString().Should().Be("2 1 1");
        }

        [Fact]
        public void TheRowsAreNoLongerRequired()
        {
            var schema = Build().JsonSchema;

            schema.GetProperty("properties").TryGetProperty("cachePointer", out _).Should().BeTrue();
            schema.GetProperty("required").EnumerateArray().Select(name => name.GetString())
                .Should().BeEquivalentTo("variableNames");
        }

        [Fact]
        public Task RowsAndAPointerTogetherAreRefusedAsync()
        {
            var call = async () => await Build().InvokeAsync(new AIFunctionArguments
            {
                ["cachePointer"] = Guid.NewGuid().ToString(),
                ["labels"] = new[] { 1 },
                ["variableNames"] = new[] { "amount" }
            });

            return call.Should().ThrowAsync<ArgumentException>();
        }

        [Fact]
        public Task ALabelColumnGivenByNameIsRefusedAsync()
        {
            var call = async () => await Build().InvokeAsync(new AIFunctionArguments
            {
                ["cachePointer"] = Guid.NewGuid().ToString(),
                ["labelColumn"] = "fraud",
                ["variableNames"] = new[] { "amount" }
            });

            return call.Should().ThrowAsync<ArgumentException>();
        }

        private sealed class Reader : IAdvancedAnalyticsTrainingDataPointerReader
        {
            public Task<(double[][] Inputs, int[] Labels)> ResolveAsync(Guid pointer, int labelColumn,
                int variableCount, CancellationToken token)
            {
                return Task.FromResult<(double[][], int[])>(([[1d], [2d]], [0, 1]));
            }
        }
    }
}