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
using Jube.Cache.Orchestrator.Exceptions;
using Jube.Cache.Orchestrator.Models;
using StackExchange.Redis;

namespace Jube.Cache.Orchestrator.Topology
{
    public sealed class RespAdminConnection : IDisposable
    {
        private const int DefaultPort = 6379;
        private const int DefaultTlsPort = 6380;
        private const int ReconnectIntervalMilliseconds = 500;
        private const string ClientName = "jube-resp-orchestrator";
        private const string SentinelHelloChannel = "__sentinel__:hello";
        private const string SentinelClientNamePrefix = "sentinel-";

        private static readonly string[] requiredCommands =
            ["CLIENT", "CLUSTER", "INFO", "PING", "PUBSUB", "REPLICAOF", "SET"];

        private readonly ConnectionMultiplexer multiplexer;

        private RespAdminConnection(ConnectionMultiplexer multiplexer,
            IReadOnlyList<RespNodeEndpoint> configuredEndpoints, string serviceName, TimeSpan probeTimeout,
            TimeSpan commandTimeout)
        {
            this.multiplexer = multiplexer;
            ProbeTimeout = probeTimeout;
            CommandTimeout = commandTimeout;
            ConfiguredEndpoints = configuredEndpoints;
            ServiceName = serviceName;
        }

        public IReadOnlyList<RespNodeEndpoint> ConfiguredEndpoints { get; }

        public string ServiceName { get; }

        public TimeSpan ProbeTimeout { get; }

        public TimeSpan CommandTimeout { get; }

        public static async Task<RespAdminConnection> ConnectAsync(RespOrchestratorSettings settings,
            CancellationToken token)
        {
            ArgumentNullException.ThrowIfNull(settings);
            token.ThrowIfCancellationRequested();

            var options = ConfigurationOptions.Parse(WithoutDisabledCommands(settings.RespConnectionString));
            var serviceName = options.ServiceName;
            var endpoints = options.EndPoints
                .Select(endpoint => ToNodeEndpoint(endpoint, options.Ssl ? DefaultTlsPort : DefaultPort))
                .Where(endpoint => endpoint != null)
                .Distinct()
                .ToList();

            options.ServiceName = null;
            options.AllowAdmin = true;
            options.AbortOnConnectFail = false;
            options.BacklogPolicy = BacklogPolicy.FailFast;
            options.ClientName = ClientName;
            options.ConnectTimeout = settings.CommandTimeoutMilliseconds;
            options.SyncTimeout = settings.CommandTimeoutMilliseconds;
            options.AsyncTimeout = settings.CommandTimeoutMilliseconds;
            options.ReconnectRetryPolicy = new LinearRetry(ReconnectIntervalMilliseconds);

            var multiplexer = await ConnectionMultiplexer.ConnectAsync(options).ConfigureAwait(false);

            if (!token.IsCancellationRequested)
            {
                return new RespAdminConnection(multiplexer, endpoints, serviceName,
                    TimeSpan.FromMilliseconds(settings.ProbeTimeoutMilliseconds),
                    TimeSpan.FromMilliseconds(settings.CommandTimeoutMilliseconds));
            }

            await multiplexer.DisposeAsync().ConfigureAwait(false);

            throw new OperationCanceledException(token);
        }

        internal static string WithoutDisabledCommands(string connectionString)
        {
            return string.Join(',', connectionString.Split(',').Where(option =>
                !requiredCommands.Any(command =>
                    string.Equals(option.Trim(), $"${command}=", StringComparison.OrdinalIgnoreCase))));
        }

        public Task<RedisResult> ProbeAsync(RespNodeEndpoint endpoint, string command, object[] arguments,
            CancellationToken token)
        {
            return ExecuteAsync(endpoint, command, arguments, ProbeTimeout, token);
        }

        public Task<RedisResult> CommandAsync(RespNodeEndpoint endpoint, string command, object[] arguments,
            CancellationToken token)
        {
            return ExecuteAsync(endpoint, command, arguments, CommandTimeout, token);
        }

        public async Task<RespReplicationInfo> ReadReplicationAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            var reply = await ProbeAsync(endpoint, "INFO", ["replication"], token).ConfigureAwait(false);

            return ReplicationInfoParser.TryParse(reply.ToString(), out var replication)
                ? replication
                : throw new RespNodeCommandException("INFO replication", endpoint.ToString());
        }

        public async Task<bool> HasExternalManagerAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            var subscribed = HasHelloSubscriberAsync(endpoint, token);
            var named = HasSentinelClientAsync(endpoint, token);

            await Task.WhenAll(subscribed, named).ConfigureAwait(false);

            return await subscribed.ConfigureAwait(false) || await named.ConfigureAwait(false);
        }

        public void Dispose()
        {
            multiplexer.Dispose();
        }

        private async Task<bool> HasHelloSubscriberAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            try
            {
                var reply = await ProbeAsync(endpoint, "PUBSUB", ["NUMSUB", SentinelHelloChannel], token)
                    .ConfigureAwait(false);
                var values = (RedisResult[])reply;

                return values is { Length: >= 2 } && (long)values[1] > 0;
            }
            catch (Exception ex) when (ex is RespNodeCommandException or InvalidCastException or FormatException)
            {
                return false;
            }
        }

        private async Task<bool> HasSentinelClientAsync(RespNodeEndpoint endpoint, CancellationToken token)
        {
            try
            {
                var reply = await ProbeAsync(endpoint, "CLIENT", ["LIST"], token).ConfigureAwait(false);

                return reply.ToString()
                    .Split([' ', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries)
                    .Any(field => field.StartsWith("name=" + SentinelClientNamePrefix,
                        StringComparison.OrdinalIgnoreCase));
            }
            catch (RespNodeCommandException)
            {
                return false;
            }
        }

        private async Task<RedisResult> ExecuteAsync(RespNodeEndpoint endpoint, string command, object[] arguments,
            TimeSpan timeout, CancellationToken token)
        {
            token.ThrowIfCancellationRequested();

            try
            {
                var execution = multiplexer.GetServer(endpoint.Host, endpoint.Port)
                    .ExecuteAsync(command, arguments);

                _ = execution.ContinueWith(task => task.Exception, CancellationToken.None,
                    TaskContinuationOptions.OnlyOnFaulted, TaskScheduler.Default);

                return await execution.WaitAsync(timeout, token).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is RedisException or TimeoutException or ArgumentException
                                           or ObjectDisposedException or InvalidOperationException)
            {
                throw new RespNodeCommandException(Describe(command, arguments), endpoint.ToString(), ex);
            }
        }

        private static string Describe(string command, object[] arguments)
        {
            return command is "CLUSTER" or "INFO" or "CLIENT" or "PUBSUB" && arguments.Length > 0
                ? $"{command} {arguments[0]}"
                : command;
        }

        private static RespNodeEndpoint ToNodeEndpoint(EndPoint endpoint, int defaultPort)
        {
            return endpoint switch
            {
                DnsEndPoint dns => new RespNodeEndpoint(dns.Host, dns.Port == 0 ? defaultPort : dns.Port),
                IPEndPoint ip => new RespNodeEndpoint(ip.Address.ToString(), ip.Port == 0 ? defaultPort : ip.Port),
                _ => null
            };
        }
    }
}
