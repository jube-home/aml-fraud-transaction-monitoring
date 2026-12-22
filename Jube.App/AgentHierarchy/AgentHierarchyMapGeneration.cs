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
using System.IO;
using System.Linq;

namespace Jube.App.AgentHierarchy
{
    public static class AgentHierarchyMapGeneration
    {
        public const string GenerateFlag = "--agent-hierarchy-map";
        public const string CheckFlag = "--agent-hierarchy-check";
        public const string StrictCurrentFlag = "--strict-current";
        private const string Origin = "Jube.App";

        public static bool Handles(string[] args)
        {
            return args.Contains(GenerateFlag) || args.Contains(CheckFlag);
        }

        public static int Run(string[] args, Action<string> output, Action<string> error)
        {
            return Run(args, output, error, Environment.GetEnvironmentVariable);
        }

        public static int Run(string[] args, Action<string> output, Action<string> error,
            Func<string, string> environment)
        {
            var requested = args.Contains(CheckFlag) ? CheckFlag : GenerateFlag;
            var root = ValueOf(args, requested);

            if (string.IsNullOrWhiteSpace(root) || !Directory.Exists(root))
            {
                error($"{requested} needs the repository root as its argument: \"{root}\" is not a directory.");

                return 2;
            }

            root = Path.GetFullPath(root);

            void Say(string line) => output($"{DateTime.Now:HH:mm:ss} {line}");

            var continuousIntegration = string.Equals(environment("CI"), "true", StringComparison.OrdinalIgnoreCase);
            var check = requested == CheckFlag || continuousIntegration;
            var strictCurrent = args.Contains(StrictCurrentFlag);
            var path = Path.Combine(AgentHierarchyMapBuilder.DirectoryOf(root), AgentHierarchyMapBuilder.MapFileName);

            Say(check ? "Agent hierarchy map check starting." : "Agent hierarchy map starting.");
            Say("  Inputs: docs/AskJooby/AgentHierarchy/index.md and tool-inventory.md");

            try
            {
                var map = AgentHierarchyMapBuilder.Build(root);
                var factsPath = AgentHierarchyMapBuilder.FactsPathOf(root);

                (string Path, string Content)[] files =
                    [(path, map), (factsPath, AgentHierarchyMapBuilder.BuildFacts(map, root))];

                var stale = files.Where(f => !File.Exists(f.Path) || File.ReadAllText(f.Path) != f.Content).ToList();

                if (stale.Count == 0)
                {
                    Say($"RESULT: {path} and {factsPath} are current.");

                    return 0;
                }

                if (check)
                {
                    var line = $"{Origin} : {(strictCurrent ? "error" : "warning")} JUBEAGENTMAP001: " +
                               $"{string.Join(", ", stale.Select(f => Path.GetFileName(f.Path)))} is not what the " +
                               "agent hierarchy document describes. " +
                               $"Build Jube.App, or run it with {GenerateFlag}, to regenerate it.";

                    if (strictCurrent)
                    {
                        error(line);

                        return 1;
                    }

                    output(line);

                    return 0;
                }

                foreach (var file in stale)
                {
                    File.WriteAllText(file.Path, file.Content);
                    Say($"RESULT: {file.Path} was regenerated; commit it with the change that caused it.");
                }

                return 0;
            }
            catch (Exception exception) when (exception is IOException or UnauthorizedAccessException
                                                  or InvalidDataException)
            {
                error($"{Origin} : error JUBEAGENTMAP000: The agent hierarchy map could not be written: " +
                      exception.Message);

                return 1;
            }
        }

        private static string ValueOf(string[] args, string flag)
        {
            var index = Array.IndexOf(args, flag);

            return index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
        }
    }
}