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
    using System.Globalization;
    using Models;

    public static class RespOrchestratorArguments
    {
        private static readonly HashSet<string> functions =
            ["-resporchestrator", "-resporchestratorprobe", "-rocs", "-roee", "-rocn", "-rot", "-roin", "-rowi"];

        public static bool IsRespOrchestratorFunction(string? argument)
        {
            return argument != null && functions.Contains(argument);
        }

        public static int Apply(string?[] args, int index, RespOrchestratorRunnerOptions options)
        {
            switch (args[index])
            {
                case "-resporchestrator":
                    return 0;
                case "-resporchestratorprobe":
                    options.ProbeOnly = true;

                    return 0;
                case "-rocs":
                    options.RespConnectionString = Parameter(args, index, "RESP connection string");

                    return 1;
                case "-roee":
                    options.EtcdEndpoints = Parameter(args, index, "etcd endpoints");

                    return 1;
                case "-rocn":
                    options.ClusterName = Parameter(args, index, "cluster name");

                    return 1;
                case "-rot":
                    options.Topology = Parameter(args, index, "topology");

                    return 1;
                case "-roin":
                    options.InstanceName = Parameter(args, index, "instance name");

                    return 1;
                case "-rowi":
                    options.WriteIntervalMilliseconds = int.Parse(Parameter(args, index, "write interval"),
                        CultureInfo.InvariantCulture);

                    return 1;
                default:
                    throw new ArgumentException($"The function {args[index]} is not a RESP orchestrator function.");
            }
        }

        public static void ApplyEnvironment(RespOrchestratorRunnerOptions options)
        {
            options.RespConnectionString ??= Environment.GetEnvironmentVariable("RespConnectionString");
            options.EtcdEndpoints ??= Environment.GetEnvironmentVariable("EtcdEndpoints");
            options.EtcdUsername ??= Environment.GetEnvironmentVariable("RespOrchestratorEtcdUsername");
            options.EtcdPassword ??= Environment.GetEnvironmentVariable("RespOrchestratorEtcdPassword");
        }

        private static string Parameter(string?[] args, int index, string name)
        {
            var value = index + 1 < args.Length ? args[index + 1] : null;

            return string.IsNullOrEmpty(value)
                ? throw new ArgumentException($"No {name} passed in arguments after {args[index]}.")
                : value;
        }
    }
}
