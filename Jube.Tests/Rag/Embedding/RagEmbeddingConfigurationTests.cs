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
using System.Threading.Tasks;
using FluentAssertions;
using Jube.Rag.Embedding.Models;
using Xunit;

namespace Jube.Test.Rag.Embedding
{
    [Trait("Category", "Unit")]
    public sealed class RagEmbeddingConfigurationTests
    {
        [Theory]
        [InlineData(null, "key", "bge-m3")]
        [InlineData("", "key", "bge-m3")]
        [InlineData("https://engine.test/v1", null, "bge-m3")]
        [InlineData("https://engine.test/v1", "  ", "bge-m3")]
        [InlineData("https://engine.test/v1", "key", null)]
        [InlineData("https://engine.test/v1", "key", "")]
        [InlineData("not a url", "key", "bge-m3")]
        [InlineData("ftp://engine.test/v1", "key", "bge-m3")]
        [InlineData("https://user:pass@engine.test/v1", "key", "bge-m3")]
        [InlineData("https://engine.test/v1", "key\nInjected: header", "bge-m3")]
        public async Task AnythingMissingOrUnusableMeansNoRequestIsMadeAsync(string? endpoint, string? key,
            string? model)
        {
            using var kit = new EmbeddingKit(adjust: _ => new RagEmbeddingOptions
            {
                Endpoint = endpoint, ApiKey = key, Model = model, Dimensions = 8
            });

            var inputs = EmbeddingKit.Inputs(5);

            var result = await kit.EmbedAsync(inputs);

            kit.Engine.CallCount.Should().Be(0);
            result.RequestCount.Should().Be(0);
            result.PendingCount.Should().Be(5);
            result.Items.Select(i => i.Key).Should().Equal(inputs.Select(i => i.Key));
            result.Items.Should().OnlyContain(i =>
                i.Vector == null && i.PendingReason == RagEmbeddingWarningCode.NotConfigured);
            result.Warnings.Should()
                .ContainSingle(w => w.Code == RagEmbeddingWarningCode.NotConfigured && w.Count == 5);
        }

        [Fact]
        public async Task NothingToEmbedWithNoSettingsIsCompleteAndSilentAsync()
        {
            using var kit = new EmbeddingKit(configured: false);

            var result = await kit.EmbedAsync([]);

            result.Complete.Should().BeTrue();
            result.Warnings.Should().BeEmpty();
            kit.Engine.CallCount.Should().Be(0);
        }

        [Fact]
        public async Task WithNoSettingsEveryTextWithAnExistingVectorStillKeepsItAsync()
        {
            using var kit = new EmbeddingKit(configured: false);
            var existing = FakeEmbeddingEngine.VectorFor("old");

            var result = await kit.EmbedAsync([
                new RagEmbeddingInput("a", "old", existing), new RagEmbeddingInput("b", "new")
            ]);

            result.Items[0].State.Should().Be(RagEmbeddingItemState.Existing);
            result.Items[0].Vector.Should().Equal(existing);
            result.Items[1].State.Should().Be(RagEmbeddingItemState.Pending);
            result.Warnings.Should().ContainSingle(w => w.Count == 1);
        }

        [Fact]
        public void TheOptionsReadThePlatformSettingNames()
        {
            var settings = new Dictionary<string, string?>
            {
                ["AskJoobyEmbeddingApiEndpoint"] = "https://inference.do-ai.run/v1",
                ["AskJoobyEmbeddingApiKey"] = "k",
                ["AskJoobyEmbeddingModel"] = "bge-m3"
            };

            var options = RagEmbeddingOptions.FromSettings(settings.GetValueOrDefault);

            options.Endpoint.Should().Be("https://inference.do-ai.run/v1");
            options.ApiKey.Should().Be("k");
            options.Model.Should().Be("bge-m3");
            options.Dimensions.Should().Be(1024);
            options.BatchSize.Should().Be(64);
            options.Concurrency.Should().Be(8);
            options.MaxInputChars.Should().Be(16000);
            options.MaxBatchChars.Should().Be(120000);
            options.IsConfigured.Should().BeTrue();
        }

        [Fact]
        public void TheSettingsWithNoKeyAreNotConfigured()
        {
            var options = RagEmbeddingOptions.FromSettings(name => name == "AskJoobyEmbeddingApiKey" ? null : "x");

            options.IsConfigured.Should().BeFalse();
        }

        [Theory]
        [InlineData("https://engine.test/v1", "https://engine.test/v1/embeddings")]
        [InlineData("https://engine.test/v1/", "https://engine.test/v1/embeddings")]
        [InlineData("https://engine.test/v1/embeddings", "https://engine.test/v1/embeddings")]
        [InlineData("https://engine.test/v1/embeddings/", "https://engine.test/v1/embeddings")]
        [InlineData("  https://engine.test  ", "https://engine.test/embeddings")]
        public void TheEndpointIsNormalisedToTheEmbeddingsRoute(string endpoint, string expected)
        {
            new RagEmbeddingOptions { Endpoint = endpoint }.EmbeddingsUri!.ToString().Should().Be(expected);
        }

        [Fact]
        public void ThePrintedFormOfTheOptionsNeverHoldsTheKey()
        {
            var options = new RagEmbeddingOptions
            {
                Endpoint = "https://engine.test/v1", ApiKey = EmbeddingKit.Key, Model = "bge-m3"
            };

            options.ToString().Should().NotContain(EmbeddingKit.Key);
            options.ToString().Should().NotContain("SECRET");
        }
    }
}