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

using System.Diagnostics;
using System.Text;
using Jube.Dto.Query.EntityAnalysisModelInvokeExample;

namespace Jube.Service.Query.EntityAnalysisModelInvokeExample
{
    public sealed class InvokeExampleRelay(HttpMessageHandler handler, TimeSpan timeout)
    {
        public const int MaximumResponseBytes = 1_048_576;
        public const int TimedOut = 1;
        public const int Unreachable = 2;

        private readonly HttpClient client = new(handler, false) { Timeout = Timeout.InfiniteTimeSpan };

        public static InvokeExampleRelay Default { get; } = new(new SocketsHttpHandler
        {
            AllowAutoRedirect = false,
            UseCookies = false,
            PooledConnectionLifetime = TimeSpan.FromMinutes(5)
        }, TimeSpan.FromSeconds(60));

        public async Task<EntityAnalysisModelInvokeExampleRelayResponseDto> SendAsync(HttpRequestMessage request,
            CancellationToken token)
        {
            using var limit = CancellationTokenSource.CreateLinkedTokenSource(token);
            limit.CancelAfter(timeout);

            var result = new EntityAnalysisModelInvokeExampleRelayResponseDto { Url = request.RequestUri!.AbsoluteUri };
            var watch = Stopwatch.StartNew();

            try
            {
                using var response = await client
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, limit.Token)
                    .ConfigureAwait(false);

                await using var stream = await response.Content.ReadAsStreamAsync(limit.Token).ConfigureAwait(false);

                var buffer = new byte[MaximumResponseBytes + 1];
                var read = await stream.ReadAtLeastAsync(buffer, buffer.Length, false, limit.Token)
                    .ConfigureAwait(false);

                result.StatusCode = (int)response.StatusCode;
                result.ReasonPhrase = response.ReasonPhrase ?? string.Empty;
                result.Truncated = read > MaximumResponseBytes;
                result.SizeBytes = Math.Min(read, MaximumResponseBytes);
                result.Body = Encoding.UTF8.GetString(buffer, 0, (int)result.SizeBytes);
                result.Headers =
                [
                    .. EntityAnalysisModelInvokeExampleMapper.ToDto(response.Headers),
                    .. EntityAnalysisModelInvokeExampleMapper.ToDto(response.Content.Headers)
                ];
            }
            catch (OperationCanceledException) when (!token.IsCancellationRequested)
            {
                result.FailureId = TimedOut;
            }
            catch (Exception ex) when (ex is HttpRequestException or IOException)
            {
                result.FailureId = Unreachable;
            }

            result.ElapsedMilliseconds = watch.ElapsedMilliseconds;

            return result;
        }
    }
}