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

using System.Net;
using System.Net.Http.Headers;
using System.Text;
using Jube.Process.Abstractions.Exceptions;
using Jube.Process.Fluxnova.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Process.Fluxnova
{
    public sealed class FluxnovaClient(HttpClient http, FluxnovaOptions options, TimeProvider clock)
    {
        private long authenticationBlockedUntilTicks;

        public Task<JToken?> GetAsync(string path, CancellationToken token, TimeSpan? timeout = null)
        {
            return SendAsync(HttpMethod.Get, path, null, token, timeout);
        }

        public async Task<JToken?> SendAsync(
            HttpMethod method, string path, JToken? body, CancellationToken token, TimeSpan? timeout = null)
        {
            using var request = new HttpRequestMessage(method, new Uri(options.NormalisedBaseUri, path));

            if (body is not null)
            {
                request.Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8,
                    "application/json");
            }

            return await ExecuteAsync(request, timeout ?? options.RequestTimeout, token).ConfigureAwait(false);
        }

        public async Task<JToken?> SendMultipartAsync(
            string path, MultipartFormDataContent content, CancellationToken token)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(options.NormalisedBaseUri, path))
            {
                Content = content
            };

            return await ExecuteAsync(request, options.RequestTimeout, token).ConfigureAwait(false);
        }

        private async Task<JToken?> ExecuteAsync(
            HttpRequestMessage request, TimeSpan timeout, CancellationToken token)
        {
            if (clock.GetUtcNow().UtcTicks < Interlocked.Read(ref authenticationBlockedUntilTicks))
            {
                throw new ProcessEngineAuthenticationException(
                    "The process engine refused the service credentials, and no further attempt is made until " +
                    "the back-off has passed so the account is not locked out.");
            }

            request.Headers.Authorization = new AuthenticationHeaderValue("Basic",
                Convert.ToBase64String(Encoding.UTF8.GetBytes(options.Username + ":" + options.Password)));

            request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

            using var linked = CancellationTokenSource.CreateLinkedTokenSource(token);
            linked.CancelAfter(timeout);

            // codeql[cs/missed-using-statement]
            HttpResponseMessage? response = null;
            string text;
            var completed = false;

            try
            {
                response = await http.SendAsync(request, linked.Token).ConfigureAwait(false);
                text = await response.Content.ReadAsStringAsync(linked.Token).ConfigureAwait(false);
                completed = true;
            }
            catch (HttpRequestException exception)
            {
                throw new ProcessEngineUnavailableException("The process engine could not be reached.", exception);
            }
            catch (OperationCanceledException exception) when (!token.IsCancellationRequested)
            {
                throw new ProcessEngineUnavailableException("The process engine did not answer in time.", exception);
            }
            finally
            {
                if (!completed)
                {
                    response?.Dispose();
                }
            }

            using (response)
            {
                return response.IsSuccessStatusCode ? Body(text) : throw Failure(response.StatusCode, text);
            }
        }

        private static JToken? Body(string text)
        {
            try
            {
                return string.IsNullOrWhiteSpace(text) ? null : FluxnovaJson.Parse(text);
            }
            catch (JsonException exception)
            {
                throw new ProcessEngineUnavailableException(
                    "The process engine answered with something that is not JSON.", exception);
            }
        }

        private ProcessEngineException Failure(HttpStatusCode status, string text)
        {
            if (status == HttpStatusCode.Unauthorized)
            {
                Interlocked.Exchange(ref authenticationBlockedUntilTicks,
                    (clock.GetUtcNow() + options.AuthenticationBackoff).UtcTicks);

                return new ProcessEngineAuthenticationException("The process engine refused the service credentials.");
            }

            string? type = null;
            var message = "The process engine rejected the request.";

            try
            {
                var body = string.IsNullOrWhiteSpace(text) ? null : FluxnovaJson.Parse(text);
                type = FluxnovaJson.Text(body, "type");
                message = FluxnovaJson.Text(body, "message") ?? message;
            }
            // codeql[cs/empty-catch-block]
            catch (JsonException)
            {
            }

            if (type == "TaskAlreadyClaimedException")
            {
                return new ProcessEngineConflictException(message, type, (int)status);
            }

            return status == HttpStatusCode.NotFound
                ? new ProcessEngineNotFoundException(message, type)
                : new ProcessEngineException(message, type, (int)status);
        }
    }
}