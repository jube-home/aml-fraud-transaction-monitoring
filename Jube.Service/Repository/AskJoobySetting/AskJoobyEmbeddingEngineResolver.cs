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


using Jube.Service.Repository.AskJoobySetting.Models;

namespace Jube.Service.Repository.AskJoobySetting
{
    public static class AskJoobyEmbeddingEngineResolver
    {
        public const string FallbackChatEndpoint = "http://localhost:11434/v1";

        public const string FallbackModel = "baai/bge-m3";

        public static AskJoobyEmbeddingEngine Resolve(DynamicEnvironment.DynamicEnvironment dynamicEnvironment)
        {
            return Resolve(key => AskJoobyStartupSettings.Read(dynamicEnvironment, key));
        }

        public static AskJoobyEmbeddingEngine Resolve(Func<string, string?> read)
        {
            var chatEndpoint = read("AskJoobyApiEndpoint");
            var chatApiKey = read("AskJoobyApiKey");
            var endpoint = read("AskJoobyEmbeddingApiEndpoint");
            var apiKey = read("AskJoobyEmbeddingApiKey");
            var model = read("AskJoobyEmbeddingModel");

            if (string.IsNullOrWhiteSpace(chatEndpoint))
            {
                chatEndpoint = FallbackChatEndpoint;
            }

            return new AskJoobyEmbeddingEngine(
                string.IsNullOrWhiteSpace(endpoint) ? chatEndpoint : endpoint,
                string.IsNullOrWhiteSpace(apiKey) ? chatApiKey : apiKey,
                string.IsNullOrWhiteSpace(model) ? FallbackModel : model);
        }
    }
}
