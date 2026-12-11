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
using System.IO;
using System.Net.Http;
using System.Net.Sockets;
using Jube.Dto.Options;
using Jube.Service.Query.AskJoobyBenchmark.Models;

namespace Jube.Service.Query.AskJoobyBenchmark
{
    public static class ProviderErrorClassifier
    {
        public static ProviderErrorResult Classify(Exception exception, bool askTimedOut)
        {
            switch (exception)
            {
                case ClientResultException client:
                    return FromStatus(client.Status);
                case HttpRequestException { StatusCode: not null } http:
                    return FromStatus((int)http.StatusCode.Value);
                case OperationCanceledException when askTimedOut:
                    return new ProviderErrorResult(AskJoobyBenchmarkAskError.Timeout, null, null);
                case OperationCanceledException:
                    return new ProviderErrorResult(AskJoobyBenchmarkAskError.Cancelled, null, null);
                case TimeoutException:
                    return new ProviderErrorResult(AskJoobyBenchmarkAskError.Timeout, null, null);
                case HttpRequestException or IOException or SocketException:
                    return new ProviderErrorResult(AskJoobyBenchmarkAskError.Transport, null, null);
                default:
                    return new ProviderErrorResult(AskJoobyBenchmarkAskError.Transport, null, null);
            }
        }

        public static ProviderErrorResult FromStatus(int status)
        {
            return status switch
            {
                429 => new ProviderErrorResult(AskJoobyBenchmarkAskError.RateLimited, status, null),
                408 or 504 => new ProviderErrorResult(AskJoobyBenchmarkAskError.Timeout, status, null),
                401 or 403 => new ProviderErrorResult(AskJoobyBenchmarkAskError.ProviderRejected, status,
                    AskJoobyBenchmarkError.Unauthorised),
                400 or 404 or 422 => new ProviderErrorResult(AskJoobyBenchmarkAskError.ProviderRejected, status, null),
                >= 500 => new ProviderErrorResult(AskJoobyBenchmarkAskError.Transport, status, null),
                _ => new ProviderErrorResult(AskJoobyBenchmarkAskError.ProviderRejected, status, null)
            };
        }

        public static bool IsRetryable(AskJoobyBenchmarkAskError kind)
        {
            return kind is AskJoobyBenchmarkAskError.RateLimited or AskJoobyBenchmarkAskError.Transport
                or AskJoobyBenchmarkAskError.Timeout;
        }
    }
}
