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

using System.Collections.Generic;
using System.Threading.Tasks;
using Jube.Test.Infrastructure;
using Jube.Test.Infrastructure.ModelScaffolding;
using Npgsql;

namespace Jube.Test.Engine.Outage
{
    public class OutageInvokeScaffoldFixture : ModelScaffoldFixture
    {
        public const int ApiKeyUserStateCacheSeconds = 2;
        public const string JwtKey = "an-adequately-long-outage-rehearsal-jwt-signing-key-0123456789";
        public const string ApiHmacKey = "an-adequately-long-outage-rehearsal-hmac-key-0123456789";

        private TcpOutageProxy? proxy;

        public TcpOutageProxy Proxy => proxy!;

        public string ApplicationConnectionString => new NpgsqlConnectionStringBuilder(ModelScaffold.ConnectionString)
        {
            Host = "127.0.0.1",
            Port = Proxy.Port,
            Timeout = 3
        }.ConnectionString;

        protected virtual int UserStateSeconds => ApiKeyUserStateCacheSeconds;

        protected override IReadOnlyDictionary<string, string> EngineSettings => new Dictionary<string, string>
        {
            ["ConnectionString"] = ApplicationConnectionString,
            ["ReportConnectionString"] = ApplicationConnectionString,
            ["ApiHmacKey"] = ApiHmacKey,
            ["JWTKey"] = JwtKey,
            ["ApiKeyUserStateCacheSeconds"] = UserStateSeconds.ToString(),
            ["ArchiverPersistThreads"] = "0",
            ["RespMessageQueueBackoffMaximumSeconds"] = "2",
            ["EnableNotification"] = "True"
        };

        protected override Task BeforeEngineStartAsync()
        {
            var builder = new NpgsqlConnectionStringBuilder(ModelScaffold.ConnectionString);
            proxy = new TcpOutageProxy(builder.Host!, builder.Port);

            return Task.CompletedTask;
        }

        protected override Task AfterDisposeAsync()
        {
            proxy?.Dispose();

            return Task.CompletedTask;
        }
    }
}
