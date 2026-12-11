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

using System.ClientModel;
using System.ClientModel.Primitives;
using Microsoft.Extensions.AI;
using OpenAI;

namespace Jube.AskJooby.Observability
{
    public static class AskJoobyChatClients
    {
        public static OpenAIClient BuildOpenAiClient(string endpoint, string? apiKey, HttpClient? transport = null,
            TimeSpan? networkTimeout = null)
        {
            var credential = new ApiKeyCredential(
                string.IsNullOrWhiteSpace(apiKey) ? "not-needed" : apiKey);

            var options = new OpenAIClientOptions { Endpoint = new Uri(endpoint) };

            options.AddPolicy(new ModelAffinityPolicy(),
                PipelinePosition.PerCall);

            if (transport is not null)
            {
                options.Transport = new HttpClientPipelineTransport(transport);
            }

            if (networkTimeout is not null)
            {
                options.NetworkTimeout = networkTimeout;
            }

            return new OpenAIClient(credential, options);
        }

        public static IChatClient BuildChatClient(OpenAIClient client, string model)
        {
            return new UserQueryGuardChatClient(client.GetChatClient(model).AsIChatClient());
        }
    }
}
