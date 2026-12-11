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

using System.Globalization;
using System.Net;
using System.Net.Http.Headers;
using System.Runtime.CompilerServices;
using System.Text;
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Interfaces;
using Jube.Cache.Orchestrator.Models;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;

namespace Jube.Cache.Orchestrator.Etcd
{
    public sealed class EtcdGatewayClient : IEtcdGateway
    {
        private readonly string[] baseUrls;
        private readonly string[] endpoints;
        private readonly HttpClient httpClient;
        private readonly TimeSpan? overallTimeout;
        private readonly string password;
        private readonly TimeSpan requestTimeout;
        private readonly string username;
        private readonly TimeSpan watchIdleLimit;
        private volatile string cachedToken;
        private int current;

        public EtcdGatewayClient(IReadOnlyList<string> endpoints, string username, string password,
            TimeSpan requestTimeout, HttpMessageHandler handler = null, TimeSpan? overallTimeout = null,
            TimeSpan? watchIdleLimit = null)
        {
            ArgumentNullException.ThrowIfNull(endpoints);

            this.endpoints =
            [
                .. endpoints.Where(endpoint => !string.IsNullOrWhiteSpace(endpoint)).Select(endpoint => endpoint.Trim())
            ];
            baseUrls = [.. this.endpoints.Select(ToBaseUrl)];
            this.username = username;
            this.password = password;
            this.requestTimeout = requestTimeout;
            this.overallTimeout = overallTimeout;
            this.watchIdleLimit = watchIdleLimit ?? TimeSpan.FromSeconds(15);

            httpClient = handler == null
                ? new HttpClient(new SocketsHttpHandler
                {
                    AllowAutoRedirect = false,
                    UseProxy = false,
                    PooledConnectionLifetime = TimeSpan.FromMinutes(5)
                })
                : new HttpClient(handler, false);
            httpClient.Timeout = Timeout.InfiniteTimeSpan;
        }

        public async Task<long> GrantLeaseAsync(int timeToLiveSeconds, CancellationToken token)
        {
            const string operation = "lease grant";
            var payload = await PostAsync(operation, "/v3/lease/grant",
                new JObject { ["TTL"] = timeToLiveSeconds }, true, token).ConfigureAwait(false);

            var leaseId = ReadLong(payload["ID"], operation);

            return leaseId != 0 ? leaseId : throw new EtcdUnavailableException(operation);
        }

        public async Task<bool> KeepAliveAsync(long leaseId, CancellationToken token)
        {
            const string operation = "lease keepalive";
            var payload = await PostAsync(operation, "/v3/lease/keepalive",
                new JObject { ["ID"] = Text(leaseId) }, true, token).ConfigureAwait(false);

            if (payload["result"] is not JObject result || result["header"] is not JObject)
            {
                throw new EtcdUnavailableException(operation);
            }

            return ReadLong(result["TTL"], operation) > 0;
        }

        public Task RevokeLeaseAsync(long leaseId, CancellationToken token)
        {
            return PostAsync("lease revoke", "/v3/lease/revoke", new JObject { ["ID"] = Text(leaseId) }, true, token);
        }

        public async Task<EtcdRangeResult> RangePrefixAsync(string prefix, CancellationToken token)
        {
            const string operation = "range";
            var payload = await PostAsync(operation, "/v3/kv/range", new JObject
            {
                ["key"] = Encode(prefix),
                ["range_end"] = RangeEnd(prefix)
            }, true, token).ConfigureAwait(false);

            return new EtcdRangeResult(ReadRevision(payload, operation), ReadKeyValues(payload["kvs"], operation));
        }

        public async Task<EtcdTransactionResult> TransactAsync(IReadOnlyList<EtcdCompare> compares,
            IReadOnlyList<EtcdOperation> onSuccess, IReadOnlyList<EtcdOperation> onFailure, CancellationToken token)
        {
            const string operation = "transaction";
            var body = new JObject
            {
                ["compare"] = new JArray((compares ?? []).Select(ToJson)),
                ["success"] = new JArray((onSuccess ?? []).Select(ToJson)),
                ["failure"] = new JArray((onFailure ?? []).Select(ToJson))
            };

            var payload = await PostAsync(operation, "/v3/kv/txn", body, false, token).ConfigureAwait(false);
            var revision = ReadRevision(payload, operation);
            var keyValues = new List<EtcdKeyValue>();

            if (payload["responses"] is not JArray responses)
            {
                return new EtcdTransactionResult(payload["succeeded"]?.Value<bool>() ?? false, revision, keyValues);
            }

            foreach (var response in responses)
            {
                keyValues.AddRange(ReadKeyValues(response["response_range"]?["kvs"], operation));
            }

            return new EtcdTransactionResult(payload["succeeded"]?.Value<bool>() ?? false, revision, keyValues);
        }

        public async IAsyncEnumerable<EtcdWatchEvent> WatchPrefixAsync(string prefix, long startRevision,
            [EnumeratorCancellation] CancellationToken token)
        {
            var create = new JObject
            {
                ["key"] = Encode(prefix),
                ["range_end"] = RangeEnd(prefix),
                ["progress_notify"] = true
            };

            if (startRevision > 0)
            {
                create["start_revision"] = Text(startRevision);
            }

            using var response = await OpenWatchAsync(new JObject { ["create_request"] = create }, token)
                .ConfigureAwait(false);
            await using var stream = await response.Content.ReadAsStreamAsync(token).ConfigureAwait(false);
            using var reader = new StreamReader(stream, Encoding.UTF8);

            while (true)
            {
                var batch = await ReadWatchBatchAsync(reader, watchIdleLimit, token).ConfigureAwait(false);

                if (batch == null)
                {
                    yield break;
                }

                foreach (var watchEvent in batch)
                {
                    yield return watchEvent;
                }
            }
        }

        public async Task<IReadOnlyList<string>> HealthyMembersAsync(CancellationToken token)
        {
            var results = await Task.WhenAll(baseUrls.Select(baseUrl => IsHealthyAsync(baseUrl, token)))
                .ConfigureAwait(false);

            return [.. endpoints.Where((_, index) => results[index])];
        }

        public void Dispose()
        {
            httpClient.Dispose();
        }

        private async Task<bool> IsHealthyAsync(string baseUrl, CancellationToken token)
        {
            try
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(requestTimeout);

                using var response = await httpClient.GetAsync($"{baseUrl}/health", timeout.Token)
                    .ConfigureAwait(false);
                var text = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);

                return response.IsSuccessStatusCode
                       && string.Equals(JObject.Parse(text)["health"]?.ToString(), "true",
                           StringComparison.OrdinalIgnoreCase);
            }
            catch (Exception) when (!token.IsCancellationRequested)
            {
                return false;
            }
        }

        private async Task<JObject> PostAsync(string operation, string path, JObject body, bool repeatable,
            CancellationToken token)
        {
            var first = Volatile.Read(ref current);
            Exception failure = null;

            using var deadline = CancellationTokenSource.CreateLinkedTokenSource(token);

            if (overallTimeout is { } overall)
            {
                deadline.CancelAfter(overall);
            }

            for (var attempt = 0; attempt < baseUrls.Length && !deadline.IsCancellationRequested; attempt++)
            {
                token.ThrowIfCancellationRequested();
                var index = (first + attempt) % baseUrls.Length;

                try
                {
                    return await SendAsync(operation, baseUrls[index], path, body, deadline.Token)
                        .ConfigureAwait(false);
                }
                catch (Exception exception) when (!token.IsCancellationRequested && IsTransportFailure(exception))
                {
                    failure = exception;
                    Rotate(index);

                    if (!repeatable && !NeverSent(exception))
                    {
                        break;
                    }
                }
            }

            token.ThrowIfCancellationRequested();

            throw new EtcdUnavailableException(operation, failure);
        }

        private async Task<JObject> SendAsync(string operation, string baseUrl, string path, JObject body,
            CancellationToken token)
        {
            for (var attempt = 0;; attempt++)
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(requestTimeout);

                var authorization = await AuthorizationAsync(operation, baseUrl, timeout.Token).ConfigureAwait(false);

                using var request = CreateRequest(baseUrl + path, body, authorization);
                using var response = await httpClient.SendAsync(request, timeout.Token).ConfigureAwait(false);

                if (response.StatusCode == HttpStatusCode.Unauthorized && authorization != null && attempt == 0)
                {
                    cachedToken = null;

                    continue;
                }

                EnsureSuccess(operation, response);

                var text = await response.Content.ReadAsStringAsync(timeout.Token).ConfigureAwait(false);

                return ParsePayload(operation, text);
            }
        }

        private async Task<HttpResponseMessage> OpenWatchAsync(JObject body, CancellationToken token)
        {
            const string operation = "watch";
            var first = Volatile.Read(ref current);
            Exception failure = null;

            for (var attempt = 0; attempt < baseUrls.Length; attempt++)
            {
                token.ThrowIfCancellationRequested();
                var index = (first + attempt) % baseUrls.Length;

                try
                {
                    return await OpenWatchOnAsync(operation, baseUrls[index], body, token).ConfigureAwait(false);
                }
                catch (Exception exception) when (!token.IsCancellationRequested && IsTransportFailure(exception))
                {
                    failure = exception;
                    Rotate(index);
                }
            }

            token.ThrowIfCancellationRequested();

            throw new EtcdUnavailableException(operation, failure);
        }

        private async Task<HttpResponseMessage> OpenWatchOnAsync(string operation, string baseUrl, JObject body,
            CancellationToken token)
        {
            for (var attempt = 0;; attempt++)
            {
                using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
                timeout.CancelAfter(requestTimeout);

                var authorization = await AuthorizationAsync(operation, baseUrl, timeout.Token).ConfigureAwait(false);

                using var request = CreateRequest(baseUrl + "/v3/watch", body, authorization);
                var response = await httpClient
                    .SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token)
                    .ConfigureAwait(false);

                if (response.IsSuccessStatusCode)
                {
                    return response;
                }

                using (response)
                {
                    if (response.StatusCode == HttpStatusCode.Unauthorized && authorization != null && attempt == 0)
                    {
                        cachedToken = null;

                        continue;
                    }

                    EnsureSuccess(operation, response);
                }
            }
        }

        private static async Task<IReadOnlyList<EtcdWatchEvent>> ReadWatchBatchAsync(StreamReader reader,
            TimeSpan idleLimit, CancellationToken token)
        {
            const string operation = "watch";

            using var idle = CancellationTokenSource.CreateLinkedTokenSource(token);
            idle.CancelAfter(idleLimit);

            try
            {
                var line = await reader.ReadLineAsync(idle.Token).ConfigureAwait(false);

                if (line == null)
                {
                    return null;
                }

                if (string.IsNullOrWhiteSpace(line))
                {
                    return [];
                }

                var payload = ParsePayload(operation, line);

                if (payload["result"] is not JObject result)
                {
                    throw new EtcdUnavailableException(operation);
                }

                if (result["canceled"]?.Value<bool>() ?? false)
                {
                    return null;
                }

                if (result["events"] is not JArray events)
                {
                    return [];
                }

                return [.. events.Select(item => ReadWatchEvent(item, operation))];
            }
            catch (OperationCanceledException exception) when (!token.IsCancellationRequested
                                                               && idle.IsCancellationRequested)
            {
                throw new EtcdUnavailableException("watch idle", exception);
            }
            catch (Exception exception) when (!token.IsCancellationRequested
                                              && exception is not EtcdUnavailableException)
            {
                throw new EtcdUnavailableException(operation, exception);
            }
        }

        private async Task<string> AuthorizationAsync(string operation, string baseUrl, CancellationToken token)
        {
            if (string.IsNullOrEmpty(username))
            {
                return null;
            }

            var existing = cachedToken;

            if (existing != null)
            {
                return existing;
            }

            var body = new JObject
            {
                ["name"] = username,
                ["password"] = password ?? string.Empty
            };

            using var request = CreateRequest(baseUrl + "/v3/auth/authenticate", body, null);
            using var response = await httpClient.SendAsync(request, token).ConfigureAwait(false);

            EnsureSuccess(operation, response);

            var text = await response.Content.ReadAsStringAsync(token).ConfigureAwait(false);
            var issued = ParsePayload(operation, text)["token"]?.ToString();

            if (string.IsNullOrEmpty(issued))
            {
                throw new EtcdUnavailableException(operation);
            }

            cachedToken = issued;

            return issued;
        }

        private void EnsureSuccess(string operation, HttpResponseMessage response)
        {
            if (response.IsSuccessStatusCode)
            {
                return;
            }

            if ((int)response.StatusCode >= 500)
            {
                throw new HttpRequestException(HttpRequestError.Unknown, "etcd server error.", null,
                    response.StatusCode);
            }

            cachedToken = null;

            throw new EtcdUnavailableException(operation);
        }

        private void Rotate(int failedIndex)
        {
            Interlocked.CompareExchange(ref current, (failedIndex + 1) % baseUrls.Length, failedIndex);
        }

        private static HttpRequestMessage CreateRequest(string url, JObject body, string authorization)
        {
            var request = new HttpRequestMessage(HttpMethod.Post, url)
            {
                Content = new StringContent(body.ToString(Formatting.None), Encoding.UTF8,
                    new MediaTypeHeaderValue("application/json"))
            };

            if (authorization != null)
            {
                request.Headers.TryAddWithoutValidation("Authorization", authorization);
            }

            return request;
        }

        private static bool IsTransportFailure(Exception exception)
        {
            return exception is HttpRequestException or OperationCanceledException or IOException;
        }

        private static bool NeverSent(Exception exception)
        {
            return exception is HttpRequestException
            {
                HttpRequestError: HttpRequestError.ConnectionError or HttpRequestError.NameResolutionError
            };
        }

        private static JObject ParsePayload(string operation, string text)
        {
            JObject payload;

            try
            {
                payload = JObject.Parse(text);
            }
            catch (JsonException exception)
            {
                throw new EtcdUnavailableException(operation, exception);
            }

            return payload["error"] == null ? payload : throw new EtcdUnavailableException(operation);
        }

        private static long ReadRevision(JObject payload, string operation)
        {
            return payload["header"] is JObject header
                ? ReadLong(header["revision"], operation)
                : throw new EtcdUnavailableException(operation);
        }

        private static long ReadLong(JToken value, string operation)
        {
            if (value == null)
            {
                return 0;
            }

            return long.TryParse(value.ToString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture,
                out var parsed)
                ? parsed
                : throw new EtcdUnavailableException(operation);
        }

        private static List<EtcdKeyValue> ReadKeyValues(JToken kvs, string operation)
        {
            return kvs is JArray array
                ? [.. array.Select(item => ReadKeyValue(item, operation))]
                : [];
        }

        private static EtcdKeyValue ReadKeyValue(JToken item, string operation)
        {
            try
            {
                return new EtcdKeyValue(
                    Decode(item["key"]),
                    Decode(item["value"]),
                    ReadLong(item["create_revision"], operation),
                    ReadLong(item["mod_revision"], operation),
                    ReadLong(item["lease"], operation));
            }
            catch (FormatException exception)
            {
                throw new EtcdUnavailableException(operation, exception);
            }
        }

        private static EtcdWatchEvent ReadWatchEvent(JToken item, string operation)
        {
            var type = string.Equals(item["type"]?.ToString(), "DELETE", StringComparison.OrdinalIgnoreCase)
                ? EtcdWatchEventType.Delete
                : EtcdWatchEventType.Put;
            var keyValue = ReadKeyValue(item["kv"] ?? throw new EtcdUnavailableException(operation), operation);

            return new EtcdWatchEvent(type, keyValue, keyValue.ModRevision);
        }

        private static JObject ToJson(EtcdCompare compare)
        {
            var json = new JObject
            {
                ["key"] = Encode(compare.Key),
                ["result"] = "EQUAL"
            };

            if (compare.Target == EtcdCompareTarget.Create)
            {
                json["target"] = "CREATE";
                json["create_revision"] = Text(compare.Revision);
            }
            else
            {
                json["target"] = "MOD";
                json["mod_revision"] = Text(compare.Revision);
            }

            return json;
        }

        private static JObject ToJson(EtcdOperation operation)
        {
            var request = new JObject { ["key"] = Encode(operation.Key) };

            switch (operation.Kind)
            {
                case EtcdOperationKind.Put:
                    request["value"] = Encode(operation.Value ?? string.Empty);

                    if (operation.LeaseId.HasValue)
                    {
                        request["lease"] = Text(operation.LeaseId.Value);
                    }

                    return new JObject { ["request_put"] = request };
                case EtcdOperationKind.Delete:
                    return new JObject { ["request_delete_range"] = request };
                case EtcdOperationKind.Range:
                    return new JObject { ["request_range"] = request };
                default:
                    throw new ArgumentOutOfRangeException(nameof(operation));
            }
        }

        private static string RangeEnd(string prefix)
        {
            ArgumentException.ThrowIfNullOrEmpty(prefix);

            var bytes = Encoding.UTF8.GetBytes(prefix);
            bytes[^1]++;

            return Convert.ToBase64String(bytes);
        }

        private static string Encode(string value)
        {
            return Convert.ToBase64String(Encoding.UTF8.GetBytes(value));
        }

        private static string Decode(JToken value)
        {
            return value == null ? string.Empty : Encoding.UTF8.GetString(Convert.FromBase64String(value.ToString()));
        }

        private static string Text(long value)
        {
            return value.ToString(CultureInfo.InvariantCulture);
        }

        private static string ToBaseUrl(string endpoint)
        {
            return (endpoint.Contains("://", StringComparison.Ordinal) ? endpoint : $"http://{endpoint}").TrimEnd('/');
        }
    }
}
