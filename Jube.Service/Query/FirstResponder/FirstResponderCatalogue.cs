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
using System.Security.Cryptography;
using System.Text;
using Jube.Service.Query.FirstResponder.Interfaces;
using Jube.Service.Query.FirstResponder.Models;
using Jube.Service.Query.FirstResponder.Sources;

namespace Jube.Service.Query.FirstResponder
{
    public static class FirstResponderCatalogue
    {
        private static readonly IReadOnlyList<IFirstResponderCheckSource> sources =
        [
            new RuntimeCheckSource(),
            new BackgroundJobCheckSource(),
            new QueueCheckSource(),
            RespMessageQueueChecks.Create(),
            new ProxyAndNetworkCheckSource(),
            new PaymentHoldCheckSource(),
            EngineChecks.Create(),
            EngineNodesChecks.Create(),
            HttpChecks.Create(),
            PostgresChecks.Create(),
            RespChecks.Create(),
            EtcdAndPatroniChecks.Create(),
            DockerChecks.Create(),
            ArchiverAndCaseCreationChecks.Create(),
            LogsChecks.Create(),
            SecurityChecks.Create(),
            ProcessChecks.Create(),
            AskJoobyChecks.Create()
        ];

        private static readonly IReadOnlyList<FirstResponderCheck> all = [.. sources.SelectMany(s => s.Checks)];

        private static readonly Dictionary<string, FirstResponderCheck> byKey =
            all.ToDictionary(c => c.Key, StringComparer.Ordinal);

        public static IReadOnlyList<IFirstResponderCheckSource> Sources => sources;

        public static IReadOnlyList<FirstResponderCheck> All => all;

        public static string Hash { get; } = ComputeHash(all);

        public static bool TryGet(string? key, out FirstResponderCheck check)
        {
            if (key is not null && byKey.TryGetValue(key, out var found))
            {
                check = found;

                return true;
            }

            check = null!;

            return false;
        }

        public static string ComputeHash(IEnumerable<FirstResponderCheck> checks)
        {
            var builder = new StringBuilder();

            foreach (var check in checks.OrderBy(o => o.Key, StringComparer.Ordinal))
            {
                builder.Append(check.Key).Append('|')
                    .Append((int)check.Comparison).Append('|')
                    .Append(check.DefaultThreshold.ToString("R", CultureInfo.InvariantCulture)).Append('|')
                    .Append((int)check.Severity).Append('\n');
            }

            return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(builder.ToString()))).ToLowerInvariant();
        }
    }
}
