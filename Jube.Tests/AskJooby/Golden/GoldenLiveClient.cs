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
using System.ClientModel;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Jube.Test.AskJooby.Golden
{
    public static class GoldenLiveClient
    {
        public const string KeyVariable = "AskJoobyApiKey";

        public static string? Model => Environment.GetEnvironmentVariable("AskJoobyModel") ?? "deepseek-v4.1-flash";

        public static bool Configured => !string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(KeyVariable));

        public static IChatClient? BuildOrNull()
        {
            var apiKey = Environment.GetEnvironmentVariable(KeyVariable);

            if (string.IsNullOrWhiteSpace(apiKey))
            {
                return null;
            }

            var endpoint = Environment.GetEnvironmentVariable("AskJoobyApiEndpoint") ?? "https://openrouter.ai/api/v1";

            var openAiClient = new OpenAIClient(new ApiKeyCredential(apiKey),
                new OpenAIClientOptions { Endpoint = new Uri(endpoint) });

            return openAiClient.GetChatClient(Model).AsIChatClient();
        }
    }
}
