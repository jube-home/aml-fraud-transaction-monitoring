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

using System.Net;
using System.Net.Sockets;
using Jube.LoadTest.Models;

namespace Jube.LoadTest
{
    public static class OutcomeClassifier
    {
        public static RequestOutcome FromStatus(HttpStatusCode statusCode, bool replayed)
        {
            if (statusCode == HttpStatusCode.Conflict)
            {
                return RequestOutcome.Duplicate;
            }

            if ((int)statusCode is >= 200 and < 300)
            {
                return replayed ? RequestOutcome.Duplicate : RequestOutcome.Ok;
            }

            return RequestOutcome.Http((int)statusCode);
        }

        public static RequestOutcome FromException(Exception exception)
        {
            for (var current = exception; current != null; current = current.InnerException)
            {
                switch (current)
                {
                    case SocketException socket:
                        return FromSocketError(socket.SocketErrorCode);
                    case TimeoutException:
                    case OperationCanceledException:
                        return RequestOutcome.Timeout;
                    case IOException:
                        return RequestOutcome.Reset;
                }
            }

            return RequestOutcome.Other;
        }

        private static RequestOutcome FromSocketError(SocketError error)
        {
            return error switch
            {
                SocketError.ConnectionRefused or SocketError.HostUnreachable or SocketError.NetworkUnreachable
                    or SocketError.HostNotFound or SocketError.TryAgain => RequestOutcome.Refused,
                SocketError.TimedOut => RequestOutcome.Timeout,
                SocketError.ConnectionReset or SocketError.ConnectionAborted or SocketError.Shutdown
                    or SocketError.NetworkReset or SocketError.Disconnecting => RequestOutcome.Reset,
                _ => RequestOutcome.Other
            };
        }
    }
}