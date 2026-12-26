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

using System.Text;
using System.Text.Json;
using Jube.LoadTest.Interfaces;
using Jube.LoadTest.Models;

namespace Jube.LoadTest
{
    public sealed class HttpRequestSender(HttpClient client, Uri uri) : IRequestSender
    {
        public async Task<RequestResult> SendAsync(string payload)
        {
            try
            {
                using var request = new HttpRequestMessage(HttpMethod.Post, uri);
                request.Content = new StringContent(payload, Encoding.UTF8, "application/json");

                using var response = await client.SendAsync(request, HttpCompletionOption.ResponseContentRead)
                    .ConfigureAwait(false);

                if (!response.IsSuccessStatusCode)
                {
                    return new RequestResult(OutcomeClassifier.FromStatus(response.StatusCode, false), false);
                }

                var responseJson = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                var replayed = responseJson.Contains("\"IdempotentReplayed\":true", StringComparison.Ordinal);

                return new RequestResult(OutcomeClassifier.FromStatus(response.StatusCode, replayed),
                    TryReadImplicitAsyncTimedOut(responseJson));
            }
            catch (Exception ex) when (ex is not OutOfMemoryException)
            {
                return new RequestResult(OutcomeClassifier.FromException(ex), false);
            }
        }

        private static bool TryReadImplicitAsyncTimedOut(string responseJson)
        {
            try
            {
                using var document = JsonDocument.Parse(responseJson);

                return document.RootElement.TryGetProperty("ImplicitAsyncTimedOut", out var flag) &&
                       flag.ValueKind == JsonValueKind.True;
            }
            catch (JsonException)
            {
                return false;
            }
        }
    }
}