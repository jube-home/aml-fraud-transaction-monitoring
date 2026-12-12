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

using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Embedding;
using Jube.Rag.Embedding.Models;
using Xunit;

namespace Jube.Test.Rag.Embedding
{
    [Trait("Category", "Unit")]
    public sealed class RagEmbeddingBatchingTests
    {
        [Theory]
        [InlineData(0, 0)]
        [InlineData(1, 1)]
        [InlineData(63, 1)]
        [InlineData(64, 1)]
        [InlineData(65, 2)]
        [InlineData(128, 2)]
        [InlineData(129, 3)]
        [InlineData(640, 10)]
        [InlineData(1000, 16)]
        public async Task TheRequestsAreTheBatchBoundariesOfSixtyFourAsync(int count, int requests)
        {
            using var kit = new EmbeddingKit();
            var inputs = EmbeddingKit.Inputs(count);

            var result = await kit.EmbedAsync(inputs);

            kit.Engine.CallCount.Should().Be(requests);
            kit.Engine.Calls.Select(c => c.Inputs.Length).Where(n => n > 64).Should().BeEmpty();
            kit.Engine.Calls.Sum(c => c.Inputs.Length).Should().Be(count);
            result.EmbeddedCount.Should().Be(count);
            result.Complete.Should().BeTrue();
            result.ShouldBeAlignedWith(inputs);
        }

        [Fact]
        public async Task ABatchSizeOfOneSendsOneRequestPerTextAsync()
        {
            using var kit = new EmbeddingKit(adjust: o => new RagEmbeddingOptions
            {
                Endpoint = o.Endpoint, ApiKey = o.ApiKey, Model = o.Model, Dimensions = 8, Concurrency = 1,
                BatchSize = 1
            });

            var inputs = EmbeddingKit.Inputs(7);

            var result = await kit.EmbedAsync(inputs);

            kit.Engine.CallCount.Should().Be(7);
            result.ShouldBeAlignedWith(inputs);
        }

        [Fact]
        public async Task TheCharacterCapCutsABatchBeforeTheItemCapDoesAsync()
        {
            using var kit = new EmbeddingKit();
            var inputs = Enumerable.Range(0, 10)
                .Select(i => new RagEmbeddingInput($"k{i}", new string((char)('a' + i), 16000)))
                .ToList();

            var result = await kit.EmbedAsync(inputs);

            kit.Engine.Calls.Select(c => c.Inputs.Length).Should().Equal(7, 3);
            result.ShouldBeAlignedWith([.. inputs.Select(i => i with { Text = new string(i.Text[0], 16000) })]);
        }

        [Fact]
        public void EveryIndexLandsInExactlyOneBatchInOrder()
        {
            var lengths = Enumerable.Range(0, 500).Select(i => 10 + i % 97).ToList();

            var batches = RagEmbeddingBatchPlanner.Plan(lengths, 64, 3000);

            batches.SelectMany(b => b).Should().Equal(Enumerable.Range(0, 500));
            batches.Should().OnlyContain(b => b.Count <= 64 && (b.Count == 1 || b.Sum(i => lengths[i]) <= 3000));
        }

        [Fact]
        public void AnItemBiggerThanTheWholeBudgetStillGetsABatchOfItsOwn()
        {
            var batches = RagEmbeddingBatchPlanner.Plan([10, 500, 10], 64, 100);

            batches.Select(b => b.Count).Should().Equal(1, 1, 1);
        }

        [Fact]
        public void NothingToPlanGivesNoBatches()
        {
            RagEmbeddingBatchPlanner.Plan([], 64, 100).Should().BeEmpty();
        }

        [Theory]
        [InlineData(false)]
        [InlineData(true)]
        public async Task VectorsReturnedOutOfOrderAreMatchedByTheirIndexNotTheirPositionAsync(bool reverse)
        {
            var engine = new FakeEmbeddingEngine { Reverse = reverse };

            if (!reverse)
            {
                engine.Script = call =>
                {
                    var order = Enumerable.Range(0, call.Inputs.Length).OrderBy(i => i * 7919 % 13).ThenBy(i => i)
                        .ToList();
                    var data = order.Select(i => new
                        { index = i, embedding = FakeEmbeddingEngine.VectorFor(call.Inputs[i]) });

                    return FakeEmbeddingEngine.Json(System.Text.Json.JsonSerializer.Serialize(new { data }));
                };
            }

            using var kit = new EmbeddingKit(engine);
            var inputs = EmbeddingKit.Inputs(130);

            var result = await kit.EmbedAsync(inputs);

            result.EmbeddedCount.Should().Be(130);
            result.ShouldBeAlignedWith(inputs);
        }

        [Fact]
        public async Task ManyBatchesOnManyWorkersEachGetTheirOwnVectorsAsync()
        {
            var engine = new FakeEmbeddingEngine { Reverse = true };

            using var kit = new EmbeddingKit(engine, o => new RagEmbeddingOptions
            {
                Endpoint = o.Endpoint, ApiKey = o.ApiKey, Model = o.Model, Dimensions = 8, BatchSize = 5,
                Concurrency = 8
            });

            var inputs = EmbeddingKit.Inputs(503);

            var result = await kit.EmbedAsync(inputs);

            result.EmbeddedCount.Should().Be(503);
            result.ShouldBeAlignedWith(inputs);
        }
    }
}