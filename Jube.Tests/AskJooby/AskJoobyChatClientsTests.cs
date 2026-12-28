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

using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Jube.AskJooby.Observability;
using Microsoft.Extensions.AI;
using Xunit;
using ChatMessage = Microsoft.Extensions.AI.ChatMessage;

namespace Jube.Test.AskJooby
{
    [Trait("Category", "AskJooby")]
    public sealed class AskJoobyChatClientsTests
    {
        [Fact]
        public void TheChatClientIsTheQueryGuardedClient()
        {
            var openAi = AskJoobyChatClients.BuildOpenAiClient("http://127.0.0.1:1/v1", "key");

            AskJoobyChatClients.BuildChatClient(openAi, "model").Should().BeOfType<UserQueryGuardChatClient>();
        }

        [Fact]
        public async Task ABlankKeyBecomesThePlaceholderCredentialAsync()
        {
            var handler = new CapturingHandler();

            var openAi = AskJoobyChatClients.BuildOpenAiClient("http://127.0.0.1:1/v1", "  ", new HttpClient(handler));

            var chat = AskJoobyChatClients.BuildChatClient(openAi, "model");

            try
            {
                await chat.GetResponseAsync([new ChatMessage(ChatRole.User, "hi")]);
            }
            // ReSharper disable once EmptyGeneralCatchClause
            // codeql[cs/empty-catch-block]
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
            }

            handler.Authorization.Should().Be("Bearer not-needed");
        }

        [Fact]
        public async Task TheSuppliedTransportCarriesTheRequestAsync()
        {
            var handler = new CapturingHandler();

            var openAi = AskJoobyChatClients.BuildOpenAiClient("http://127.0.0.1:1/v1", "k", new HttpClient(handler));

            try
            {
                await AskJoobyChatClients.BuildChatClient(openAi, "model")
                    .GetResponseAsync([new ChatMessage(ChatRole.User, "hi")]);
            }
            // ReSharper disable once EmptyGeneralCatchClause
            // codeql[cs/empty-catch-block]
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
            }

            handler.Requests.Should().BeGreaterThan(0);
            handler.Authorization.Should().Be("Bearer k");
        }

        private sealed class CapturingHandler : HttpMessageHandler
        {
            public int Requests { get; private set; }

            public string? Authorization { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,
                CancellationToken cancellationToken)
            {
                Requests++;
                Authorization = request.Headers.Authorization?.ToString();

                // codeql[cs/local-not-disposed]
                return Task.FromResult(new HttpResponseMessage(HttpStatusCode.BadRequest)
                {
                    Content = new StringContent("{}")
                });
            }
        }
    }
}