/* Copyright (C) 2022-present Jube Holdings Limited.
 *
 * This file is part of Jube™ software.

 * Jube™ is free software: you can redistribute it and/or modify it under the terms of the GNU Affero General Public License
 * as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version.
 * Jube™ is distributed in the hope that it will be useful, but WITHOUT ANY WARRANTY; without even the implied warranty
 * of MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the GNU Affero General Public License for more details.

 * You should have received a copy of the GNU Affero General Public License along with Jube™. If not,
 * see <https://www.gnu.org/licenses/>.
 */

using System.Collections.Generic;
using System.IO;
using FluentAssertions;
using Jube.Rag.Embedding.Models;
using Jube.Service.Repository.AskJoobySetting;
using Jube.Test.Infrastructure;
using Jube.Test.Rag;
using Xunit;

namespace Jube.Test.DynamicEnvironment
{
    [Trait("Category", "Unit")]
    public sealed class AskJoobyEmbeddingEngineResolverTests
    {
        private static Dictionary<string, string> With(params (string Key, string Value)[] pairs)
        {
            var values = new Dictionary<string, string>();

            foreach (var (key, value) in pairs)
            {
                values[key] = value;
            }

            return values;
        }

        private static Jube.Service.Repository.AskJoobySetting.Models.AskJoobyEmbeddingEngine Resolve(
            Dictionary<string, string> overrides)
        {
            return AskJoobyEmbeddingEngineResolver.Resolve(TestDynamicEnvironment.Create(overrides));
        }

        [Fact]
        public void OnlyTheChatKeySetGivesTheTaskTheInheritedKeyAndTheEndpointTheRuntimeUses()
        {
            var engine = Resolve(With(("AskJoobyApiKey", "chat-key")));

            engine.ApiKey.Should().Be("chat-key");
            engine.Endpoint.Should().Be("https://openrouter.ai/api/v1");
            engine.Model.Should().Be("baai/bge-m3");

            new RagEmbeddingOptions { Endpoint = engine.Endpoint, ApiKey = engine.ApiKey, Model = engine.Model }
                .IsConfigured.Should().BeTrue();
        }

        [Fact]
        public void ExplicitEmbeddingSettingsWinOverTheChatSettings()
        {
            var engine = Resolve(With(("AskJoobyApiKey", "chat-key"),
                ("AskJoobyApiEndpoint", "https://chat.example/v1"),
                ("AskJoobyEmbeddingApiKey", "embedding-key"),
                ("AskJoobyEmbeddingApiEndpoint", "https://openrouter.ai/api/v1"),
                ("AskJoobyEmbeddingModel", "baai/bge-m3")));

            engine.ApiKey.Should().Be("embedding-key");
            engine.Endpoint.Should().Be("https://openrouter.ai/api/v1");
            engine.Model.Should().Be("baai/bge-m3");
        }

        [Fact]
        public void NothingSetLeavesTheKeyEmptyAndTheEngineNotConfigured()
        {
            var engine = Resolve(With());

            engine.ApiKey.Should().BeNull();

            new RagEmbeddingOptions { Endpoint = engine.Endpoint, ApiKey = engine.ApiKey, Model = engine.Model }
                .IsConfigured.Should().BeFalse();
        }

        [Fact]
        public void EmptyVariablesAreTreatedAsUnsetSoACompositionThatPassesThemChangesNothing()
        {
            var engine = Resolve(With(("AskJoobyEmbeddingApiEndpoint", ""), ("AskJoobyEmbeddingModel", ""),
                ("AskJoobyEmbeddingApiKey", ""), ("AskJoobyApiKey", "chat-key"), ("EnableRagCorpusSync", "")));

            engine.Endpoint.Should().Be("https://openrouter.ai/api/v1");
            engine.Model.Should().Be("baai/bge-m3");
            engine.ApiKey.Should().Be("chat-key");
        }

        [Fact]
        public void ABlankEmbeddingEndpointOrModelFallsBackTheWayTheRuntimeAlwaysHas()
        {
            var engine = Resolve(With(("AskJoobyApiEndpoint", "https://chat.example/v1"),
                ("AskJoobyEmbeddingApiEndpoint", "   "), ("AskJoobyEmbeddingModel", "   ")));

            engine.Endpoint.Should().Be("https://chat.example/v1");
            engine.Model.Should().Be("baai/bge-m3");
        }

        [Fact]
        public void TheRuntimeAndTheBuildResolveTheEngineThroughThisOneFunctionAndNoSecondCopyOfTheRulesExists()
        {
            var root = CommittedCorpus.RepositoryRoot();
            var startup = File.ReadAllText(Path.Combine(root, "Jube.App", "Startup.cs"));
            var build = File.ReadAllText(Path.Combine(root, "Jube.App", "Rag", "RagGeneration.cs"));
            var task = File.ReadAllText(Path.Combine(root, "Jube.Service", "Query", "RagCorpusSync",
                "RagCorpusSyncJobs.cs"));

            startup.Should().Contain("AskJoobyEmbeddingEngineResolver.Resolve(dynamicEnvironment)");
            build.Should().Contain("AskJoobyEmbeddingEngineResolver.Resolve(");
            build.Should().NotContain("\"AskJoobyEmbeddingApiEndpoint\"");
            task.Should().NotContain("AskJoobyEmbeddingEngineResolver").And.NotContain("FromSettings");
            startup.Should().NotContain("\"AskJoobyEmbeddingApiEndpoint\", \"AskJoobyEmbeddingApiKey\"");
        }
    }
}