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

using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Embedding.Models;
using Xunit;

namespace Jube.Test.Rag.Embedding
{
    [Trait("Category", "Unit")]
    public sealed class RagEmbeddingRequestTests
    {
        [Fact]
        public async Task TheRequestBodyHoldsTheModelTheInputsAndTheEncodingFormatAndNothingElseAsync()
        {
            using var kit = new EmbeddingKit();

            await kit.EmbedAsync(EmbeddingKit.Inputs(3));

            var call = kit.Engine.Calls.Single();

            call.Properties.Should().Equal("model", "input", "encoding_format");
            call.Model.Should().Be("bge-m3");
            call.Inputs.Should().Equal("chunk text number 0", "chunk text number 1", "chunk text number 2");

            using var document = JsonDocument.Parse(call.Body);
            document.RootElement.GetProperty("encoding_format").GetString().Should().Be("float");
        }

        [Fact]
        public async Task DimensionsAreSentOnlyWhenAskedForAsync()
        {
            using var kit = new EmbeddingKit(adjust: o => new RagEmbeddingOptions
            {
                Endpoint = o.Endpoint, ApiKey = o.ApiKey, Model = o.Model, Dimensions = 8, Concurrency = 1,
                RequestDimensions = true
            });

            await kit.EmbedAsync(EmbeddingKit.Inputs(1));

            kit.Engine.Calls.Single().Properties.Should().Equal("model", "input", "encoding_format", "dimensions");
        }

        [Fact]
        public async Task TheKeyTravelsOnlyAsABearerHeaderToTheEmbeddingsRouteAsync()
        {
            using var kit = new EmbeddingKit();

            await kit.EmbedAsync(EmbeddingKit.Inputs(1));

            var call = kit.Engine.Calls.Single();

            call.Uri!.ToString().Should().Be("https://engine.test/v1/embeddings");
            call.Authorization.Should().Be($"Bearer {EmbeddingKit.Key}");
            call.Body.Should().NotContain(EmbeddingKit.Key);
        }

        [Fact]
        public async Task TheOnlyTextSentIsTheChunkTextAsync()
        {
            using var kit = new EmbeddingKit();
            var inputs = new List<RagEmbeddingInput> { new("Jube.Engine/Secret.cs#42", "the chunk text") };

            await kit.EmbedAsync(inputs);

            var call = kit.Engine.Calls.Single();

            call.Body.Should().NotContain("Secret.cs");
            call.Body.Should().NotContain("#42");
        }

        [Fact]
        public async Task TextLongerThanTheLimitIsCutAtSixteenThousandCharactersAsync()
        {
            using var kit = new EmbeddingKit();

            var result = await kit.EmbedAsync([
                new RagEmbeddingInput("a", new string('x', 20000)), new RagEmbeddingInput("b", "short")
            ]);

            kit.Engine.Calls.Single().Inputs[0].Length.Should().Be(16000);
            kit.Engine.Calls.Single().Inputs[1].Should().Be("short");
            result.Complete.Should().BeTrue();
        }

        [Fact]
        public async Task TextOfExactlyTheLimitIsNotCutAsync()
        {
            using var kit = new EmbeddingKit();

            await kit.EmbedAsync([new RagEmbeddingInput("a", new string('x', 16000))]);

            kit.Engine.Calls.Single().Inputs[0].Length.Should().Be(16000);
        }

        [Fact]
        public async Task TheCutNeverSplitsASurrogatePairAsync()
        {
            using var kit = new EmbeddingKit();
            var text = new string('a', 15999) + "\U0001F600" + "tail";

            var result = await kit.EmbedAsync([new RagEmbeddingInput("a", text)]);

            var sent = kit.Engine.Calls.Single().Inputs[0];
            sent.Length.Should().Be(15999);
            result.Complete.Should().BeTrue();
        }

        [Fact]
        public async Task NonAsciiTextRoundTripsExactlyAsync()
        {
            using var kit = new EmbeddingKit();
            const string text = "日本語 – naïve café – \U0001F600 – العربية – Привет – \"quoted\" \\ back\ttab\nnewline";

            var result = await kit.EmbedAsync([new RagEmbeddingInput("a", text)]);

            kit.Engine.Calls.Single().Inputs[0].Should().Be(text);
            result.Items[0].Vector.Should().Equal(FakeEmbeddingEngine.VectorFor(text));
        }

        [Fact]
        public async Task ALoneSurrogateIsReplacedSoTheRequestIsStillValidAsync()
        {
            using var kit = new EmbeddingKit();

            var result = await kit.EmbedAsync([
                new RagEmbeddingInput("a", "abc\uD800def"), new RagEmbeddingInput("b", "x\uDC00y")
            ]);

            kit.Engine.Calls.Single().Inputs.Should().Equal("abc�def", "x�y");
            result.Complete.Should().BeTrue();
        }

        [Fact]
        public async Task EmptyAndWhitespaceTextIsNeverSentAndIsPendingAsync()
        {
            using var kit = new EmbeddingKit();

            var result = await kit.EmbedAsync([
                new RagEmbeddingInput("a", ""), new RagEmbeddingInput("b", "   \n"), new RagEmbeddingInput("c", "real")
            ]);

            kit.Engine.Calls.Single().Inputs.Should().Equal("real");
            result.Items[0].PendingReason.Should().Be(RagEmbeddingWarningCode.EmptyInput);
            result.Items[1].PendingReason.Should().Be(RagEmbeddingWarningCode.EmptyInput);
            result.Items[2].State.Should().Be(RagEmbeddingItemState.Embedded);
            result.Warnings.Should().ContainSingle(w => w.Code == RagEmbeddingWarningCode.EmptyInput && w.Count == 2);
        }

        [Fact]
        public async Task UnchangedTextWithAnExistingVectorIsNeverSentAsync()
        {
            using var kit = new EmbeddingKit();
            var inputs = EmbeddingKit.Inputs(200)
                .Select(i => i with { ExistingVector = FakeEmbeddingEngine.VectorFor(i.Text) })
                .ToList();

            var result = await kit.EmbedAsync(inputs);

            kit.Engine.CallCount.Should().Be(0);
            result.RequestCount.Should().Be(0);
            result.Items.Count(i => i.State == RagEmbeddingItemState.Existing).Should().Be(200);
            result.Complete.Should().BeTrue();
            result.Warnings.Should().BeEmpty();
        }

        [Fact]
        public async Task OnlyTheTextsWithNoVectorAreSentWhenSomeHaveOneAsync()
        {
            using var kit = new EmbeddingKit();
            var inputs = EmbeddingKit.Inputs(10)
                .Select((i, n) => n % 2 == 0 ? i with { ExistingVector = FakeEmbeddingEngine.VectorFor(i.Text) } : i)
                .ToList();

            var result = await kit.EmbedAsync(inputs);

            kit.Engine.Calls.Single().Inputs.Should().Equal(
                inputs.Where((_, n) => n % 2 == 1).Select(i => i.Text));
            result.Items.Count(i => i.State == RagEmbeddingItemState.Existing).Should().Be(5);
            result.EmbeddedCount.Should().Be(5);
            result.Items.Select(i => i.Key).Should().Equal(inputs.Select(i => i.Key));
        }

        [Fact]
        public async Task AnExistingVectorOfTheWrongWidthOrWithANonFiniteValueIsNotTrustedAndIsEmbeddedAgainAsync()
        {
            using var kit = new EmbeddingKit();
            var nan = FakeEmbeddingEngine.VectorFor("b");
            nan[3] = float.NaN;
            var infinite = FakeEmbeddingEngine.VectorFor("c");
            infinite[0] = float.PositiveInfinity;

            var result = await kit.EmbedAsync([
                new RagEmbeddingInput("a", "a", new float[3]), new RagEmbeddingInput("b", "b", nan),
                new RagEmbeddingInput("c", "c", infinite), new RagEmbeddingInput("d", "d", [])
            ]);

            kit.Engine.Calls.Single().Inputs.Should().Equal("a", "b", "c", "d");
            result.EmbeddedCount.Should().Be(4);
            result.Items[1].Vector.Should().Equal(FakeEmbeddingEngine.VectorFor("b"));
        }

        [Fact]
        public async Task TheSameTextTwiceIsSentOnceAndBothKeysGetItsVectorAsync()
        {
            using var kit = new EmbeddingKit();

            var result = await kit.EmbedAsync([
                new RagEmbeddingInput("a", "same"), new RagEmbeddingInput("b", "other"),
                new RagEmbeddingInput("c", "same")
            ]);

            kit.Engine.Calls.Single().Inputs.Should().Equal("same", "other");
            result.Items[0].Vector.Should().Equal(FakeEmbeddingEngine.VectorFor("same"));
            result.Items[2].Vector.Should().Equal(FakeEmbeddingEngine.VectorFor("same"));
            result.Items[1].Vector.Should().Equal(FakeEmbeddingEngine.VectorFor("other"));
            result.Items.Select(i => i.Key).Should().Equal("a", "b", "c");
        }

        [Fact]
        public async Task TwoTextsThatDifferOnlyBeyondTheCutShareOneRequestedVectorAsync()
        {
            using var kit = new EmbeddingKit();
            var prefix = new string('p', 16000);

            var result = await kit.EmbedAsync([
                new RagEmbeddingInput("a", prefix + "one"), new RagEmbeddingInput("b", prefix + "two")
            ]);

            kit.Engine.Calls.Single().Inputs.Should().HaveCount(1);
            result.EmbeddedCount.Should().Be(2);
        }
    }
}