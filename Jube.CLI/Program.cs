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

namespace Jube.CLI
{
    using MessageQueue;
    using RespMigration;
    using RespMigration.Exceptions;
    using RespMigration.Models;
    using RespOrchestrator;
    using RespOrchestrator.Models;
    using Upgrade;
    using UserRegistry;

    public static class CommandLine
    {
        public static async Task<int> Main(string?[] args)
        {
            string? connectionString = null;
            var exitCode = 0;
            var respOptions = new RespMigrationOptions();
            var orchestratorOptions = new RespOrchestratorRunnerOptions();
            var runOrchestrator = false;

            if (args.Any(MessageQueueArguments.IsMessageQueueFunction))
            {
                return await MessageQueueCommand.ExecuteAsync(args, Console.Out);
            }

            if (args.Any(UpgradePreflightCommand.IsUpgradePreflightFunction))
            {
                return await UpgradePreflightCommand.ExecuteAsync(args, Console.Out, CancellationToken.None);
            }

            for (var i = 0; i < args.Length; i++)
            {
                if (args[i] == "-cs") //Connection String
                {
                    connectionString = args[i + 1];
                }

                if (RespOrchestratorArguments.IsRespOrchestratorFunction(args[i]))
                {
                    try
                    {
                        runOrchestrator = true;
                        i += RespOrchestratorArguments.Apply(args, i, orchestratorOptions);
                    }
                    catch (ArgumentException ex)
                    {
                        Console.WriteLine(@"RESP orchestrator: " + ex.Message);

                        return 2;
                    }

                    continue;
                }

                if (RespArguments.IsRespFunction(args[i]))
                {
                    try
                    {
                        var function = args[i];

                        i += RespArguments.Apply(args, i, respOptions);

                        var respExit = function switch
                        {
                            "-rmc" => await RespCopyCommand.ExecuteAsync(respOptions, Console.Out),
                            "-rmv" => await RespVerifyCommand.ExecuteAsync(respOptions, Console.Out),
                            _ => 0
                        };

                        exitCode = respExit != 0 ? respExit : exitCode;
                    }
                    catch (RespMigrationException ex)
                    {
                        Console.WriteLine(@"RESP migration: " + ex.Message);

                        return 2;
                    }

                    continue;
                }

                if (args[i] != "-urpr")
                {
                    continue; //User Registry Password Reset
                }

                var hash = args[i + 1];
                var userName = args[i + 2];
                var password = args[i + 3];

                if (string.IsNullOrEmpty(hash))
                {
                    Console.WriteLine(@"User Registry Password Reset: No hash passed in arguments.");

                    return exitCode;
                }

                if (string.IsNullOrEmpty(userName))
                {
                    Console.WriteLine(@"User Registry Password Reset: No User Name passed in arguments.");

                    return exitCode;
                }

                if (string.IsNullOrEmpty(password))
                {
                    Console.WriteLine(@"User Registry Password Reset: No password passed in arguments.");

                    return exitCode;
                }

                if (string.IsNullOrEmpty(connectionString))
                {
                    Console.WriteLine(
                        @"User Registry Password Reset: No database connection string passed in arguments.");

                    return exitCode;
                }

                await PasswordReset.ExecuteAsync(connectionString, hash, userName, password);
            }

            if (!runOrchestrator)
            {
                return exitCode;
            }

            RespOrchestratorArguments.ApplyEnvironment(orchestratorOptions);

            return orchestratorOptions.ProbeOnly
                ? await RespOrchestratorProbeCommand.ExecuteAsync(orchestratorOptions)
                : await RespOrchestratorRunnerCommand.ExecuteAsync(orchestratorOptions);
        }
    }
}