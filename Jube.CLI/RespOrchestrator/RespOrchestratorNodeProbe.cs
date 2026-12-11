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

namespace Jube.CLI.RespOrchestrator
{
    using System.Collections.Concurrent;
    using System.Globalization;
    using System.Net.Sockets;
    using System.Text;
    using Models;

    public sealed class RespOrchestratorNodeProbe(
        string endpoint,
        int index,
        string? password,
        ConcurrentQueue<RespOrchestratorAcceptInterval> intervals)
    {
        private const int IntervalMilliseconds = 20;
        private const int TimeoutMilliseconds = 250;

        private readonly Lock gate = new();
        private TcpClient? client;
        private long from;
        private string? status;
        private StreamReader? reader;
        private long to;

        public RespOrchestratorAcceptInterval? Open
        {
            get
            {
                lock (gate)
                {
                    return from == 0 ? null : new RespOrchestratorAcceptInterval(endpoint, from, to);
                }
            }
        }

        public async Task RunAsync(CancellationToken token)
        {
            while (!token.IsCancellationRequested)
            {
                var sent = RespOrchestratorOutput.Now;
                var reply = await SetAsync(token).ConfigureAwait(false);

                lock (gate)
                {
                    if (reply == "+OK")
                    {
                        from = from == 0 ? sent : from;
                        to = sent;
                    }
                    else if (from != 0)
                    {
                        intervals.Enqueue(new RespOrchestratorAcceptInterval(endpoint, from, to));
                        from = 0;
                    }
                }

                var described = reply == "+OK" ? "accept" : reply.Split(' ')[0];

                if (described != status)
                {
                    status = described;
                    RespOrchestratorOutput.WriteAt(sent, "NODE", $"{endpoint} {described}");
                }

                await Task.Delay(IntervalMilliseconds, token).ConfigureAwait(false);
            }
        }

        private async Task<string> SetAsync(CancellationToken token)
        {
            using var timeout = CancellationTokenSource.CreateLinkedTokenSource(token);
            timeout.CancelAfter(TimeoutMilliseconds);

            try
            {
                if (client != null)
                {
                    return await SendAsync(["SET", $"jube:chaos:{{p}}:canary:{index}", "1", "EX", "30"],
                            timeout.Token)
                        .ConfigureAwait(false);
                }

                var separator = endpoint.LastIndexOf(':');
                client = new TcpClient();
                await client.ConnectAsync(endpoint[..separator],
                        int.Parse(endpoint[(separator + 1)..], CultureInfo.InvariantCulture), timeout.Token)
                    .ConfigureAwait(false);
                reader = new StreamReader(client.GetStream(), Encoding.UTF8);

                if (!string.IsNullOrEmpty(password))
                {
                    await SendAsync(["AUTH", password], timeout.Token).ConfigureAwait(false);
                }

                return await SendAsync(["SET", $"jube:chaos:{{p}}:canary:{index}", "1", "EX", "30"], timeout.Token)
                    .ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is SocketException or IOException or OperationCanceledException)
            {
                token.ThrowIfCancellationRequested();
                client?.Dispose();
                client = null;

                return "down";
            }
        }

        private async Task<string> SendAsync(string[] arguments, CancellationToken token)
        {
            var command = new StringBuilder().Append('*').Append(arguments.Length).Append("\r\n");

            foreach (var argument in arguments)
            {
                command.Append('$').Append(Encoding.UTF8.GetByteCount(argument)).Append("\r\n")
                    .Append(argument).Append("\r\n");
            }

            await client!.GetStream().WriteAsync(Encoding.UTF8.GetBytes(command.ToString()), token)
                .ConfigureAwait(false);

            return await reader!.ReadLineAsync(token).ConfigureAwait(false)
                   ?? throw new IOException("The connection was closed.");
        }
    }
}
